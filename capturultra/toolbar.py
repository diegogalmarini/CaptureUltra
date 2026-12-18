"""Mini-barras flotantes minimalistas en «L» estilo LightShot mejorado."""

from __future__ import annotations

from PySide6.QtCore import QEvent, QSize, Qt, Signal
from PySide6.QtGui import QColor
from PySide6.QtWidgets import (
    QButtonGroup,
    QFrame,
    QGraphicsDropShadowEffect,
    QHBoxLayout,
    QPushButton,
    QToolButton,
    QVBoxLayout,
    QWidget,
)

from capturultra.icons import create_tool_icon

PALETTE_COLORS: list[tuple[str, str]] = [
    ("#FF3B30", "Rojo"),
    ("#FF9500", "Naranja"),
    ("#34C759", "Verde"),
    ("#0A84FF", "Azul"),
    ("#FFFFFF", "Blanco"),
    ("#111111", "Negro"),
]

_BAR_QSS = """
QFrame#CapturUltraMiniBar {
    background-color: rgba(24, 26, 32, 238);
    border: 1px solid rgba(255, 255, 255, 0.14);
    border-radius: 8px;
}
QToolButton {
    background-color: transparent;
    border: 1px solid transparent;
    border-radius: 6px;
    color: #F1F5F9;
}
QToolButton:hover {
    background-color: rgba(255, 255, 255, 0.11);
}
QToolButton:checked {
    background-color: rgba(56, 189, 248, 0.24);
    border: 1px solid rgba(56, 189, 248, 0.85);
}
QToolButton#OcrActionBtn:hover {
    background-color: rgba(139, 92, 246, 0.28);
    border: 1px solid rgba(167, 139, 250, 0.75);
}
QToolButton#CopyActionBtn:hover {
    background-color: rgba(14, 165, 233, 0.25);
    border: 1px solid rgba(56, 189, 248, 0.75);
}
QToolButton#SaveActionBtn:hover {
    background-color: rgba(16, 185, 129, 0.25);
    border: 1px solid rgba(52, 211, 153, 0.75);
}
QToolButton#CloseActionBtn:hover {
    background-color: rgba(239, 68, 68, 0.25);
    border: 1px solid rgba(248, 113, 113, 0.75);
}
QToolButton:disabled {
    opacity: 0.35;
}
"""

BLUR_MODES = ("gaussian", "pixelate", "redact")
BLUR_MODE_LABELS = {"gaussian": "Gaussiano", "pixelate": "Pixelado", "redact": "Tapado"}
# Un icono por modo de privacidad en la barra vertical, en este orden
BLUR_MODE_BUTTONS = (
    ("pixelate", "pixelate", "Pixelado (B) · bloques sólidos, el modo por defecto"),
    ("redact", "redact", "Tapado (B) · color sólido, lo más seguro para claves, tokens y correos"),
    ("gaussian", "gauss", "Desenfoque gaussiano (B) · suave, no sirve para texto pequeño"),
)


def _apply_shadow(widget: QWidget) -> None:
    shadow = QGraphicsDropShadowEffect(widget)
    shadow.setBlurRadius(16)
    shadow.setOffset(0, 3)
    shadow.setColor(QColor(0, 0, 0, 125))
    widget.setGraphicsEffect(shadow)


