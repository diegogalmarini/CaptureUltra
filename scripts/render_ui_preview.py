"""Genera capturas de vista previa reales de la interfaz de CapturUltra en modo offscreen (cero GPU)."""

from __future__ import annotations

import os
import sys
from pathlib import Path

os.environ.setdefault("QT_QPA_PLATFORM", "offscreen")
os.environ.setdefault("QT_OPENGL", "software")
os.environ.setdefault("QT_QPA_FONTDIR", r"C:\Windows\Fonts")

from PIL import Image, ImageDraw, ImageFont
from PySide6.QtCore import QRect
from PySide6.QtGui import QFont, QFontDatabase, QPixmap
from PySide6.QtWidgets import QApplication

ROOT = Path(__file__).resolve().parent.parent
if str(ROOT) not in sys.path:
    sys.path.insert(0, str(ROOT))

from capturultra.capture import ScreenCapture
from capturultra.config import AppConfig
from capturultra.hotkeys import GlobalHotkeyManager
from capturultra.models import (
    ArrowAnnotation,
    BlurAnnotation,
    Rect,
    RectAnnotation,
    TextAnnotation,
)
from capturultra.ocr import transcribe_image_with_language
from capturultra.overlay import CaptureOverlay
from capturultra.renderer import pil_to_qimage
from capturultra.settings_dialog import SettingsDialog
from capturultra.transcription_dialog import TranscriptionDialog


def _build_mock_desktop(width: int = 1280, height: int = 760) -> tuple[Image.Image, Rect]:
    """Compone un escritorio de ejemplo con la tarjeta de muestra en el centro."""
    bg = Image.new("RGB", (width, height), (18, 24, 38))
    draw = ImageDraw.Draw(bg)

    # Barra superior tipo escritorio/navegador para dar contexto visual realista
    draw.rectangle((0, 0, width, 44), fill=(11, 15, 25))
    try:
        ui_font = ImageFont.truetype("segoeui.ttf", 15)
        mono_font = ImageFont.truetype("consola.ttf", 14)
    except OSError:
        ui_font = ImageFont.load_default()
        mono_font = ImageFont.load_default()

    draw.text((22, 12), "Panel de Administración Local — Facturación y Claves", fill=(203, 213, 225), font=ui_font)
    draw.text((width - 170, 12), "Windows 11 · Local", fill=(100, 116, 139), font=ui_font)

    # Bloques de fondo simulando un escritorio con documentos detrás
    draw.rounded_rectangle((48, 84, 340, 320), radius=12, fill=(26, 34, 52), outline=(45, 58, 82))
    draw.text((68, 106), "Notas rápidas", fill=(148, 163, 184), font=ui_font)
    draw.text((68, 142), "- Revisar facturas Q4\n- Enviar captura sin clave", fill=(100, 116, 139), font=mono_font)

    draw.rounded_rectangle((940, 110, 1235, 360), radius=12, fill=(26, 34, 52), outline=(45, 58, 82))
    draw.text((962, 134), "Actividad reciente", fill=(148, 163, 184), font=ui_font)

    # Barra de tareas inferior simulada
    draw.rectangle((0, height - 44, width, height), fill=(10, 14, 23))
    draw.text((22, height - 30), "Inicio   |   Explorador   |   CapturUltra (Listo: Imp Pant)", fill=(148, 163, 184), font=ui_font)

    # Pegar la tarjeta real de muestra en el centro
    card_path = ROOT / "samples" / "captura_ejemplo_antes.png"
    card = Image.open(card_path).convert("RGB")
    cx = (width - card.width) // 2
    cy = 108
    bg.paste(card, (cx, cy))
    sel_rect = Rect(float(cx), float(cy), float(card.width), float(card.height))
    return bg, sel_rect


def render_overlay_preview(cfg: AppConfig, out_path: Path) -> None:
    desktop_img, sel = _build_mock_desktop(1280, 760)
    cap = ScreenCapture(
        image=desktop_img,
        virtual_left=0,
        virtual_top=0,
        physical_width=desktop_img.width,
        physical_height=desktop_img.height,
    )

    overlay = CaptureOverlay(cfg)
    overlay._capture = cap
    overlay._bg_pixmap = QPixmap.fromImage(pil_to_qimage(desktop_img))
    overlay._virtual_rect = QRect(0, 0, desktop_img.width, desktop_img.height)
    overlay.setGeometry(overlay._virtual_rect)
    overlay._selection = sel

    # Anotaciones de ejemplo equivalentes a un flujo real:
    # 1) Difuminar datos privados en la parte inferior de la tarjeta
    # 2) Rectángulo + flecha roja señalando el botón de acción + etiqueta
    blur_rect = Rect(sel.x + 60, sel.y + 286, sel.w - 120, 135)
    btn_rect = Rect(sel.x + 474, sel.y + 46, 276, 58)
    overlay._annotations = [
        BlurAnnotation(rect=blur_rect, mode="gaussian", strength=2),
        RectAnnotation(rect=btn_rect, color="#FF3B30", stroke_width=4),
        ArrowAnnotation(
            x1=sel.x + 470,
            y1=sel.y + 155,
            x2=sel.x + 592,
            y2=sel.y + 92,
            color="#FF3B30",
            stroke_width=6,
        ),
        TextAnnotation(
            x=sel.x + 365,
            y=sel.y + 180,
            text="Pulsa aquí",
            color="#FF3B30",
            font_size=22,
        ),
    ]
    overlay._tools_bar.set_history_state(True)
    overlay._set_tool("arrow")
    overlay._invalidate_blur_cache()
    overlay._position_toolbar()
    overlay.show()
    QApplication.processEvents()

    pm = overlay.grab()
    pm.save(str(out_path), "PNG")
    overlay.close()
    QApplication.processEvents()


