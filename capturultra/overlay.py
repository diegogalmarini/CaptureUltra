"""Overlay a pantalla completa para seleccionar área, anotar, difuminar y exportar."""

from __future__ import annotations

import ctypes
from datetime import datetime
from pathlib import Path

from PySide6.QtCore import QPoint, QPointF, QRect, QRectF, Qt, Signal
from PySide6.QtGui import (
    QColor,
    QCursor,
    QFont,
    QGuiApplication,
    QKeyEvent,
    QKeySequence,
    QMouseEvent,
    QPainter,
    QPen,
    QPixmap,
    QShortcut,
    QWheelEvent,
)
from PySide6.QtWidgets import QFileDialog, QLineEdit, QWidget

from capturultra.capture import ScreenCapture
from capturultra.clipboard import copy_qimage_to_clipboard
from capturultra.config import AppConfig
from capturultra.models import (
    Annotation,
    ArrowAnnotation,
    BlurAnnotation,
    FreehandAnnotation,
    Rect,
    RectAnnotation,
    TextAnnotation,
)
from capturultra.renderer import (
    apply_blurs_to_crop,
    draw_vector_annotation,
    export_annotated_png,
    pil_to_qimage,
    render_annotated_image,
    strength_to_font_size,
    strength_to_stroke,
)
from capturultra.toolbar import ActionsHorizontalBar, StylePopover, ToolsVerticalBar

HANDLE_SIZE = 6
HANDLE_HIT_RADIUS = 10


def _force_foreground(hwnd: int) -> None:
    """Asegura foco de teclado inmediato en Windows al mostrarse tras Imp Pant."""
    try:
        user32 = ctypes.windll.user32
        user32.AllowSetForegroundWindow(-1)
        user32.SetForegroundWindow(hwnd)
    except Exception:
        pass