class StylePopover(QFrame):
    """Mini-panel emergente compacto para elegir color, grosor (S/M/L) y modo de difuminado."""

    color_selected = Signal(str)
    size_selected = Signal(int)
    blur_mode_selected = Signal(str)

    def __init__(
        self,
        parent: QWidget | None = None,
        initial_color: str = "#FF3B30",
        initial_size: int = 2,
        initial_blur_mode: str = "pixelate",
    ) -> None:
        super().__init__(parent)
        self.setObjectName("CapturUltraStylePopover")
        self._color = initial_color
        self._size = max(1, min(3, initial_size))
        self._blur_mode = initial_blur_mode if initial_blur_mode in BLUR_MODES else "pixelate"

        _apply_shadow(self)
        self._build_ui()
        self._apply_styles()
        self.set_color(self._color)
        self.set_size(self._size)
        self.set_blur_mode(self._blur_mode)
        self.set_blur_options_visible(False)
        self.adjustSize()

    def _build_ui(self) -> None:
        root = QVBoxLayout(self)
        root.setContentsMargins(8, 8, 8, 8)
        root.setSpacing(6)

        # 6 puntos de color
        colors_row = QHBoxLayout()
        colors_row.setSpacing(5)
        self._color_buttons: dict[str, QPushButton] = {}
        for hex_color, label in PALETTE_COLORS:
            btn = QPushButton(self)
            btn.setFixedSize(18, 18)
            btn.setCheckable(True)
            btn.setToolTip(label)
            btn.setCursor(Qt.CursorShape.PointingHandCursor)
            btn.clicked.connect(lambda _c=False, c=hex_color: self._pick_color(c))
            self._color_buttons[hex_color] = btn
            colors_row.addWidget(btn)
        root.addLayout(colors_row)

        # Grosor / intensidad S / M / L
        sizes_row = QHBoxLayout()
        sizes_row.setSpacing(4)
        self._size_buttons: dict[int, QPushButton] = {}
        for lv, txt, tip in [
            (1, "S", "Suave / Fino"),
            (2, "M", "Medio"),
            (3, "L", "Fuerte / Grueso"),
        ]:
            sbtn = QPushButton(txt, self)
            sbtn.setCheckable(True)
            sbtn.setFixedHeight(22)
            sbtn.setToolTip(tip)
            sbtn.setCursor(Qt.CursorShape.PointingHandCursor)
            sbtn.clicked.connect(lambda _c=False, v=lv: self._pick_size(v))
            self._size_buttons[lv] = sbtn
            sizes_row.addWidget(sbtn, 1)
        root.addLayout(sizes_row)

        # Modo de difuminado (solo visible cuando Difuminar está activo)
        self._blur_box = QWidget(self)
        bl = QHBoxLayout(self._blur_box)
        bl.setContentsMargins(0, 0, 0, 0)
        bl.setSpacing(4)
        self._btn_gauss = QPushButton("Gauss", self._blur_box)
        self._btn_gauss.setCheckable(True)
        self._btn_gauss.setFixedHeight(22)
        self._btn_gauss.setCursor(Qt.CursorShape.PointingHandCursor)
        self._btn_gauss.clicked.connect(lambda: self._pick_blur_mode("gaussian"))

        self._btn_pixel = QPushButton("Pixel", self._blur_box)
        self._btn_pixel.setCheckable(True)
        self._btn_pixel.setFixedHeight(22)
        self._btn_pixel.setCursor(Qt.CursorShape.PointingHandCursor)
        self._btn_pixel.clicked.connect(lambda: self._pick_blur_mode("pixelate"))

        self._btn_redact = QPushButton("Redact", self._blur_box)
        self._btn_redact.setCheckable(True)
        self._btn_redact.setFixedHeight(22)
        self._btn_redact.setToolTip("Tapado sólido: irreversible, recomendado para claves, tokens y correos")
        self._btn_redact.setCursor(Qt.CursorShape.PointingHandCursor)
        self._btn_redact.clicked.connect(lambda: self._pick_blur_mode("redact"))

        bl.addWidget(self._btn_gauss, 1)
        bl.addWidget(self._btn_pixel, 1)
        bl.addWidget(self._btn_redact, 1)
        root.addWidget(self._blur_box)

    def _apply_styles(self) -> None:
        self.setStyleSheet(
            """
            QFrame#CapturUltraStylePopover {
                background-color: rgba(24, 26, 32, 245);
                border: 1px solid rgba(255, 255, 255, 0.16);
                border-radius: 8px;
            }
            QPushButton {
                background-color: rgba(255, 255, 255, 0.06);
                border: 1px solid rgba(255, 255, 255, 0.12);
                border-radius: 5px;
                color: #E2E8F0;
                font-family: "Segoe UI";
                font-size: 11px;
                font-weight: 600;
                padding: 0 6px;
            }
            QPushButton:hover {
                background-color: rgba(255, 255, 255, 0.14);
            }
            QPushButton:checked {
                background-color: rgba(56, 189, 248, 0.28);
                border: 1px solid rgba(56, 189, 248, 0.9);
                color: #FFFFFF;
            }
            """
        )

    def _pick_color(self, hex_color: str) -> None:
        self.set_color(hex_color)
        self.color_selected.emit(hex_color)
        self.hide()

    def _pick_size(self, lv: int) -> None:
        self.set_size(lv)
        self.size_selected.emit(lv)

    def _pick_blur_mode(self, mode: str) -> None:
        self.set_blur_mode(mode)
        self.blur_mode_selected.emit(mode)

    def set_color(self, hex_color: str) -> None:
        self._color = hex_color
        for c, btn in self._color_buttons.items():
            sel = c.upper() == hex_color.upper()
            btn.setChecked(sel)
            border = "2px solid #38BDF8" if sel else "1px solid rgba(255,255,255,0.45)"
            btn.setStyleSheet(
                f"QPushButton {{ background-color: {c}; border: {border}; border-radius: 9px; padding: 0; }}"
            )

    def set_size(self, size: int) -> None:
        self._size = max(1, min(3, int(size)))
        for lv, btn in self._size_buttons.items():
            btn.setChecked(lv == self._size)

    def set_blur_mode(self, mode: str) -> None:
        self._blur_mode = mode if mode in BLUR_MODES else "pixelate"
        self._btn_gauss.setChecked(self._blur_mode == "gaussian")
        self._btn_pixel.setChecked(self._blur_mode == "pixelate")
        self._btn_redact.setChecked(self._blur_mode == "redact")

    def set_blur_options_visible(self, visible: bool) -> None:
        self._blur_box.setVisible(visible)
        self.adjustSize()


