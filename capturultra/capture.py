"""Captura del escritorio virtual completo a resolución física nativa."""

from __future__ import annotations

from dataclasses import dataclass

import mss
from mss.exception import ScreenShotError
from PIL import Image
from PySide6.QtGui import QGuiApplication, QImage


@dataclass
class ScreenCapture:
    """Resultado de una captura de pantalla del escritorio virtual completo."""

    image: Image.Image
    virtual_left: int
    virtual_top: int
    physical_width: int
    physical_height: int


def _capture_with_qt() -> ScreenCapture:
    """Fallback de captura usando QScreen.grabWindow sobre el escritorio virtual."""
    screens = QGuiApplication.screens()
    if not screens:
        raise RuntimeError("No hay pantallas disponibles para capturar.")
    primary = QGuiApplication.primaryScreen() or screens[0]
    vgeo = primary.virtualGeometry()
    pm = primary.grabWindow(0, vgeo.x(), vgeo.y(), vgeo.width(), vgeo.height())
    if pm.isNull():
        raise RuntimeError("QScreen.grabWindow devolvió una captura nula.")
    qimg = pm.toImage().convertToFormat(QImage.Format.Format_RGBA8888)
    raw = bytes(qimg.constBits())
    img = Image.frombytes("RGBA", (qimg.width(), qimg.height()), raw, "raw", "RGBA").convert("RGB")
    return ScreenCapture(
        image=img,
        virtual_left=int(vgeo.x()),
        virtual_top=int(vgeo.y()),
        physical_width=img.width,
        physical_height=img.height,
    )


def capture_virtual_desktop() -> ScreenCapture:
    """Captura todos los monitores en una sola imagen RGB a resolución física nativa."""
    try:
        with mss.mss() as sct:
            # monitors[0] representa el bounding box del escritorio virtual completo
            monitor = sct.monitors[0]
            raw = sct.grab(monitor)
            img = Image.frombytes("RGB", raw.size, raw.bgra, "raw", "BGRX")
            return ScreenCapture(
                image=img,
                virtual_left=int(monitor["left"]),
                virtual_top=int(monitor["top"]),
                physical_width=img.width,
                physical_height=img.height,
            )
    except ScreenShotError:
        if QGuiApplication.instance() is not None:
            return _capture_with_qt()
        raise
