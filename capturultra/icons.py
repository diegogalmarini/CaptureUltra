"""Iconos vectoriales limpios generados con QPainter para la barra y el icono de CapturUltra."""

from __future__ import annotations

from PySide6.QtCore import QPointF, QRectF, Qt
from PySide6.QtGui import QColor, QIcon, QLinearGradient, QPainter, QPainterPath, QPen, QPixmap, QPolygonF


def _new_pixmap(size: int) -> QPixmap:
    pm = QPixmap(size, size)
    pm.fill(Qt.GlobalColor.transparent)
    return pm


def create_app_icon(size: int = 64) -> QIcon:
    """Icono principal de CapturUltra: visor moderno azul-cian sobre fondo oscuro redondeado."""
    icon = QIcon()
    for s in (16, 24, 32, 48, 64, 128, 256):
        if s > size and size >= 64 and s > 64:
            continue
        pm = _new_pixmap(s)
        p = QPainter(pm)
        p.setRenderHints(QPainter.RenderHint.Antialiasing | QPainter.RenderHint.SmoothPixmapTransform)

        pad = s * 0.08
        bg_rect = QRectF(pad, pad, s - 2 * pad, s - 2 * pad)
        grad = QLinearGradient(bg_rect.topLeft(), bg_rect.bottomRight())
        grad.setColorAt(0.0, QColor("#0F172A"))
        grad.setColorAt(1.0, QColor("#1E293B"))
        p.setPen(QPen(QColor("#38BDF8"), max(1.0, s * 0.04)))
        p.setBrush(grad)
        p.drawRoundedRect(bg_rect, s * 0.22, s * 0.22)

        # Esquinas de encuadre de captura
        m = s * 0.24
        c_len = s * 0.16
        pen = QPen(QColor("#38BDF8"), max(1.5, s * 0.08), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap)
        p.setPen(pen)
        p.setBrush(Qt.BrushStyle.NoBrush)

        # Arriba izquierda
        p.drawLine(QPointF(m, m + c_len), QPointF(m, m))
        p.drawLine(QPointF(m, m), QPointF(m + c_len, m))
        # Arriba derecha
        p.drawLine(QPointF(s - m - c_len, m), QPointF(s - m, m))
        p.drawLine(QPointF(s - m, m), QPointF(s - m, m + c_len))
        # Abajo izquierda
        p.drawLine(QPointF(m, s - m - c_len), QPointF(m, s - m))
        p.drawLine(QPointF(m, s - m), QPointF(m + c_len, s - m))
        # Abajo derecha
        p.drawLine(QPointF(s - m - c_len, s - m), QPointF(s - m, s - m))
        p.drawLine(QPointF(s - m, s - m - c_len), QPointF(s - m, s - m))

        # Destello central
        p.setPen(Qt.PenStyle.NoPen)
        p.setBrush(QColor("#F43F5E"))
        r = s * 0.11
        p.drawEllipse(QPointF(s * 0.5, s * 0.5), r, r)
        p.end()
        icon.addPixmap(pm)
    return icon