class CaptureOverlay(QWidget):
    """Ventana superpuesta de captura y edición estilo LightShot / CleanShot."""

    finished_copy = Signal(str)
    finished_save = Signal(str)
    transcribe_requested = Signal(object)
    cancelled = Signal()

    def __init__(self, config: AppConfig, parent: QWidget | None = None) -> None:
        super().__init__(parent)
        self._config = config
        self._capture: ScreenCapture | None = None
        self._bg_pixmap: QPixmap | None = None

        # Geometría lógica del escritorio virtual donde se muestra el overlay
        self._virtual_rect = QRect(0, 0, 1920, 1080)

        # Estado de selección (en coordenadas físicas de imagen)
        self._selection: Rect | None = None
        self._drag_mode: str | None = None  # "select", "move", "resize:<handle>", "draw"
        self._drag_origin_img = QPointF()
        self._orig_selection: Rect | None = None

        # Estado de anotaciones y deshacer/rehacer
        self._annotations: list[Annotation] = []
        self._redo_stack: list[Annotation] = []
        self._active_annotation: Annotation | None = None
        self._auto_transcribe = False

        # Caché para previsualización fluida de difuminado
        self._blur_cache_key: tuple | None = None
        self._blur_cache_pixmap: QPixmap | None = None

        # Herramienta actual
        self._tool = "arrow"
        self._color = config.default_color
        self._size = config.default_stroke_size
        self._blur_mode = config.default_blur_mode

        self._setup_window()
        self._setup_toolbar()
        self._setup_text_editor()
        self._setup_shortcuts()

    def _setup_window(self) -> None:
        self.setWindowFlags(
            Qt.WindowType.FramelessWindowHint
            | Qt.WindowType.WindowStaysOnTopHint
            | Qt.WindowType.Tool
        )
        self.setAttribute(Qt.WidgetAttribute.WA_TranslucentBackground, False)
        self.setMouseTracking(True)
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setCursor(Qt.CursorShape.CrossCursor)

    def _setup_toolbar(self) -> None:
        self._tools_bar = ToolsVerticalBar(self, initial_color=self._color)
        self._actions_bar = ActionsHorizontalBar(self)
        self._style_popover = StylePopover(
            self,
            initial_color=self._color,
            initial_size=self._size,
            initial_blur_mode=self._blur_mode,
        )
        self._tools_bar.hide()
        self._actions_bar.hide()
        self._style_popover.hide()

        self._tools_bar.tool_changed.connect(self._set_tool)
        self._tools_bar.color_picker_toggled.connect(self._toggle_style_popover)
        self._tools_bar.blur_mode_toggle_requested.connect(self._toggle_blur_mode)
        self._tools_bar.blur_mode_selected.connect(self._set_blur_mode)
        self._tools_bar.undo_requested.connect(self.undo)
        self._tools_bar.set_blur_mode(self._blur_mode)

        self._actions_bar.transcribe_requested.connect(self.transcribe_and_close)
        self._actions_bar.copy_requested.connect(self.copy_and_close)
        self._actions_bar.save_requested.connect(self.save_and_close)
        self._actions_bar.close_requested.connect(self.cancel_capture)

        self._style_popover.color_selected.connect(self._set_color)
        self._style_popover.size_selected.connect(self._set_size)
        self._style_popover.blur_mode_selected.connect(self._set_blur_mode)

    def _setup_text_editor(self) -> None:
        self._text_input = QLineEdit(self)
        self._text_input.hide()
        self._text_input.setPlaceholderText("Escribe y pulsa Enter…")
        self._text_input.setStyleSheet(
            """
            QLineEdit {
                background-color: rgba(15, 23, 42, 225);
                color: #FFFFFF;
                border: 1.5px solid #38BDF8;
                border-radius: 6px;
                padding: 4px 8px;
                font-family: "Segoe UI";
                font-size: 14px;
                font-weight: 600;
            }
            """
        )
        self._text_input.returnPressed.connect(self._commit_text_input)
        self._text_anchor_img: QPointF | None = None

    def _setup_shortcuts(self) -> None:
        QShortcut(QKeySequence("Ctrl+Z"), self, self.undo)
        QShortcut(QKeySequence("Ctrl+Y"), self, self.redo)
        QShortcut(QKeySequence("Ctrl+Shift+Z"), self, self.redo)
        QShortcut(QKeySequence("Ctrl+Shift+T"), self, self.transcribe_and_close)
        QShortcut(QKeySequence("Ctrl+C"), self, self.copy_and_close)
        QShortcut(QKeySequence("Ctrl+S"), self, self.save_and_close)

    def start_capture(self, capture: ScreenCapture, auto_transcribe: bool = False) -> None:
        """Inicia una nueva sesión de recorte y edición sobre una captura de pantalla."""
        self._capture = capture
        self._auto_transcribe = auto_transcribe
        self._bg_pixmap = QPixmap.fromImage(pil_to_qimage(capture.image))
        self._selection = None
        self._drag_mode = None
        self._annotations.clear()
        self._redo_stack.clear()
        self._active_annotation = None
        self._invalidate_blur_cache()
        self._text_input.hide()
        self._hide_bars()
        self._tools_bar.set_history_state(False)
        self._set_tool("arrow")

        # Cubrir todo el escritorio virtual en coordenadas lógicas de Qt
        screens = QGuiApplication.screens()
        if screens:
            vrect = screens[0].virtualGeometry()
        else:
            vrect = QRect(0, 0, capture.physical_width, capture.physical_height)
        self._virtual_rect = vrect
        self.setGeometry(vrect)
        self.setCursor(Qt.CursorShape.CrossCursor)
        self.show()
        self.raise_()
        self.activateWindow()
        self.setFocus()
        _force_foreground(int(self.winId()))
        self.update()

    # --- Conversión entre coordenadas lógicas del widget y físicas de imagen ---

    def _scale_factors(self) -> tuple[float, float]:
        if self._capture is None:
            return (1.0, 1.0)
        sx = self._capture.physical_width / max(1, self.width())
        sy = self._capture.physical_height / max(1, self.height())
        return (sx, sy)

    def _widget_to_img(self, pt: QPointF | QPoint) -> QPointF:
        sx, sy = self._scale_factors()
        return QPointF(pt.x() * sx, pt.y() * sy)

    def _img_rect_to_widget(self, rect: Rect) -> QRectF:
        sx, sy = self._scale_factors()
        r = rect.normalized()
        return QRectF(r.x / sx, r.y / sy, r.w / sx, r.h / sy)

    def _clamp_to_selection(self, pt_img: QPointF) -> QPointF:
        if self._selection is None:
            return pt_img
        r = self._selection.normalized()
        return QPointF(
            max(r.x, min(pt_img.x(), r.right)),
            max(r.y, min(pt_img.y(), r.bottom)),
        )

    # --- Gestión de herramientas y caché de difuminado ---

    def _set_tool(self, tool_id: str) -> None:
        if self._text_input.isVisible():
            self._commit_text_input()
        self._tool = tool_id
        self._tools_bar.set_active_tool(tool_id)
        self._style_popover.set_blur_options_visible(tool_id == "blur")

    def _set_color(self, hex_color: str) -> None:
        self._color = hex_color
        self._config.default_color = hex_color
        self._tools_bar.set_color(hex_color)
        self._style_popover.set_color(hex_color)

    def _set_size(self, size: int) -> None:
        self._size = max(1, min(3, int(size)))
        self._config.default_stroke_size = self._size
        self._config.default_blur_strength = self._size
        self._style_popover.set_size(self._size)

    def _set_blur_mode(self, mode: str) -> None:
        self._blur_mode = mode
        self._config.default_blur_mode = mode  # type: ignore[assignment]
        self._config.blur_mode_user_set = True
        self._tools_bar.set_blur_mode(mode)
        self._style_popover.set_blur_mode(mode)

    def _toggle_blur_mode(self) -> None:
        # Clic derecho: Gauss -> Pixel -> Redact -> Gauss
        cycle = {"gaussian": "pixelate", "pixelate": "redact", "redact": "gaussian"}
        next_mode = cycle.get(self._blur_mode, "pixelate")
        self._set_blur_mode(next_mode)

    def _toggle_style_popover(self) -> None:
        if self._style_popover.isVisible():
            self._style_popover.hide()
            return
        self._style_popover.set_blur_options_visible(self._tool == "blur")
        self._style_popover.adjustSize()
        cx, cy = self._tools_bar.color_button_pos_in_parent()
        pw = self._style_popover.width()
        ph = self._style_popover.height()
        px = self._tools_bar.x() + self._tools_bar.width() + 6
        if px + pw > self.width() - 6:
            px = self._tools_bar.x() - pw - 6
        py = max(6, min(cy - ph // 2 + 10, self.height() - ph - 6))
        _ = cx
        self._style_popover.move(px, py)
        self._style_popover.show()
        self._style_popover.raise_()

    def _hide_bars(self) -> None:
        self._tools_bar.hide()
        self._actions_bar.hide()
        self._style_popover.hide()

    def _invalidate_blur_cache(self) -> None:
        self._blur_cache_key = None
        self._blur_cache_pixmap = None

    def _get_blurred_crop_pixmap(self) -> QPixmap | None:
        if self._capture is None or self._selection is None or not self._selection.is_valid():
            return None
        blurs = [a for a in self._annotations if isinstance(a, BlurAnnotation)]
        if isinstance(self._active_annotation, BlurAnnotation) and self._active_annotation.rect.is_valid():
            blurs.append(self._active_annotation)

        if not blurs:
            return None

        sel = self._selection.clamped(self._capture.physical_width, self._capture.physical_height)
        key = (
            sel.to_int_tuple(),
            tuple((b.rect.to_int_tuple(), b.mode, b.strength, b.redact_color) for b in blurs),
        )
        if key == self._blur_cache_key and self._blur_cache_pixmap is not None:
            return self._blur_cache_pixmap

        pil_cropped = apply_blurs_to_crop(self._capture.image, sel, blurs)
        pm = QPixmap.fromImage(pil_to_qimage(pil_cropped))
        self._blur_cache_key = key
        self._blur_cache_pixmap = pm
        return pm

    # --- Posicionamiento inteligente en «L» de las dos mini-barras ---

    def _position_toolbar(self) -> None:
        if self._selection is None or not self._selection.is_valid():
            self._hide_bars()
            return

        self._tools_bar.adjustSize()
        self._actions_bar.adjustSize()
        self._style_popover.hide()

        tools_w = self._tools_bar.width()
        tools_h = self._tools_bar.height()
        act_w = self._actions_bar.width()
        act_h = self._actions_bar.height()
        w_rect = self._img_rect_to_widget(self._selection)

        center_global = self.mapToGlobal(w_rect.center().toPoint())
        screen = QGuiApplication.screenAt(center_global) or QGuiApplication.primaryScreen()
        if screen is not None and screen.availableGeometry().width() >= self.width() * 0.8:
            s_geo = screen.availableGeometry()
            bounds = QRect(self.mapFromGlobal(s_geo.topLeft()), s_geo.size())
        else:
            bounds = self.rect()

        gap = 6

        # Barra horizontal inferior (acciones) alineada al borde derecho del recorte
        ax = int(w_rect.right() - act_w)
        ax = max(bounds.left() + 6, min(ax, bounds.right() - act_w - 6))
        if w_rect.bottom() + gap + act_h <= bounds.bottom() - 4:
            ay = int(w_rect.bottom() + gap)
        elif w_rect.top() - gap - act_h >= bounds.top() + 4:
            ay = int(w_rect.top() - gap - act_h)
        else:
            ay = int(min(bounds.bottom() - act_h - 6, w_rect.bottom() - act_h - 6))
            ay = max(bounds.top() + 6, ay)

        # Barra vertical derecha (herramientas) formando «L» en la esquina inferior derecha
        if w_rect.right() + gap + tools_w <= bounds.right() - 4:
            tx = int(w_rect.right() + gap)
        elif w_rect.left() - gap - tools_w >= bounds.left() + 4:
            tx = int(w_rect.left() - gap - tools_w)
        else:
            tx = int(max(bounds.left() + 6, w_rect.right() - gap - tools_w))

        ty = int(w_rect.bottom() - tools_h)
        ty = max(bounds.top() + 6, min(ty, bounds.bottom() - tools_h - 6))

        # Evitar solape entre ambas barras si una tuvo que meterse hacia dentro
        t_rect = QRect(tx, ty, tools_w, tools_h)
        a_rect = QRect(ax, ay, act_w, act_h)
        if t_rect.intersects(a_rect):
            ty = max(bounds.top() + 6, ay - tools_h - gap)

        self._tools_bar.move(tx, ty)
        self._actions_bar.move(ax, ay)
        self._tools_bar.show()
        self._actions_bar.show()
        self._tools_bar.raise_()
        self._actions_bar.raise_()

    # --- Tiradores de redimensión del área ---

    def _handle_rects(self) -> dict[str, QRectF]:
        if self._selection is None or not self._selection.is_valid():
            return {}
        r = self._img_rect_to_widget(self._selection)
        cx = r.center().x()
        cy = r.center().y()
        hs = HANDLE_SIZE
        half = hs / 2.0
        pts = {
            "tl": QPointF(r.left(), r.top()),
            "t": QPointF(cx, r.top()),
            "tr": QPointF(r.right(), r.top()),
            "r": QPointF(r.right(), cy),
            "br": QPointF(r.right(), r.bottom()),
            "b": QPointF(cx, r.bottom()),
            "bl": QPointF(r.left(), r.bottom()),
            "l": QPointF(r.left(), cy),
        }
        return {k: QRectF(p.x() - half, p.y() - half, hs, hs) for k, p in pts.items()}

    def _hit_test_handle(self, pos: QPointF) -> str | None:
        for name, rect in self._handle_rects().items():
            expanded = rect.adjusted(-4, -4, 4, 4)
            if expanded.contains(pos):
                return name
        return None

    def _cursor_for_handle(self, handle: str | None) -> Qt.CursorShape:
        mapping = {
            "tl": Qt.CursorShape.SizeFDiagCursor,
            "br": Qt.CursorShape.SizeFDiagCursor,
            "tr": Qt.CursorShape.SizeBDiagCursor,
            "bl": Qt.CursorShape.SizeBDiagCursor,
            "t": Qt.CursorShape.SizeVerCursor,
            "b": Qt.CursorShape.SizeVerCursor,
            "l": Qt.CursorShape.SizeHorCursor,
            "r": Qt.CursorShape.SizeHorCursor,
        }
        return mapping.get(handle or "", Qt.CursorShape.CrossCursor)

    # --- Pintado ---

    def paintEvent(self, _event) -> None:
        if self._bg_pixmap is None or self._capture is None:
            return

        painter = QPainter(self)
        painter.setRenderHints(
            QPainter.RenderHint.Antialiasing
            | QPainter.RenderHint.SmoothPixmapTransform
            | QPainter.RenderHint.TextAntialiasing
        )

        # Fondo completo de pantalla
        painter.drawPixmap(self.rect(), self._bg_pixmap)

        # Oscurecimiento fuera de la selección
        dim_color = QColor(0, 0, 0, 125)
        if self._selection is None or not self._selection.is_valid():
            painter.fillRect(self.rect(), dim_color)
            self._draw_hint_banner(painter)
            return

        w_sel = self._img_rect_to_widget(self._selection)
        # 4 bandas oscuras alrededor del recorte
        painter.fillRect(QRectF(0, 0, self.width(), w_sel.top()), dim_color)
        painter.fillRect(QRectF(0, w_sel.bottom(), self.width(), self.height() - w_sel.bottom()), dim_color)
        painter.fillRect(QRectF(0, w_sel.top(), w_sel.left(), w_sel.height()), dim_color)
        painter.fillRect(QRectF(w_sel.right(), w_sel.top(), self.width() - w_sel.right(), w_sel.height()), dim_color)

        # Pintar previsualización real de difuminado dentro del área seleccionada
        blurred_pm = self._get_blurred_crop_pixmap()
        if blurred_pm is not None:
            painter.drawPixmap(w_sel, blurred_pm, QRectF(blurred_pm.rect()))

        # Pintar anotaciones vectoriales recortadas al área seleccionada
        sx, sy = self._scale_factors()
        inv_sx = 1.0 / sx
        inv_sy = 1.0 / sy
        painter.save()
        painter.setClipRect(w_sel)
        for ann in self._annotations:
            draw_vector_annotation(painter, ann, offset_x=0.0, offset_y=0.0, scale_x=inv_sx, scale_y=inv_sy)
        if self._active_annotation is not None:
            if isinstance(self._active_annotation, BlurAnnotation):
                # Borde guía sutil mientras el usuario arrastra el difuminado
                b_rect = self._img_rect_to_widget(self._active_annotation.rect)
                painter.setPen(QPen(QColor("#38BDF8"), 1.5, Qt.PenStyle.DashLine))
                painter.setBrush(Qt.BrushStyle.NoBrush)
                painter.drawRect(b_rect)
            else:
                draw_vector_annotation(
                    painter,
                    self._active_annotation,
                    offset_x=0.0,
                    offset_y=0.0,
                    scale_x=inv_sx,
                    scale_y=inv_sy,
                )
        painter.restore()

        # Marco minimalista punteado de alto contraste (1 px oscuro + 1 px discontinuo blanco)
        painter.setBrush(Qt.BrushStyle.NoBrush)
        painter.setPen(QPen(QColor(0, 0, 0, 175), 1.0))
        painter.drawRect(w_sel)
        dash_pen = QPen(QColor(255, 255, 255, 235), 1.0, Qt.PenStyle.DashLine)
        dash_pen.setDashPattern([4, 4])
        painter.setPen(dash_pen)
        painter.drawRect(w_sel)

        # Tiradores de redimensión compactos (6x6)
        painter.setPen(QPen(QColor(15, 23, 42, 230), 1.0))
        painter.setBrush(QColor("#FFFFFF"))
        for hrect in self._handle_rects().values():
            painter.drawRect(hrect)

        # Pastilla compacta de tamaño en píxeles físicos
        sel_norm = self._selection.normalized()
        dim_text = f"{int(round(sel_norm.w))}×{int(round(sel_norm.h))}"
        font = QFont("Segoe UI", 9)
        font.setBold(True)
        painter.setFont(font)
        fm = painter.fontMetrics()
        tw = fm.horizontalAdvance(dim_text) + 12
        th = fm.height() + 5
        badge_y = w_sel.top() - th - 5 if w_sel.top() - th - 5 >= 4 else w_sel.top() + 5
        badge_rect = QRectF(w_sel.left(), badge_y, tw, th)
        painter.setPen(Qt.PenStyle.NoPen)
        painter.setBrush(QColor(17, 19, 24, 220))
        painter.drawRoundedRect(badge_rect, 4, 4)
        painter.setPen(QColor("#F8FAFC"))
        painter.drawText(badge_rect, Qt.AlignmentFlag.AlignCenter, dim_text)

    def _draw_hint_banner(self, painter: QPainter) -> None:
        msg = "Arrastra para seleccionar el área de captura · Esc para cancelar"
        font = QFont("Segoe UI", 11)
        font.setBold(True)
        painter.setFont(font)
        fm = painter.fontMetrics()
        bw = fm.horizontalAdvance(msg) + 28
        bh = fm.height() + 14
        primary = QGuiApplication.primaryScreen()
        if primary is not None:
            s_geo = primary.availableGeometry()
            local_top = self.mapFromGlobal(s_geo.topLeft())
            cx = local_top.x() + s_geo.width() / 2.0
            top_y = local_top.y() + 18
        else:
            cx = self.width() / 2.0
            top_y = 18
        rect = QRectF(cx - bw / 2.0, top_y, bw, bh)
        painter.setPen(QPen(QColor(255, 255, 255, 40), 1.0))
        painter.setBrush(QColor(15, 23, 42, 220))
        painter.drawRoundedRect(rect, 10, 10)
        painter.setPen(QColor("#F8FAFC"))
        painter.drawText(rect, Qt.AlignmentFlag.AlignCenter, msg)

    # --- Eventos de ratón ---

    def mousePressEvent(self, event: QMouseEvent) -> None:
        if event.button() == Qt.MouseButton.RightButton:
            if self._selection is not None:
                self._selection = None
                self._annotations.clear()
                self._redo_stack.clear()
                self._active_annotation = None
                self._invalidate_blur_cache()
                self._hide_bars()
                self._text_input.hide()
                self.setCursor(Qt.CursorShape.CrossCursor)
                self.update()
            else:
                self.cancel_capture()
            return

        if event.button() != Qt.MouseButton.LeftButton or self._capture is None:
            return

        if self._text_input.isVisible():
            self._commit_text_input()
        if self._style_popover.isVisible():
            self._style_popover.hide()

        pos_w = event.position()
        pos_img = self._widget_to_img(pos_w)

        if self._selection is None:
            self._drag_mode = "select"
            self._drag_origin_img = pos_img
            self._selection = Rect(pos_img.x(), pos_img.y(), 0, 0)
            self._hide_bars()
            self.update()
            return

        # 1. ¿Tirador de redimensión?
        handle = self._hit_test_handle(pos_w)
        if handle is not None:
            self._drag_mode = f"resize:{handle}"
            self._drag_origin_img = pos_img
            self._orig_selection = self._selection.normalized()
            self._hide_bars()
            return

        w_sel = self._img_rect_to_widget(self._selection)
        if not w_sel.contains(pos_w):
            # Fuera del área: iniciar nueva selección si no hay anotaciones, o mover si se mantiene Alt
            if not self._annotations:
                self._drag_mode = "select"
                self._drag_origin_img = pos_img
                self._selection = Rect(pos_img.x(), pos_img.y(), 0, 0)
                self._hide_bars()
                self.update()
            return

        # 2. Mover recorte si se pulsa Espacio/Alt o fuera de dibujo
        if event.modifiers() & Qt.KeyboardModifier.AltModifier:
            self._drag_mode = "move"
            self._drag_origin_img = pos_img
            self._orig_selection = self._selection.normalized()
            self._hide_bars()
            return

        # 3. Herramienta de texto inline
        if self._tool == "text":
            self._open_text_input(pos_w, pos_img)
            return

        # 4. Dibujo de anotación (flecha, difuminado, rectángulo, lápiz)
        self._drag_mode = "draw"
        clamped = self._clamp_to_selection(pos_img)
        self._drag_origin_img = clamped
        stroke = strength_to_stroke(self._size)

        if self._tool == "arrow":
            self._active_annotation = ArrowAnnotation(
                x1=clamped.x(),
                y1=clamped.y(),
                x2=clamped.x(),
                y2=clamped.y(),
                color=self._color,
                stroke_width=stroke,
            )
        elif self._tool == "blur":
            self._active_annotation = BlurAnnotation(
                rect=Rect(clamped.x(), clamped.y(), 0, 0),
                mode=self._blur_mode,  # type: ignore[arg-type]
                strength=self._size,
                redact_color=self._config.resolved_redact_color(),
            )
        elif self._tool == "rect":
            self._active_annotation = RectAnnotation(
                rect=Rect(clamped.x(), clamped.y(), 0, 0),
                color=self._color,
                stroke_width=stroke,
            )
        elif self._tool == "freehand":
            self._active_annotation = FreehandAnnotation(
                points=[(clamped.x(), clamped.y())],
                color=self._color,
                stroke_width=stroke,
            )
        self.update()

    def mouseMoveEvent(self, event: QMouseEvent) -> None:
        if self._capture is None:
            return
        pos_w = event.position()
        pos_img = self._widget_to_img(pos_w)

        if self._drag_mode is None:
            if self._selection is not None:
                h = self._hit_test_handle(pos_w)
                if h:
                    self.setCursor(self._cursor_for_handle(h))
                elif self._img_rect_to_widget(self._selection).contains(pos_w):
                    self.setCursor(Qt.CursorShape.CrossCursor)
                else:
                    self.setCursor(Qt.CursorShape.ArrowCursor)
            else:
                self.setCursor(Qt.CursorShape.CrossCursor)
            return

        if self._drag_mode == "select":
            r = Rect(
                self._drag_origin_img.x(),
                self._drag_origin_img.y(),
                pos_img.x() - self._drag_origin_img.x(),
                pos_img.y() - self._drag_origin_img.y(),
            ).clamped(self._capture.physical_width, self._capture.physical_height)
            self._selection = r
            self.update()
            return

        if self._drag_mode == "move" and self._orig_selection is not None:
            dx = pos_img.x() - self._drag_origin_img.x()
            dy = pos_img.y() - self._drag_origin_img.y()
            nx = max(0.0, min(self._orig_selection.x + dx, self._capture.physical_width - self._orig_selection.w))
            ny = max(0.0, min(self._orig_selection.y + dy, self._capture.physical_height - self._orig_selection.h))
            self._selection = Rect(nx, ny, self._orig_selection.w, self._orig_selection.h)
            self._invalidate_blur_cache()
            self.update()
            return

        if self._drag_mode.startswith("resize:") and self._orig_selection is not None:
            handle = self._drag_mode.split(":", 1)[1]
            self._resize_selection(handle, pos_img)
            self._invalidate_blur_cache()
            self.update()
            return

        if self._drag_mode == "draw" and self._active_annotation is not None:
            clamped = self._clamp_to_selection(pos_img)
            if isinstance(self._active_annotation, ArrowAnnotation):
                self._active_annotation.x2 = clamped.x()
                self._active_annotation.y2 = clamped.y()
            elif isinstance(self._active_annotation, (BlurAnnotation, RectAnnotation)):
                self._active_annotation.rect = Rect(
                    self._drag_origin_img.x(),
                    self._drag_origin_img.y(),
                    clamped.x() - self._drag_origin_img.x(),
                    clamped.y() - self._drag_origin_img.y(),
                ).normalized()
            elif isinstance(self._active_annotation, FreehandAnnotation):
                pts = self._active_annotation.points
                if not pts or abs(pts[-1][0] - clamped.x()) >= 1.5 or abs(pts[-1][1] - clamped.y()) >= 1.5:
                    pts.append((clamped.x(), clamped.y()))
            self.update()

    def mouseReleaseEvent(self, event: QMouseEvent) -> None:
        if event.button() != Qt.MouseButton.LeftButton or self._drag_mode is None:
            return

        mode = self._drag_mode
        self._drag_mode = None

        if mode == "select":
            if self._selection is None or not self._selection.is_valid(min_size=8.0):
                self._selection = None
                self._hide_bars()
            else:
                self._selection = self._selection.normalized()
                if self._auto_transcribe:
                    self.transcribe_and_close()
                    return
                self._position_toolbar()
            self.update()
            return

        if mode == "move" or mode.startswith("resize:"):
            if self._selection is not None and self._selection.is_valid(min_size=8.0):
                self._selection = self._selection.normalized()
                self._position_toolbar()
            self.update()
            return

        if mode == "draw" and self._active_annotation is not None:
            ann = self._active_annotation
            self._active_annotation = None
            if self._is_annotation_meaningful(ann):
                self._annotations.append(ann)
                self._redo_stack.clear()
                self._tools_bar.set_history_state(len(self._annotations) > 0)
                if isinstance(ann, BlurAnnotation):
                    self._invalidate_blur_cache()
            self.update()

    def wheelEvent(self, event: QWheelEvent) -> None:
        if self._selection is None:
            return
        delta = event.angleDelta().y()
        if delta > 0:
            self._set_size(self._size + 1)
        elif delta < 0:
            self._set_size(self._size - 1)

    def _resize_selection(self, handle: str, pos_img: QPointF) -> None:
        if self._orig_selection is None or self._capture is None:
            return
        left = self._orig_selection.x
        top = self._orig_selection.y
        right = self._orig_selection.right
        bottom = self._orig_selection.bottom

        px = max(0.0, min(pos_img.x(), float(self._capture.physical_width)))
        py = max(0.0, min(pos_img.y(), float(self._capture.physical_height)))

        if "l" in handle:
            left = min(px, right - 10.0)
        if "r" in handle:
            right = max(px, left + 10.0)
        if "t" in handle:
            top = min(py, bottom - 10.0)
        if "b" in handle:
            bottom = max(py, top + 10.0)

        self._selection = Rect(left, top, right - left, bottom - top)

    def _is_annotation_meaningful(self, ann: Annotation) -> bool:
        if isinstance(ann, ArrowAnnotation):
            return ((ann.x2 - ann.x1) ** 2 + (ann.y2 - ann.y1) ** 2) >= 25.0
        if isinstance(ann, (BlurAnnotation, RectAnnotation)):
            return ann.rect.is_valid(min_size=6.0)
        if isinstance(ann, FreehandAnnotation):
            return len(ann.points) >= 2
        if isinstance(ann, TextAnnotation):
            return bool(ann.text.strip())
        return False

    # --- Entrada de texto ---

    def _open_text_input(self, pos_w: QPointF, pos_img: QPointF) -> None:
        self._text_anchor_img = self._clamp_to_selection(pos_img)
        self._text_input.clear()
        self._text_input.resize(220, 34)
        x = int(max(4, min(pos_w.x(), self.width() - 224)))
        y = int(max(4, min(pos_w.y() - 17, self.height() - 38)))
        self._text_input.move(x, y)
        self._text_input.show()
        self._text_input.setFocus()

    def _commit_text_input(self) -> None:
        if not self._text_input.isVisible():
            return
        txt = self._text_input.text().strip()
        self._text_input.hide()
        if txt and self._text_anchor_img is not None:
            ann = TextAnnotation(
                x=self._text_anchor_img.x(),
                y=self._text_anchor_img.y(),
                text=txt,
                color=self._color,
                font_size=strength_to_font_size(self._size),
            )
            self._annotations.append(ann)
            self._redo_stack.clear()
            self._tools_bar.set_history_state(True)
            self.update()
        self._text_anchor_img = None
        self.setFocus()

    # --- Acciones de edición y exportación ---

    def keyPressEvent(self, event: QKeyEvent) -> None:
        key = event.key()
        if key == Qt.Key.Key_Escape:
            if self._text_input.isVisible():
                self._text_input.hide()
                self.setFocus()
                return
            self.cancel_capture()
            return

        if self._text_input.isVisible():
            super().keyPressEvent(event)
            return

        if event.modifiers() == Qt.KeyboardModifier.NoModifier:
            if key == Qt.Key.Key_A:
                self._set_tool("arrow")
            elif key == Qt.Key.Key_B:
                self._set_tool("blur")
            elif key == Qt.Key.Key_R:
                self._set_tool("rect")
            elif key == Qt.Key.Key_P:
                self._set_tool("freehand")
            elif key == Qt.Key.Key_T:
                self._set_tool("text")
            elif key == Qt.Key.Key_O:
                self.transcribe_and_close()
            elif key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
                self.copy_and_close()
        super().keyPressEvent(event)

    def undo(self) -> None:
        if not self._annotations:
            return
        ann = self._annotations.pop()
        self._redo_stack.append(ann)
        if isinstance(ann, BlurAnnotation):
            self._invalidate_blur_cache()
        self._tools_bar.set_history_state(len(self._annotations) > 0)
        self.update()

    def redo(self) -> None:
        if not self._redo_stack:
            return
        ann = self._redo_stack.pop()
        self._annotations.append(ann)
        if isinstance(ann, BlurAnnotation):
            self._invalidate_blur_cache()
        self._tools_bar.set_history_state(len(self._annotations) > 0)
        self.update()

    def _effective_crop_rect(self) -> Rect | None:
        if self._capture is None:
            return None
        if self._selection is not None and self._selection.is_valid():
            return self._selection.clamped(self._capture.physical_width, self._capture.physical_height)
        return Rect(0, 0, float(self._capture.physical_width), float(self._capture.physical_height))

    def transcribe_and_close(self) -> None:
        if self._text_input.isVisible():
            self._commit_text_input()
        crop = self._effective_crop_rect()
        if self._capture is None or crop is None:
            return
        cropped_pil = apply_blurs_to_crop(self._capture.image, crop, self._annotations)
        self._cleanup_and_hide()
        self.transcribe_requested.emit(cropped_pil)

    def copy_and_close(self) -> None:
        if self._text_input.isVisible():
            self._commit_text_input()
        crop = self._effective_crop_rect()
        if self._capture is None or crop is None:
            return
        qimg = render_annotated_image(self._capture.image, crop, self._annotations)
        copy_qimage_to_clipboard(qimg)
        dims = f"{qimg.width()} × {qimg.height()} px"
        self._cleanup_and_hide()
        self.finished_copy.emit(dims)

    def save_and_close(self) -> None:
        if self._text_input.isVisible():
            self._commit_text_input()
        crop = self._effective_crop_rect()
        if self._capture is None or crop is None:
            return

        save_dir = self._config.resolved_save_dir()
        save_dir.mkdir(parents=True, exist_ok=True)
        default_name = f"Captura_{datetime.now().strftime('%Y-%m-%d_%H-%M-%S')}.png"
        default_path = save_dir / default_name

        if self._config.quick_save:
            target = default_path
        else:
            self._hide_bars()
            chosen, _ = QFileDialog.getSaveFileName(
                self,
                "Guardar captura PNG",
                str(default_path),
                "Imágenes PNG (*.png)",
            )
            if not chosen:
                self._position_toolbar()
                self.activateWindow()
                self.setFocus()
                return
            target = Path(chosen)
            if target.suffix.lower() != ".png":
                target = target.with_suffix(".png")
            self._config.save_dir = str(target.parent)
            self._config.save()

        export_annotated_png(self._capture.image, crop, self._annotations, target)
        self._cleanup_and_hide()
        self.finished_save.emit(str(target))

    def cancel_capture(self) -> None:
        self._cleanup_and_hide()
        self.cancelled.emit()

    def _cleanup_and_hide(self) -> None:
        self._text_input.hide()
        self._hide_bars()
        self.hide()
        self._capture = None
        self._bg_pixmap = None
        self._invalidate_blur_cache()