def render_light_overlay_preview(cfg: AppConfig, out_path: Path) -> None:
    """Renderiza una vista sobre fondo claro estilo documento/web con recorte compacto (460x340)."""
    width, height = 1000, 620
    bg = Image.new("RGB", (width, height), (244, 246, 250))
    draw = ImageDraw.Draw(bg)
    try:
        title_font = ImageFont.truetype("segoeuib.ttf", 20)
        body_font = ImageFont.truetype("segoeui.ttf", 14)
    except OSError:
        title_font = ImageFont.load_default()
        body_font = ImageFont.load_default()

    # Simular barra superior clara de app y bloques de texto
    draw.rectangle((0, 0, width, 44), fill=(255, 255, 255))
    draw.line((0, 44, width, 44), fill=(226, 232, 240), width=1)
    draw.text((24, 12), "Documento de ejemplo — Vista clara minimalista", fill=(30, 41, 59), font=title_font)

    draw.rounded_rectangle((60, 80, 940, 560), radius=10, fill=(255, 255, 255), outline=(226, 232, 240))
    draw.text((92, 108), "Resumen de acceso y credenciales locales", fill=(15, 23, 42), font=title_font)
    lines = [
        "1. Selecciona el área exacta que quieres compartir o transcribir.",
        "2. Marca el detalle con una flecha roja o difumina datos sensibles:",
        "   Token de acceso: cu-local-8841-PRIVADO-2026",
        "   Cuenta asociada: diego.privado@ejemplo.com",
        "3. Pulsa O para transcribir, Ctrl+C para copiar o Ctrl+S para guardar PNG.",
    ]
    y = 158
    for ln in lines:
        draw.text((92, y), ln, fill=(51, 65, 85), font=body_font)
        y += 38

    draw.rounded_rectangle((92, 360, 310, 404), radius=8, fill=(2, 132, 199))
    draw.text((120, 372), "Confirmar operación", fill=(255, 255, 255), font=body_font)

    cap = ScreenCapture(
        image=bg,
        virtual_left=0,
        virtual_top=0,
        physical_width=width,
        physical_height=height,
    )
    overlay = CaptureOverlay(cfg)
    overlay._capture = cap
    overlay._bg_pixmap = QPixmap.fromImage(pil_to_qimage(bg))
    overlay._virtual_rect = QRect(0, 0, width, height)
    overlay.setGeometry(overlay._virtual_rect)

    sel = Rect(210.0, 145.0, 460.0, 310.0)
    overlay._selection = sel
    overlay._annotations = [
        BlurAnnotation(rect=Rect(225.0, 228.0, 365.0, 74.0), mode="gaussian", strength=2),
        ArrowAnnotation(x1=380.0, y1=332.0, x2=295.0, y2=376.0, color="#FF3B30", stroke_width=5),
    ]
    overlay._tools_bar.set_history_state(True)
    overlay._set_tool("arrow")
    overlay._invalidate_blur_cache()
    overlay._position_toolbar()
    overlay.show()
    QApplication.processEvents()

    overlay.grab().save(str(out_path), "PNG")
    overlay.close()
    QApplication.processEvents()


def render_transcription_preview(cfg: AppConfig, out_path: Path) -> str:
    card_path = ROOT / "samples" / "captura_ejemplo_antes.png"
    card_img = Image.open(card_path).convert("RGB")
    res = transcribe_image_with_language(card_img, language_tag=cfg.ocr_language)

    dlg = TranscriptionDialog(
        cfg,
        source_image=card_img,
        initial_text=res.text,
        auto_copied=True,
        detected_language=res.language_name,
        auto_detected=res.auto_detected,
    )
    dlg.resize(770, 440)
    dlg.show()
    QApplication.processEvents()

    dlg.grab().save(str(out_path), "PNG")
    dlg.close()
    QApplication.processEvents()
    return f"[{res.language_name} ({res.language_tag}) | auto={res.auto_detected}]\n{res.text}"


def render_settings_preview(cfg: AppConfig, out_path: Path) -> None:
    hm = GlobalHotkeyManager()
    dlg = SettingsDialog(cfg, hm)
    dlg.adjustSize()
    dlg.show()
    QApplication.processEvents()

    dlg.grab().save(str(out_path), "PNG")
    dlg.close()
    QApplication.processEvents()


def main() -> int:
    app = QApplication(sys.argv)
    fonts_dir = Path(r"C:\Windows\Fonts")
    for fname in ("segoeui.ttf", "segoeuib.ttf", "seguisb.ttf", "consola.ttf"):
        fpath = fonts_dir / fname
        if fpath.exists():
            QFontDatabase.addApplicationFont(str(fpath))
    app.setFont(QFont("Segoe UI", 10))
    cfg = AppConfig(ocr_language="auto")
    samples = ROOT / "samples"
    samples.mkdir(parents=True, exist_ok=True)

    p1 = samples / "preview_overlay_barra.png"
    p1_light = samples / "preview_overlay_claro.png"
    p2 = samples / "preview_transcripcion.png"
    p3 = samples / "preview_configuracion.png"

    render_overlay_preview(cfg, p1)
    render_light_overlay_preview(cfg, p1_light)
    ocr_text = render_transcription_preview(cfg, p2)
    render_settings_preview(cfg, p3)

    print("Generadas las vistas previas:")
    print(f"1. {p1}")
    print(f"2. {p1_light}")
    print(f"3. {p2}")
    print(f"4. {p3}")
    print("--- Texto OCR real transcrito en preview ---")
    print(ocr_text)
    _ = app
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
