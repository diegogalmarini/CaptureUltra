"""Copia de imágenes renderizadas al portapapeles de Windows."""

from __future__ import annotations

from PySide6.QtCore import QBuffer, QIODevice, QMimeData
from PySide6.QtGui import QGuiApplication, QImage


def copy_qimage_to_clipboard(qimage: QImage) -> None:
    """Copia un QImage al portapapeles como imagen nativa y como PNG MIME."""
    clipboard = QGuiApplication.clipboard()
    if clipboard is None:
        raise RuntimeError("No hay portapapeles disponible sin una QGuiApplication activa.")

    mime = QMimeData()
    mime.setImageData(qimage)

    buf = QBuffer()
    buf.open(QIODevice.OpenModeFlag.WriteOnly)
    qimage.save(buf, "PNG")
    mime.setData("image/png", buf.data())
    buf.close()

    clipboard.setMimeData(mime)
