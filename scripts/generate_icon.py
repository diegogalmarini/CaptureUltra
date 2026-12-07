"""Genera assets/capturultra.ico a partir del icono vectorial de CapturUltra."""

from __future__ import annotations

import sys
from pathlib import Path

from PIL import Image
from PySide6.QtGui import QGuiApplication

ROOT = Path(__file__).resolve().parent.parent
if str(ROOT) not in sys.path:
    sys.path.insert(0, str(ROOT))

from capturultra.icons import create_app_icon


def main() -> None:
    app = QGuiApplication.instance() or QGuiApplication(sys.argv)
    icon = create_app_icon(256)
    sizes = [16, 24, 32, 48, 64, 128, 256]
    pil_images: list[Image.Image] = []
    for s in sizes:
        pm = icon.pixmap(s, s)
        qimg = pm.toImage().convertToFormat(pm.toImage().Format.Format_RGBA8888)
        raw = bytes(qimg.constBits())
        img = Image.frombytes("RGBA", (qimg.width(), qimg.height()), raw, "raw", "RGBA")
        pil_images.append(img)

    out_path = ROOT / "assets" / "capturultra.ico"
    out_path.parent.mkdir(parents=True, exist_ok=True)
    pil_images[-1].save(
        out_path,
        format="ICO",
        sizes=[(s, s) for s in sizes],
        append_images=pil_images[:-1],
    )
    print(f"Icono generado en {out_path}")
    _ = app


if __name__ == "__main__":
    main()