class ToolsVerticalBar(QFrame):
    """Mini-barra vertical derecha (solo iconos) con herramientas, color y deshacer."""

    tool_changed = Signal(str)
    color_picker_toggled = Signal()
    blur_mode_toggle_requested = Signal()
    blur_mode_selected = Signal(str)
    undo_requested = Signal()

    def __init__(self, parent: QWidget | None = None, initial_color: str = "#FF3B30") -> None:
        super().__init__(parent)
        self.setObjectName("CapturUltraMiniBar")
        self._current_tool = "arrow"
        self._current_color = initial_color
        self._blur_mode = "pixelate"

        _apply_shadow(self)
        self._setup_ui()
        self.setStyleSheet(_BAR_QSS)
        self.set_active_tool("arrow")
        self.set_color(initial_color)
        self.set_history_state(False)
        self.adjustSize()

    def _setup_ui(self) -> None:
        layout = QVBoxLayout(self)
        layout.setContentsMargins(4, 5, 4, 5)
        layout.setSpacing(3)

        self._tool_group = QButtonGroup(self)
        self._tool_group.setExclusive(True)
        self._tool_buttons: dict[str, QToolButton] = {}

        tools = [
            ("freehand", "Lápiz (P)"),
            ("arrow", "Flecha (A)"),
            ("rect", "Rectángulo (R)"),
            ("blur", ""),
            ("text", "Texto (T)"),
        ]
        self._blur_buttons: dict[str, QToolButton] = {}
        for tid, tip in tools:
            if tid == "blur":
                for mode, icon_name, mode_tip in BLUR_MODE_BUTTONS:
                    bb = QToolButton(self)
                    bb.setCheckable(True)
                    bb.setIcon(create_tool_icon(icon_name))
                    bb.setIconSize(QSize(16, 16))
                    bb.setFixedSize(26, 26)
                    bb.setToolTip(mode_tip)
                    bb.setCursor(Qt.CursorShape.PointingHandCursor)
                    bb.clicked.connect(lambda _c=False, m=mode: self._on_blur_mode_clicked(m))
                    bb.installEventFilter(self)
                    self._tool_group.addButton(bb)
                    self._blur_buttons[mode] = bb
                    layout.addWidget(bb, 0, Qt.AlignmentFlag.AlignHCenter)
                continue
            btn = QToolButton(self)
            btn.setCheckable(True)
            btn.setIcon(create_tool_icon(tid))
            btn.setIconSize(QSize(16, 16))
            btn.setFixedSize(26, 26)
            btn.setToolTip(tip)
            btn.setCursor(Qt.CursorShape.PointingHandCursor)
            btn.clicked.connect(lambda _c=False, t=tid: self._on_tool_clicked(t))
            self._tool_group.addButton(btn)
            self._tool_buttons[tid] = btn
            layout.addWidget(btn, 0, Qt.AlignmentFlag.AlignHCenter)

        sep = QFrame(self)
        sep.setFrameShape(QFrame.Shape.HLine)
        sep.setFixedHeight(1)
        sep.setFixedWidth(18)
        sep.setStyleSheet("background-color: rgba(255, 255, 255, 0.14); border: none;")
        layout.addWidget(sep, 0, Qt.AlignmentFlag.AlignHCenter)

        # Cuadradito único de color (abre StylePopover al pulsarlo)
        self._btn_color = QPushButton(self)
        self._btn_color.setFixedSize(20, 20)
        self._btn_color.setToolTip("Color y grosor (o usa la rueda del ratón)")
        self._btn_color.setCursor(Qt.CursorShape.PointingHandCursor)
        self._btn_color.clicked.connect(self.color_picker_toggled.emit)
        layout.addWidget(self._btn_color, 0, Qt.AlignmentFlag.AlignHCenter)

        self._btn_undo = QToolButton(self)
        self._btn_undo.setIcon(create_tool_icon("undo"))
        self._btn_undo.setIconSize(QSize(16, 16))
        self._btn_undo.setFixedSize(26, 26)
        self._btn_undo.setToolTip("Deshacer (Ctrl+Z)")
        self._btn_undo.setCursor(Qt.CursorShape.PointingHandCursor)
        self._btn_undo.clicked.connect(self.undo_requested.emit)
        layout.addWidget(self._btn_undo, 0, Qt.AlignmentFlag.AlignHCenter)

    def eventFilter(self, watched, event) -> bool:
        if watched in self._blur_buttons.values() and event.type() == QEvent.Type.MouseButtonPress:
            if event.button() == Qt.MouseButton.RightButton:
                self.set_active_tool("blur")
                self.tool_changed.emit("blur")
                self.blur_mode_toggle_requested.emit()
                return True
        return super().eventFilter(watched, event)

    def _on_blur_mode_clicked(self, mode: str) -> None:
        self.blur_mode_selected.emit(mode)
        self.set_blur_mode(mode)
        self.set_active_tool("blur")
        self.tool_changed.emit("blur")

    def _on_tool_clicked(self, tool_id: str) -> None:
        self.set_active_tool(tool_id)
        self.tool_changed.emit(tool_id)

    def set_active_tool(self, tool_id: str) -> None:
        self._current_tool = tool_id
        for tid, btn in self._tool_buttons.items():
            btn.setChecked(tid == tool_id)
        for mode, btn in self._blur_buttons.items():
            btn.setChecked(tool_id == "blur" and mode == self._blur_mode)

    def set_blur_mode(self, mode: str) -> None:
        self._blur_mode = mode if mode in BLUR_MODES else "pixelate"
        # Marca el icono del modo activo si la herramienta de privacidad está activa
        self.set_active_tool(self._current_tool)

    def set_color(self, hex_color: str) -> None:
        self._current_color = hex_color
        self._btn_color.setStyleSheet(
            f"QPushButton {{ background-color: {hex_color}; border: 1.5px solid rgba(255,255,255,0.8); "
            "border-radius: 4px; padding: 0; }}"
            "QPushButton:hover { border-color: #38BDF8; }"
        )

    def set_history_state(self, can_undo: bool) -> None:
        self._btn_undo.setEnabled(can_undo)

    def color_button_pos_in_parent(self) -> tuple[int, int]:
        pt = self._btn_color.mapTo(self.parentWidget(), self._btn_color.rect().topLeft())
        return (pt.x(), pt.y())