def create_tool_icon(name: str, color: str = "#F1F5F9", size: int = 20) -> QIcon:
    """Genera iconos vectoriales nítidos para cada botón de la barra flotante."""
    pm = _new_pixmap(size * 2)  # 2x para máxima nitidez en HiDPI
    pm.setDevicePixelRatio(2.0)
    s = float(size)
    p = QPainter(pm)
    p.setRenderHint(QPainter.RenderHint.Antialiasing)

    fg = QColor(color)
    pen = QPen(fg, 1.8, Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap, Qt.PenJoinStyle.RoundJoin)
    p.setPen(pen)
    p.setBrush(Qt.BrushStyle.NoBrush)

    if name == "arrow":
        p.drawLine(QPointF(s * 0.22, s * 0.78), QPointF(s * 0.76, s * 0.24))
        p.drawLine(QPointF(s * 0.44, s * 0.24), QPointF(s * 0.76, s * 0.24))
        p.drawLine(QPointF(s * 0.76, s * 0.24), QPointF(s * 0.76, s * 0.56))

    elif name == "redact":
        # Tapado: bloque sólido entre dos líneas de texto
        p.drawLine(QPointF(s * 0.20, s * 0.22), QPointF(s * 0.62, s * 0.22))
        p.drawLine(QPointF(s * 0.20, s * 0.78), QPointF(s * 0.70, s * 0.78))
        p.setPen(Qt.PenStyle.NoPen)
        p.setBrush(fg)
        p.drawRoundedRect(QRectF(s * 0.16, s * 0.36, s * 0.68, s * 0.28), 1.5, 1.5)

    elif name == "gauss":
        # Gaussiano: gota con dos líneas de difuminado
        drop = QPainterPath()
        drop.moveTo(s * 0.50, s * 0.16)
        drop.cubicTo(s * 0.62, s * 0.32, s * 0.76, s * 0.46, s * 0.76, s * 0.60)
        drop.arcTo(QRectF(s * 0.24, s * 0.34, s * 0.52, s * 0.52), 0.0, -180.0)
        drop.cubicTo(s * 0.24, s * 0.46, s * 0.38, s * 0.32, s * 0.50, s * 0.16)
        p.drawPath(drop)
        p.drawLine(QPointF(s * 0.40, s * 0.60), QPointF(s * 0.60, s * 0.60))
        p.drawLine(QPointF(s * 0.44, s * 0.70), QPointF(s * 0.56, s * 0.70))

    elif name in ("blur", "pixelate"):
        # Pixelado: cuadrícula de bloques
        cell = s * 0.18
        start = s * 0.22
        p.setPen(Qt.PenStyle.NoPen)
        for row in range(3):
            for col in range(3):
                alpha = 230 if (row + col) % 2 == 0 else 115
                c = QColor(fg)
                c.setAlpha(alpha)
                p.setBrush(c)
                p.drawRoundedRect(
                    QRectF(start + col * (cell + 1.2), start + row * (cell + 1.2), cell, cell),
                    1.5,
                    1.5,
                )

    elif name == "rect":
        p.drawRoundedRect(QRectF(s * 0.22, s * 0.26, s * 0.56, s * 0.48), 2.5, 2.5)

    elif name == "freehand":
        path = QPainterPath()
        path.moveTo(s * 0.2, s * 0.68)
        path.cubicTo(s * 0.35, s * 0.22, s * 0.55, s * 0.8, s * 0.8, s * 0.32)
        p.drawPath(path)

    elif name == "text":
        p.drawLine(QPointF(s * 0.24, s * 0.25), QPointF(s * 0.76, s * 0.25))
        p.drawLine(QPointF(s * 0.5, s * 0.25), QPointF(s * 0.5, s * 0.78))
        p.drawLine(QPointF(s * 0.38, s * 0.78), QPointF(s * 0.62, s * 0.78))

    elif name == "undo":
        path = QPainterPath()
        path.moveTo(s * 0.32, s * 0.42)
        path.lineTo(s * 0.62, s * 0.42)
        path.arcTo(QRectF(s * 0.45, s * 0.42, s * 0.32, s * 0.32), 90, -180)
        path.lineTo(s * 0.44, s * 0.74)
        p.drawPath(path)
        p.drawLine(QPointF(s * 0.32, s * 0.42), QPointF(s * 0.44, s * 0.3))
        p.drawLine(QPointF(s * 0.32, s * 0.42), QPointF(s * 0.44, s * 0.54))

    elif name == "redo":
        path = QPainterPath()
        path.moveTo(s * 0.68, s * 0.42)
        path.lineTo(s * 0.38, s * 0.42)
        path.arcTo(QRectF(s * 0.23, s * 0.42, s * 0.32, s * 0.32), 90, 180)
        path.lineTo(s * 0.56, s * 0.74)
        p.drawPath(path)
        p.drawLine(QPointF(s * 0.68, s * 0.42), QPointF(s * 0.56, s * 0.3))
        p.drawLine(QPointF(s * 0.68, s * 0.42), QPointF(s * 0.56, s * 0.54))

    elif name == "copy":
        p.drawRoundedRect(QRectF(s * 0.34, s * 0.34, s * 0.44, s * 0.46), 2.0, 2.0)
        p.drawLine(QPointF(s * 0.22, s * 0.62), QPointF(s * 0.22, s * 0.22))
        p.drawLine(QPointF(s * 0.22, s * 0.22), QPointF(s * 0.62, s * 0.22))

    elif name == "save":
        # Bandeja + flecha hacia abajo
        p.drawLine(QPointF(s * 0.5, s * 0.2), QPointF(s * 0.5, s * 0.62))
        p.drawLine(QPointF(s * 0.34, s * 0.46), QPointF(s * 0.5, s * 0.62))
        p.drawLine(QPointF(s * 0.66, s * 0.46), QPointF(s * 0.5, s * 0.62))
        p.drawLine(QPointF(s * 0.22, s * 0.66), QPointF(s * 0.22, s * 0.78))
        p.drawLine(QPointF(s * 0.22, s * 0.78), QPointF(s * 0.78, s * 0.78))
        p.drawLine(QPointF(s * 0.78, s * 0.78), QPointF(s * 0.78, s * 0.66))

    elif name == "close":
        p.drawLine(QPointF(s * 0.28, s * 0.28), QPointF(s * 0.72, s * 0.72))
        p.drawLine(QPointF(s * 0.72, s * 0.28), QPointF(s * 0.28, s * 0.72))

    elif name == "check":
        p.drawPolygon(QPolygonF([]))
        p.drawLine(QPointF(s * 0.24, s * 0.52), QPointF(s * 0.44, s * 0.72))
        p.drawLine(QPointF(s * 0.44, s * 0.72), QPointF(s * 0.78, s * 0.3))

    elif name == "ocr":
        # Marco de escaneo con líneas de texto transcrito en el centro
        p.drawLine(QPointF(s * 0.2, s * 0.34), QPointF(s * 0.2, s * 0.2))
        p.drawLine(QPointF(s * 0.2, s * 0.2), QPointF(s * 0.34, s * 0.2))
        p.drawLine(QPointF(s * 0.66, s * 0.2), QPointF(s * 0.8, s * 0.2))
        p.drawLine(QPointF(s * 0.8, s * 0.2), QPointF(s * 0.8, s * 0.34))
        p.drawLine(QPointF(s * 0.2, s * 0.66), QPointF(s * 0.2, s * 0.8))
        p.drawLine(QPointF(s * 0.2, s * 0.8), QPointF(s * 0.34, s * 0.8))
        p.drawLine(QPointF(s * 0.66, s * 0.8), QPointF(s * 0.8, s * 0.8))
        p.drawLine(QPointF(s * 0.8, s * 0.8), QPointF(s * 0.8, s * 0.66))
        p.drawLine(QPointF(s * 0.32, s * 0.39), QPointF(s * 0.68, s * 0.39))
        p.drawLine(QPointF(s * 0.32, s * 0.51), QPointF(s * 0.68, s * 0.51))
        p.drawLine(QPointF(s * 0.32, s * 0.63), QPointF(s * 0.54, s * 0.63))

    p.end()
    return QIcon(pm)
