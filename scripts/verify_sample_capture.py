"""Script de prueba real: renderiza una ventana de ejemplo, aplica flecha + difuminado y verifica el PNG."""

from __future__ import annotations

import ctypes
import sys
import time
from pathlib import Path

from PIL import Image, ImageChops, ImageStat
from PySide6.QtCore import Qt
from PySide6.QtGui import QImage
from PySide6.QtWidgets import QApplication, QFrame, QHBoxLayout, QLabel, QPushButton, QVBoxLayout, QWidget

ROOT = Path(__file__).resolve().parent.parent
if str(ROOT) not in sys.path:
    sys.path.insert(0, str(ROOT))

from capturultra.capture import ScreenCapture, capture_virtual_desktop
from capturultra.models import ArrowAnnotation, BlurAnnotation, Rect, RectAnnotation, TextAnnotation
from capturultra.renderer import export_annotated_png


def _enable_dpi() -> None:
    try:
        ctypes.windll.user32.SetProcessDpiAwarenessContext(ctypes.c_void_p(-4))
    except Exception:
        pass


def _edge_energy(img: Image.Image) -> float:
    gray = img.convert("L")
    w, h = gray.size
    dx = ImageChops.difference(gray.crop((1, 0, w, h)), gray.crop((0, 0, w - 1, h)))
    dy = ImageChops.difference(gray.crop((0, 1, w, h)), gray.crop((0, 0, w, h - 1)))
    return ImageStat.Stat(dx).mean[0] + ImageStat.Stat(dy).mean[0]


class SampleTargetWindow(QWidget):
    """Ventana de muestra con un detalle a señalar y datos privados para difuminar."""

    def __init__(self) -> None:
        super().__init__()
        self.setWindowTitle("Panel de Prueba — CapturUltra")
        self.setWindowFlags(Qt.WindowType.FramelessWindowHint | Qt.WindowType.WindowStaysOnTopHint)
        self.setFixedSize(640, 380)
        self.setStyleSheet(
            """
            QWidget {
                background-color: #0F172A;
                color: #F8FAFC;
                font-family: "Segoe UI";
            }
            QFrame#Card {
                background-color: #1E293B;
                border: 1px solid #334155;
                border-radius: 14px;
            }
            QPushButton#ActionBtn {
                background-color: #0284C7;
                color: #FFFFFF;
                border: none;
                border-radius: 8px;
                padding: 10px 18px;
                font-size: 14px;
                font-weight: 700;
            }
            QFrame#SecretBox {
                background-color: #0B1220;
                border: 1px solid #475569;
                border-radius: 10px;
            }
            """
        )

        root = QVBoxLayout(self)
        root.setContentsMargins(22, 22, 22, 22)
        card = QFrame(self)
        card.setObjectName("Card")
        c_layout = QVBoxLayout(card)
        c_layout.setContentsMargins(20, 20, 20, 20)
        c_layout.setSpacing(14)

        top_row = QHBoxLayout()
        title = QLabel("Configuración de Facturación Local", card)
        title.setStyleSheet("font-size: 18px; font-weight: 700; color: #F8FAFC;")
        self.detail_btn = QPushButton("Activar Factura Automática", card)
        self.detail_btn.setObjectName("ActionBtn")
        top_row.addWidget(title)
        top_row.addStretch(1)
        top_row.addWidget(self.detail_btn)
        c_layout.addLayout(top_row)

        subtitle = QLabel("Datos privados de la cuenta (deben quedar difuminados en la captura):", card)
        subtitle.setStyleSheet("font-size: 13px; color: #94A3B8;")
        c_layout.addWidget(subtitle)

        self.secret_box = QFrame(card)
        self.secret_box.setObjectName("SecretBox")
        sb_layout = QVBoxLayout(self.secret_box)
        sb_layout.setContentsMargins(16, 14, 16, 14)
        sb_layout.setSpacing(6)
        for line in (
            "API Key Privada: sk-live-9842-SECRETO-7731",
            "Correo personal: diego.privado@ejemplo.com",
            "Teléfono móvil: +34 612 345 678",
        ):
            lbl = QLabel(line, self.secret_box)
            lbl.setStyleSheet("font-size: 15px; font-weight: 700; color: #F8FAFC;")
            sb_layout.addWidget(lbl)
        c_layout.addWidget(self.secret_box)

        root.addWidget(card)


def _grab_widget_as_capture(win: SampleTargetWindow) -> tuple[ScreenCapture, float]:
    """Captura directamente el framebuffer de la ventana de prueba si el escritorio está aislado."""
    pm = win.grab()
    qimg = pm.toImage().convertToFormat(QImage.Format.Format_RGBA8888)
    raw = bytes(qimg.constBits())
    img = Image.frombytes("RGBA", (qimg.width(), qimg.height()), raw, "raw", "RGBA").convert("RGB")
    dpr = img.width / max(1, win.width())
    return (
        ScreenCapture(
            image=img,
            virtual_left=0,
            virtual_top=0,
            physical_width=img.width,
            physical_height=img.height,
        ),
        dpr,
    )