class ActionsHorizontalBar(QFrame):
    """Mini-barra horizontal inferior (solo iconos): Transcribir, Copiar, Guardar, Cerrar."""

    transcribe_requested = Signal()
    copy_requested = Signal()
    save_requested = Signal()
    close_requested = Signal()

    def __init__(self, parent: QWidget | None = None) -> None:
        super().__init__(parent)
        self.setObjectName("CapturUltraMiniBar")
        _apply_shadow(self)
        self._setup_ui()
        self.setStyleSheet(_BAR_QSS)
        self.adjustSize()

    def _setup_ui(self) -> None:
        layout = QHBoxLayout(self)
        layout.setContentsMargins(5, 4, 5, 4)
        layout.setSpacing(3)

        btn_ocr = self._make_btn("ocr", "#C4B5FD", "OcrActionBtn", "Transcribir texto — OCR local (O)", self.transcribe_requested.emit)
        btn_copy = self._make_btn("copy", "#7DD3FC", "CopyActionBtn", "Copiar al portapapeles (Ctrl+C)", self.copy_requested.emit)
        btn_save = self._make_btn("save", "#6EE7B7", "SaveActionBtn", "Guardar PNG (Ctrl+S)", self.save_requested.emit)

        layout.addWidget(btn_ocr)
        layout.addWidget(btn_copy)
        layout.addWidget(btn_save)

        sep = QFrame(self)
        sep.setFrameShape(QFrame.Shape.VLine)
        sep.setFixedWidth(1)
        sep.setFixedHeight(18)
        sep.setStyleSheet("background-color: rgba(255, 255, 255, 0.14); border: none;")
        layout.addWidget(sep)

        btn_close = self._make_btn("close", "#FCA5A5", "CloseActionBtn", "Cancelar (Esc)", self.close_requested.emit)
        layout.addWidget(btn_close)

    def _make_btn(self, icon_name: str, icon_color: str, obj_name: str, tip: str, callback) -> QToolButton:
        btn = QToolButton(self)
        btn.setObjectName(obj_name)
        btn.setIcon(create_tool_icon(icon_name, icon_color))
        btn.setIconSize(QSize(16, 16))
        btn.setFixedSize(26, 26)
        btn.setToolTip(tip)
        btn.setCursor(Qt.CursorShape.PointingHandCursor)
        btn.clicked.connect(callback)
        return btn