def main() -> int:
    _enable_dpi()
    app = QApplication(sys.argv)

    win = SampleTargetWindow()
    screen_geo = app.primaryScreen().availableGeometry()
    win.move(
        screen_geo.left() + (screen_geo.width() - win.width()) // 2,
        screen_geo.top() + (screen_geo.height() - win.height()) // 2,
    )
    win.show()
    win.raise_()
    app.processEvents()
    time.sleep(0.35)
    app.processEvents()

    cap = capture_virtual_desktop()
    dpr = win.devicePixelRatioF()
    capture_source = "desktop"

    # Si el proceso corre en un desktop sandbox sin acceso al framebuffer del monitor (imagen negra),
    # usamos la captura directa del framebuffer de la ventana real de muestra.
    if max(v[1] for v in ImageStat.Stat(cap.image).extrema) == 0:
        cap, dpr = _grab_widget_as_capture(win)
        capture_source = "widget_framebuffer"
        crop_rect = Rect(0, 0, cap.physical_width, cap.physical_height)
        origin_x, origin_y = 0.0, 0.0
    else:
        g_tl = win.mapToGlobal(win.rect().topLeft())
        origin_x = float(g_tl.x() - cap.virtual_left)
        origin_y = float(g_tl.y() - cap.virtual_top)
        crop_rect = Rect(
            origin_x * dpr,
            origin_y * dpr,
            win.width() * dpr,
            win.height() * dpr,
        ).clamped(cap.physical_width, cap.physical_height)

    # Coordenadas del botón destacado y del cuadro con datos privados relativas a la ventana
    btn_pos = win.detail_btn.mapTo(win, win.detail_btn.rect().topLeft())
    btn_cx = (btn_pos.x() + win.detail_btn.width() * 0.5) * dpr + (origin_x * dpr if capture_source == "desktop" else 0.0)
    btn_cy = (btn_pos.y() + win.detail_btn.height() * 0.5) * dpr + (origin_y * dpr if capture_source == "desktop" else 0.0)
    btn_rect = Rect(
        (btn_pos.x() + (origin_x if capture_source == "desktop" else 0.0)) * dpr - 6,
        (btn_pos.y() + (origin_y if capture_source == "desktop" else 0.0)) * dpr - 6,
        win.detail_btn.width() * dpr + 12,
        win.detail_btn.height() * dpr + 12,
    )

    sec_pos = win.secret_box.mapTo(win, win.secret_box.rect().topLeft())
    blur_rect = Rect(
        (sec_pos.x() + (origin_x if capture_source == "desktop" else 0.0)) * dpr + 6,
        (sec_pos.y() + (origin_y if capture_source == "desktop" else 0.0)) * dpr + 6,
        win.secret_box.width() * dpr - 12,
        win.secret_box.height() * dpr - 12,
    )

    win.close()
    app.processEvents()

    samples_dir = ROOT / "samples"
    before_path = samples_dir / "captura_ejemplo_antes.png"
    after_path = samples_dir / "captura_ejemplo_exportada.png"

    export_annotated_png(cap.image, crop_rect, [], before_path)

    annotations = [
        BlurAnnotation(rect=blur_rect, mode="gaussian", strength=2),
        RectAnnotation(rect=btn_rect, color="#FF3B30", stroke_width=4),
        ArrowAnnotation(
            x1=btn_cx - 130,
            y1=btn_cy + 82,
            x2=btn_cx - 18,
            y2=btn_cy + 16,
            color="#FF3B30",
            stroke_width=6,
        ),
        TextAnnotation(
            x=btn_cx - 235,
            y=btn_cy + 104,
            text="Pulsa aquí",
            color="#FF3B30",
            font_size=22,
        ),
    ]
    export_annotated_png(cap.image, crop_rect, annotations, after_path)

    before_img = Image.open(before_path).convert("RGB")
    after_img = Image.open(after_path).convert("RGB")

    rel_blur = (
        int(blur_rect.x - crop_rect.x),
        int(blur_rect.y - crop_rect.y),
        int(blur_rect.right - crop_rect.x),
        int(blur_rect.bottom - crop_rect.y),
    )
    e_before = _edge_energy(before_img.crop(rel_blur))
    e_after = _edge_energy(after_img.crop(rel_blur))
    reduction_pct = (1.0 - (e_after / max(0.001, e_before))) * 100.0
    red_pixels = sum(1 for r, g, b in after_img.getdata() if r > 215 and g < 95 and b < 85)

    print(f"Origen de captura: {capture_source} | Resolución: {cap.physical_width}x{cap.physical_height} (DPR={dpr})")
    print(f"Exportado antes: {before_path} ({before_img.size})")
    print(f"Exportado final: {after_path} ({after_img.size})")
    print(f"Energía bordes zona privada -> antes: {e_before:.2f}, después: {e_after:.2f} (reducción: {reduction_pct:.1f}%)")
    print(f"Píxeles rojos de anotación detectados en PNG exportado: {red_pixels}")

    assert after_img.size == before_img.size
    assert reduction_pct > 75.0, "El difuminado en el PNG exportado no redujo suficiente nitidez"
    assert red_pixels > 100, "No se detectaron los píxeles de la flecha/rectángulo rojo"
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
