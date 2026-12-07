"""Genera 10 propuestas de logo de silueta libre (sin cuadrado de fondo) para CapturUltra."""

from __future__ import annotations

import argparse
import math
import os
import sys
from pathlib import Path

os.environ.setdefault("QT_QPA_PLATFORM", "offscreen")
os.environ.setdefault("QT_OPENGL", "software")
os.environ.setdefault("QT_QPA_FONTDIR", r"C:\Windows\Fonts")

from PIL import Image
from PySide6.QtCore import QPointF, QRectF, Qt
from PySide6.QtGui import (
    QColor,
    QFont,
    QFontDatabase,
    QGuiApplication,
    QImage,
    QLinearGradient,
    QPainter,
    QPainterPath,
    QPen,
    QPixmap,
    QPolygonF,
    QRadialGradient,
)

ROOT = Path(__file__).resolve().parent.parent

LOGO_INFOS_V3: list[tuple[int, str, str]] = [
    (11, "Tijera Cristal", "Hojas cian y lila translúcidas"),
    (12, "Capas de Vidrio", "Láminas Fluent superpuestas"),
    (13, "Iris Prisma", "Ojo geométrico de captura y OCR"),
    (14, "Rayo Snap", "Rayo ámbar-coral-magenta rápido"),
    (15, "Ala Origami", "Planos turquesa y azul real"),
    (16, "Doble Ventana", "Marcos violeta + cian translúcido"),
    (17, "Gota Líquida", "Gota Apple Liquid Glass azul"),
    (18, "Anillo Enfoque 3D", "Cintas esmeralda e índigo"),
    (19, "Diamante Facetas", "4 facetas cristalinas brillantes"),
    (20, "Lupa Cristal", "Lupa azul-violeta con lente claro"),
]

LOGO_INFOS: list[tuple[int, str, str]] = [
    (1, "Encuadre Cristal", "4 esquinas abiertas + núcleo brillante"),
    (2, "Recorte Prisma", "Escuadras entrelazadas índigo-cian"),
    (3, "Pluma Fluida", "Pluma violeta-cian sin caja (guiño LightShot)"),
    (4, "Lente Líquido", "Esfera de vidrio azul 3D flotante"),
    (5, "Cámara Minimal", "Silueta limpia azul-índigo sin fondo"),
    (6, "Encuadre Destello", "Esquinas + chispa de captura y OCR"),
    (7, "Arcos de Enfoque", "Dos arcos coral-violeta + punto central"),
    (8, "Mira Zafiro", "Retícula circular moderna azul-turquesa"),
    (9, "Monograma «C»", "C geométrica de captura + punto cian"),
    (10, "Obturador Pétalos", "Diafragma abierto multicolor suave"),
]


def _draw_corner_brackets(p: QPainter, s: float, margin: float, seg: float, brush_or_color, width: float) -> None:
    pen = QPen(brush_or_color, width, Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap, Qt.PenJoinStyle.RoundJoin)
    p.setPen(pen)
    p.setBrush(Qt.BrushStyle.NoBrush)
    p.drawLine(QPointF(margin, margin + seg), QPointF(margin, margin))
    p.drawLine(QPointF(margin, margin), QPointF(margin + seg, margin))
    p.drawLine(QPointF(s - margin - seg, margin), QPointF(s - margin, margin))
    p.drawLine(QPointF(s - margin, margin), QPointF(s - margin, margin + seg))
    p.drawLine(QPointF(margin, s - margin - seg), QPointF(margin, s - margin))
    p.drawLine(QPointF(margin, s - margin), QPointF(margin + seg, s - margin))
    p.drawLine(QPointF(s - margin - seg, s - margin), QPointF(s - margin, s - margin))
    p.drawLine(QPointF(s - margin, s - margin - seg), QPointF(s - margin, s - margin))


def draw_logo(p: QPainter, index: int, size: int) -> None:
    """Dibuja cada logo en silueta libre 100% transparente (sin cuadrado de fondo)."""
    s = float(size)
    p.save()
    p.setRenderHints(QPainter.RenderHint.Antialiasing | QPainter.RenderHint.SmoothPixmapTransform)
    cx, cy = s * 0.5, s * 0.5

    if index == 1:
        # 1. Encuadre Cristal: 4 esquinas con degradado azul -> cian + círculo luminoso central
        g = QLinearGradient(QPointF(s * 0.12, s * 0.12), QPointF(s * 0.88, s * 0.88))
        g.setColorAt(0.0, QColor("#0284C7"))
        g.setColorAt(1.0, QColor("#06B6D4"))
        _draw_corner_brackets(p, s, s * 0.14, s * 0.22, g, max(2.2, s * 0.115))

        rg = QRadialGradient(QPointF(cx - s * 0.04, cy - s * 0.04), s * 0.24)
        rg.setColorAt(0.0, QColor("#67E8F9"))
        rg.setColorAt(0.55, QColor("#0EA5E9"))
        rg.setColorAt(1.0, QColor("#0369A1"))
        p.setPen(Qt.PenStyle.NoPen)
        p.setBrush(rg)
        p.drawEllipse(QPointF(cx, cy), s * 0.16, s * 0.16)

    elif index == 2:
        # 2. Recorte Prisma: dos escuadras gruesas entrelazadas sin caja
        g1 = QLinearGradient(QPointF(s * 0.15, s * 0.15), QPointF(s * 0.85, s * 0.85))
        g1.setColorAt(0.0, QColor("#6366F1"))
        g1.setColorAt(1.0, QColor("#0EA5E9"))
        p.setPen(QPen(g1, max(2.4, s * 0.125), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap, Qt.PenJoinStyle.RoundJoin))
        p.setBrush(Qt.BrushStyle.NoBrush)
        p.drawPolyline(QPolygonF([QPointF(s * 0.16, s * 0.64), QPointF(s * 0.16, s * 0.16), QPointF(s * 0.64, s * 0.16)]))

        g2 = QLinearGradient(QPointF(s * 0.25, s * 0.25), QPointF(s * 0.88, s * 0.88))
        g2.setColorAt(0.0, QColor("#06B6D4"))
        g2.setColorAt(1.0, QColor("#10B981"))
        p.setPen(QPen(g2, max(2.4, s * 0.125), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap, Qt.PenJoinStyle.RoundJoin))
        p.drawPolyline(QPolygonF([QPointF(s * 0.84, s * 0.36), QPointF(s * 0.84, s * 0.84), QPointF(s * 0.36, s * 0.84)]))

    elif index == 3:
        # 3. Pluma Fluida: silueta libre vibrante violeta -> fucsia -> cian
        g = QLinearGradient(QPointF(s * 0.15, s * 0.85), QPointF(s * 0.88, s * 0.12))
        g.setColorAt(0.0, QColor("#06B6D4"))
        g.setColorAt(0.5, QColor("#6366F1"))
        g.setColorAt(1.0, QColor("#EC4899"))
        feather = QPainterPath()
        feather.moveTo(s * 0.86, s * 0.14)
        feather.cubicTo(s * 0.44, s * 0.14, s * 0.20, s * 0.42, s * 0.24, s * 0.72)
        feather.cubicTo(s * 0.54, s * 0.76, s * 0.84, s * 0.52, s * 0.86, s * 0.14)
        p.setPen(Qt.PenStyle.NoPen)
        p.setBrush(g)
        p.drawPath(feather)
        p.setPen(QPen(QColor(255, 255, 255, 235), max(1.6, s * 0.065), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap))
        p.drawLine(QPointF(s * 0.14, s * 0.86), QPointF(s * 0.72, s * 0.28))

    elif index == 4:
        # 4. Lente Líquido: esfera de cristal 3D flotante sin marco exterior
        rg = QRadialGradient(QPointF(cx - s * 0.12, cy - s * 0.12), s * 0.48)
        rg.setColorAt(0.0, QColor("#7DD3FC"))
        rg.setColorAt(0.45, QColor("#0284C7"))
        rg.setColorAt(0.85, QColor("#1D4ED8"))
        rg.setColorAt(1.0, QColor("#1E3A8A"))
        p.setPen(QPen(QColor("#BAE6FD"), max(1.4, s * 0.045)))
        p.setBrush(rg)
        p.drawEllipse(QPointF(cx, cy), s * 0.40, s * 0.40)

        p.setPen(Qt.PenStyle.NoPen)
        p.setBrush(QColor(255, 255, 255, 195))
        p.drawEllipse(QPointF(cx - s * 0.13, cy - s * 0.15), s * 0.12, s * 0.075)
        p.setBrush(QColor(255, 255, 255, 230))
        p.drawEllipse(QPointF(cx, cy), s * 0.11, s * 0.11)

    elif index == 5:
        # 5. Cámara Minimal: cuerpo de cámara limpio azul-índigo sin cuadrado
        g = QLinearGradient(QPointF(s * 0.10, s * 0.20), QPointF(s * 0.90, s * 0.85))
        g.setColorAt(0.0, QColor("#3B82F6"))
        g.setColorAt(1.0, QColor("#4F46E5"))
        p.setPen(Qt.PenStyle.NoPen)
        p.setBrush(g)
        p.drawRoundedRect(QRectF(s * 0.10, s * 0.28, s * 0.80, s * 0.54), s * 0.14, s * 0.14)
        p.drawRoundedRect(QRectF(s * 0.30, s * 0.16, s * 0.40, s * 0.18), s * 0.08, s * 0.08)

        p.setBrush(QColor("#FFFFFF"))
        p.drawEllipse(QPointF(cx, s * 0.55), s * 0.165, s * 0.165)
        p.setBrush(QColor("#06B6D4"))
        p.drawEllipse(QPointF(cx, s * 0.55), s * 0.085, s * 0.085)

    elif index == 6:
        # 6. Encuadre Destello: 4 esquinas turquesa + estrella central azul-cian (captura + OCR)
        g = QLinearGradient(QPointF(s * 0.12, s * 0.12), QPointF(s * 0.88, s * 0.88))
        g.setColorAt(0.0, QColor("#14B8A6"))
        g.setColorAt(1.0, QColor("#2563EB"))
        _draw_corner_brackets(p, s, s * 0.14, s * 0.19, g, max(2.0, s * 0.10))

        spark = QPainterPath()
        r_out = s * 0.24
        r_in = s * 0.075
        for k in range(8):
            ang = k * math.pi / 4.0
            rad = r_out if k % 2 == 0 else r_in
            px = cx + math.cos(ang) * rad
            py = cy + math.sin(ang) * rad
            if k == 0:
                spark.moveTo(px, py)
            else:
                spark.lineTo(px, py)
        spark.closeSubpath()
        p.setPen(Qt.PenStyle.NoPen)
        p.setBrush(g)
        p.drawPath(spark)

    elif index == 7:
        # 7. Arcos de Enfoque: dos arcos abiertos coral -> violeta + punto central
        g = QLinearGradient(QPointF(s * 0.12, s * 0.12), QPointF(s * 0.88, s * 0.88))
        g.setColorAt(0.0, QColor("#F43F5E"))
        g.setColorAt(0.55, QColor("#EC4899"))
        g.setColorAt(1.0, QColor("#8B5CF6"))
        p.setPen(QPen(g, max(2.4, s * 0.125), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap))
        p.setBrush(Qt.BrushStyle.NoBrush)
        arc_rect = QRectF(s * 0.15, s * 0.15, s * 0.70, s * 0.70)
        p.drawArc(arc_rect, 25 * 16, 130 * 16)
        p.drawArc(arc_rect, 205 * 16, 130 * 16)

        p.setPen(Qt.PenStyle.NoPen)
        p.setBrush(g)
        p.drawEllipse(QPointF(cx, cy), s * 0.135, s * 0.135)

    elif index == 8:
        # 8. Mira Zafiro: círculo abierto con 4 marcas cardinales azul eléctrico + núcleo turquesa
        g = QLinearGradient(QPointF(s * 0.15, s * 0.15), QPointF(s * 0.85, s * 0.85))
        g.setColorAt(0.0, QColor("#0284C7"))
        g.setColorAt(1.0, QColor("#1D4ED8"))
        p.setPen(QPen(g, max(2.2, s * 0.105), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap))
        p.setBrush(Qt.BrushStyle.NoBrush)
        p.drawEllipse(QPointF(cx, cy), s * 0.30, s * 0.30)
        p.drawLine(QPointF(cx, s * 0.09), QPointF(cx, s * 0.24))
        p.drawLine(QPointF(cx, s * 0.76), QPointF(cx, s * 0.91))
        p.drawLine(QPointF(s * 0.09, cy), QPointF(s * 0.24, cy))
        p.drawLine(QPointF(s * 0.76, cy), QPointF(s * 0.91, cy))

        p.setPen(Qt.PenStyle.NoPen)
        p.setBrush(QColor("#06B6D4"))
        p.drawEllipse(QPointF(cx, cy), s * 0.115, s * 0.115)

    elif index == 9:
        # 9. Monograma C: "C" gruesa limpia azul -> cian + punto enfoque turquesa
        g = QLinearGradient(QPointF(s * 0.16, s * 0.16), QPointF(s * 0.84, s * 0.84))
        g.setColorAt(0.0, QColor("#2563EB"))
        g.setColorAt(1.0, QColor("#06B6D4"))
        p.setPen(QPen(g, max(2.6, s * 0.155), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap))
        p.setBrush(Qt.BrushStyle.NoBrush)
        p.drawArc(QRectF(s * 0.18, s * 0.18, s * 0.64, s * 0.64), 42 * 16, 276 * 16)

        p.setPen(Qt.PenStyle.NoPen)
        p.setBrush(QColor("#10B981"))
        p.drawEllipse(QPointF(s * 0.76, cy), s * 0.115, s * 0.115)

    elif index == 10:
        # 10. Obturador Pétalos: 6 pétalos abiertos de colores frescos estilo Apple Photos/Capture
        palette = [
            QColor("#0EA5E9"),
            QColor("#06B6D4"),
            QColor("#10B981"),
            QColor("#6366F1"),
            QColor("#8B5CF6"),
            QColor("#3B82F6"),
        ]
        p.setPen(Qt.PenStyle.NoPen)
        for k in range(6):
            p.save()
            p.translate(cx, cy)
            p.rotate(k * 60.0)
            p.setBrush(palette[k])
            p.drawRoundedRect(QRectF(-s * 0.085, -s * 0.42, s * 0.17, s * 0.28), s * 0.085, s * 0.085)
            p.restore()
        p.setBrush(QColor("#0284C7"))
        p.drawEllipse(QPointF(cx, cy), s * 0.09, s * 0.09)

    elif index == 11:
        # 11. Tijera Cristal: hojas minimalistas superpuestas + pivote luminoso
        g1 = QLinearGradient(QPointF(s * 0.16, s * 0.72), QPointF(s * 0.84, s * 0.22))
        g1.setColorAt(0.0, QColor("#0284C7"))
        g1.setColorAt(1.0, QColor("#22D3EE"))
        g2 = QLinearGradient(QPointF(s * 0.16, s * 0.28), QPointF(s * 0.84, s * 0.78))
        g2.setColorAt(0.0, QColor(139, 92, 246, 225))
        g2.setColorAt(1.0, QColor(59, 130, 246, 225))

        p.setPen(QPen(g1, max(2.2, s * 0.105), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap))
        p.setBrush(Qt.BrushStyle.NoBrush)
        p.drawLine(QPointF(s * 0.34, s * 0.68), QPointF(s * 0.84, s * 0.22))
        p.drawEllipse(QPointF(s * 0.25, s * 0.72), s * 0.115, s * 0.115)

        p.setPen(QPen(g2, max(2.2, s * 0.105), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap))
        p.drawLine(QPointF(s * 0.34, s * 0.32), QPointF(s * 0.84, s * 0.78))
        p.drawEllipse(QPointF(s * 0.25, s * 0.28), s * 0.115, s * 0.115)

        p.setPen(Qt.PenStyle.NoPen)
        p.setBrush(QColor("#FFFFFF"))
        p.drawEllipse(QPointF(s * 0.56, cy), s * 0.05, s * 0.05)

    elif index == 12:
        # 12. Capas de Vidrio: dos láminas Fluent redondeadas superpuestas en ángulo
        p.setPen(Qt.PenStyle.NoPen)
        p.save()
        p.translate(cx, cy)
        p.rotate(-10.0)
        g_back = QLinearGradient(QPointF(-s * 0.3, -s * 0.3), QPointF(s * 0.3, s * 0.3))
        g_back.setColorAt(0.0, QColor("#0284C7"))
        g_back.setColorAt(1.0, QColor("#6366F1"))
        p.setBrush(g_back)
        p.drawRoundedRect(QRectF(-s * 0.34, -s * 0.28, s * 0.56, s * 0.56), s * 0.12, s * 0.12)
        p.restore()

        p.save()
        p.translate(cx + s * 0.08, cy + s * 0.06)
        p.rotate(6.0)
        g_front = QLinearGradient(QPointF(-s * 0.25, -s * 0.25), QPointF(s * 0.3, s * 0.3))
        g_front.setColorAt(0.0, QColor(103, 232, 249, 215))
        g_front.setColorAt(1.0, QColor(14, 165, 233, 215))
        p.setPen(QPen(QColor(255, 255, 255, 210), max(1.2, s * 0.035)))
        p.setBrush(g_front)
        p.drawRoundedRect(QRectF(-s * 0.28, -s * 0.26, s * 0.56, s * 0.52), s * 0.12, s * 0.12)
        p.restore()

    elif index == 13:
        # 13. Iris Prisma: silueta ojo geométrico + pupila luminosa
        g = QLinearGradient(QPointF(s * 0.08, cy), QPointF(s * 0.92, cy))
        g.setColorAt(0.0, QColor("#06B6D4"))
        g.setColorAt(0.5, QColor("#3B82F6"))
        g.setColorAt(1.0, QColor("#8B5CF6"))
        eye = QPainterPath()
        eye.moveTo(s * 0.08, cy)
        eye.quadTo(cx, s * 0.12, s * 0.92, cy)
        eye.quadTo(cx, s * 0.88, s * 0.08, cy)
        eye.closeSubpath()
        p.setPen(Qt.PenStyle.NoPen)
        p.setBrush(g)
        p.drawPath(eye)

        p.setBrush(QColor("#FFFFFF"))
        p.drawEllipse(QPointF(cx, cy), s * 0.18, s * 0.18)
        p.setBrush(QColor("#1E3A8A"))
        p.drawEllipse(QPointF(cx, cy), s * 0.10, s * 0.10)
        p.setBrush(QColor(255, 255, 255, 220))
        p.drawEllipse(QPointF(cx - s * 0.04, cy - s * 0.045), s * 0.038, s * 0.038)

    elif index == 14:
        # 14. Rayo Snap: rayo pulido ámbar -> coral -> magenta
        g = QLinearGradient(QPointF(s * 0.30, s * 0.10), QPointF(s * 0.70, s * 0.90))
        g.setColorAt(0.0, QColor("#FBBF24"))
        g.setColorAt(0.5, QColor("#F97316"))
        g.setColorAt(1.0, QColor("#EC4899"))
        bolt = QPolygonF([
            QPointF(s * 0.56, s * 0.10),
            QPointF(s * 0.22, s * 0.54),
            QPointF(s * 0.48, s * 0.54),
            QPointF(s * 0.42, s * 0.90),
            QPointF(s * 0.78, s * 0.44),
            QPointF(s * 0.52, s * 0.44),
        ])
        p.setPen(QPen(QColor(255, 255, 255, 140), max(1.0, s * 0.025), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap, Qt.PenJoinStyle.RoundJoin))
        p.setBrush(g)
        p.drawPolygon(bolt)

    elif index == 15:
        # 15. Ala Origami: dos planos translúcidos turquesa y azul real
        p.setPen(Qt.PenStyle.NoPen)
        g1 = QLinearGradient(QPointF(s * 0.12, s * 0.78), QPointF(s * 0.88, s * 0.14))
        g1.setColorAt(0.0, QColor("#0EA5E9"))
        g1.setColorAt(1.0, QColor("#22D3EE"))
        wing1 = QPolygonF([
            QPointF(s * 0.12, s * 0.72),
            QPointF(s * 0.88, s * 0.14),
            QPointF(s * 0.62, s * 0.66),
        ])
        p.setBrush(g1)
        p.drawPolygon(wing1)

        g2 = QLinearGradient(QPointF(s * 0.24, s * 0.86), QPointF(s * 0.88, s * 0.34))
        g2.setColorAt(0.0, QColor(79, 70, 229, 220))
        g2.setColorAt(1.0, QColor(16, 185, 129, 220))
        wing2 = QPolygonF([
            QPointF(s * 0.24, s * 0.82),
            QPointF(s * 0.86, s * 0.44),
            QPointF(s * 0.56, s * 0.86),
        ])
        p.setBrush(g2)
        p.drawPolygon(wing2)

    elif index == 16:
        # 16. Doble Ventana Glass: dos marcos superpuestos violeta + cian
        p.setPen(QPen(QColor("#8B5CF6"), max(2.2, s * 0.095)))
        p.setBrush(QColor(139, 92, 246, 55))
        p.drawRoundedRect(QRectF(s * 0.12, s * 0.14, s * 0.52, s * 0.46), s * 0.10, s * 0.10)

        p.setPen(QPen(QColor("#06B6D4"), max(2.2, s * 0.095)))
        p.setBrush(QColor(14, 165, 233, 165))
        p.drawRoundedRect(QRectF(s * 0.34, s * 0.38, s * 0.54, s * 0.48), s * 0.10, s * 0.10)

        p.setPen(Qt.PenStyle.NoPen)
        p.setBrush(QColor("#FFFFFF"))
        p.drawEllipse(QPointF(s * 0.61, s * 0.62), s * 0.075, s * 0.075)

    elif index == 17:
        # 17. Gota Líquida: gota Apple Liquid Glass azul cian -> azul profundo
        g = QLinearGradient(QPointF(cx, s * 0.10), QPointF(cx, s * 0.90))
        g.setColorAt(0.0, QColor("#67E8F9"))
        g.setColorAt(0.45, QColor("#0EA5E9"))
        g.setColorAt(1.0, QColor("#1D4ED8"))
        drop = QPainterPath()
        drop.moveTo(cx, s * 0.10)
        drop.cubicTo(cx, s * 0.10, s * 0.84, s * 0.44, s * 0.84, s * 0.62)
        drop.arcTo(QRectF(s * 0.16, s * 0.28, s * 0.68, s * 0.62), 0.0, -180.0)
        drop.cubicTo(s * 0.16, s * 0.44, cx, s * 0.10, cx, s * 0.10)
        drop.closeSubpath()
        p.setPen(QPen(QColor(255, 255, 255, 175), max(1.2, s * 0.035)))
        p.setBrush(g)
        p.drawPath(drop)

        p.setPen(QPen(QColor(255, 255, 255, 210), max(1.6, s * 0.06), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap))
        p.setBrush(Qt.BrushStyle.NoBrush)
        p.drawArc(QRectF(s * 0.28, s * 0.44, s * 0.44, s * 0.36), 195 * 16, 75 * 16)

    elif index == 18:
        # 18. Anillo Enfoque 3D: dos cintas curvas desplazadas esmeralda-cian e índigo
        g1 = QLinearGradient(QPointF(s * 0.12, s * 0.12), QPointF(s * 0.84, s * 0.84))
        g1.setColorAt(0.0, QColor("#10B981"))
        g1.setColorAt(1.0, QColor("#06B6D4"))
        p.setPen(QPen(g1, max(2.4, s * 0.13), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap))
        p.setBrush(Qt.BrushStyle.NoBrush)
        p.drawArc(QRectF(s * 0.14, s * 0.14, s * 0.64, s * 0.64), 35 * 16, 165 * 16)

        g2 = QLinearGradient(QPointF(s * 0.22, s * 0.22), QPointF(s * 0.88, s * 0.88))
        g2.setColorAt(0.0, QColor("#3B82F6"))
        g2.setColorAt(1.0, QColor("#6366F1"))
        p.setPen(QPen(g2, max(2.4, s * 0.13), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap))
        p.drawArc(QRectF(s * 0.22, s * 0.22, s * 0.64, s * 0.64), 215 * 16, 165 * 16)

    elif index == 19:
        # 19. Diamante Facetas: rombo limpio en 4 facetas estilo Windows Security
        p.setPen(Qt.PenStyle.NoPen)
        top_pt = QPointF(cx, s * 0.10)
        right_pt = QPointF(s * 0.90, cy)
        bot_pt = QPointF(cx, s * 0.90)
        left_pt = QPointF(s * 0.10, cy)
        center_pt = QPointF(cx, cy)

        facets = [
            (QPolygonF([top_pt, center_pt, left_pt]), QColor("#38BDF8")),
            (QPolygonF([top_pt, right_pt, center_pt]), QColor("#0284C7")),
            (QPolygonF([left_pt, center_pt, bot_pt]), QColor("#10B981")),
            (QPolygonF([center_pt, right_pt, bot_pt]), QColor("#4F46E5")),
        ]
        for poly, col in facets:
            p.setBrush(col)
            p.drawPolygon(poly)
        p.setBrush(QColor("#FFFFFF"))
        p.drawEllipse(center_pt, s * 0.10, s * 0.10)

    elif index == 20:
        # 20. Lupa Cristal: aro azul-violeta + lente celeste translúcido + mango limpio
        p.setPen(QPen(QColor("#4F46E5"), max(2.6, s * 0.12), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap))
        p.drawLine(QPointF(s * 0.61, s * 0.61), QPointF(s * 0.85, s * 0.85))

        g_lens = QLinearGradient(QPointF(s * 0.14, s * 0.14), QPointF(s * 0.68, s * 0.68))
        g_lens.setColorAt(0.0, QColor(125, 211, 252, 165))
        g_lens.setColorAt(1.0, QColor(14, 165, 233, 215))
        g_ring = QLinearGradient(QPointF(s * 0.12, s * 0.12), QPointF(s * 0.70, s * 0.70))
        g_ring.setColorAt(0.0, QColor("#06B6D4"))
        g_ring.setColorAt(1.0, QColor("#4F46E5"))
        p.setPen(QPen(g_ring, max(2.2, s * 0.105)))
        p.setBrush(g_lens)
        p.drawEllipse(QPointF(s * 0.42, s * 0.42), s * 0.27, s * 0.27)

        p.setPen(QPen(QColor(255, 255, 255, 220), max(1.6, s * 0.055), Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap))
        p.setBrush(Qt.BrushStyle.NoBrush)
        p.drawArc(QRectF(s * 0.24, s * 0.24, s * 0.36, s * 0.36), 110 * 16, 70 * 16)

    p.restore()


def export_ico(index: int, out_path: Path) -> None:
    sizes = [16, 24, 32, 48, 64, 128, 256]
    imgs: list[Image.Image] = []
    for s in sizes:
        pm = QPixmap(s, s)
        pm.fill(Qt.GlobalColor.transparent)
        p = QPainter(pm)
        draw_logo(p, index, s)
        p.end()
        qimg = pm.toImage().convertToFormat(QImage.Format.Format_RGBA8888)
        raw = bytes(qimg.constBits())
        imgs.append(Image.frombytes("RGBA", (qimg.width(), qimg.height()), raw, "raw", "RGBA"))

    out_path.parent.mkdir(parents=True, exist_ok=True)
    imgs[-1].save(out_path, format="ICO", sizes=[(s, s) for s in sizes], append_images=imgs[:-1])
    print(f"Exportado icono #{index} en {out_path}")


def generate_sheet(out_path: Path, infos: list[tuple[int, str, str]], title_text: str) -> None:
    w, h = 1440, 690
    pm = QPixmap(w, h)
    pm.fill(QColor("#0B1120"))
    p = QPainter(pm)
    p.setRenderHints(QPainter.RenderHint.Antialiasing | QPainter.RenderHint.TextAntialiasing)

    p.setFont(QFont("Segoe UI", 20, QFont.Weight.Bold))
    p.setPen(QColor("#F8FAFC"))
    p.drawText(QRectF(0, 18, w, 36), Qt.AlignmentFlag.AlignCenter, title_text)

    p.setFont(QFont("Segoe UI", 11))
    p.setPen(QColor("#94A3B8"))
    p.drawText(
        QRectF(0, 52, w, 24),
        Qt.AlignmentFlag.AlignCenter,
        "Fondo 100% transparente para integrarse como WhatsApp, Drive o Security en la bandeja de Windows 11",
    )

    cols = 5
    margin_x = 34
    top_y = 92
    gap_x = 20
    gap_y = 20
    card_w = (w - 2 * margin_x - (cols - 1) * gap_x) / cols
    card_h = 276

    for pos, (idx, title, desc) in enumerate(infos):
        row = pos // cols
        col = pos % cols
        cx = margin_x + col * (card_w + gap_x)
        cy = top_y + row * (card_h + gap_y)
        card = QRectF(cx, cy, card_w, card_h)

        p.setPen(QPen(QColor("#334155"), 1.2))
        p.setBrush(QColor("#111A2E"))
        p.drawRoundedRect(card, 14, 14)

        p.setPen(Qt.PenStyle.NoPen)
        p.setBrush(QColor("#0284C7"))
        p.drawRoundedRect(QRectF(cx + 12, cy + 12, 36, 24), 7, 7)
        p.setPen(QColor("#FFFFFF"))
        p.setFont(QFont("Segoe UI", 10, QFont.Weight.Bold))
        p.drawText(QRectF(cx + 12, cy + 12, 36, 24), Qt.AlignmentFlag.AlignCenter, f"#{idx}")

        # Previsualización grande sobre suave halo neutro
        big_size = 104
        big_x = cx + (card_w - big_size) / 2.0
        big_y = cy + 24
        p.save()
        p.translate(big_x, big_y)
        draw_logo(p, idx, big_size)
        p.restore()

        p.setPen(QColor("#F8FAFC"))
        p.setFont(QFont("Segoe UI", 11, QFont.Weight.Bold))
        p.drawText(QRectF(cx + 8, cy + 138, card_w - 16, 22), Qt.AlignmentFlag.AlignCenter, title)

        p.setPen(QColor("#94A3B8"))
        p.setFont(QFont("Segoe UI", 9))
        p.drawText(QRectF(cx + 10, cy + 160, card_w - 20, 34), Qt.AlignmentFlag.AlignHCenter | Qt.TextFlag.TextWordWrap, desc)

        # Miniaturas reales en bandeja clara Windows 11 (#EFEFEF) y bandeja oscura (#1E293B)
        tray_y = cy + 208
        tray_w = (card_w - 32) / 2.0
        for t_idx, (bg_col, txt_col, lbl) in enumerate([
            (QColor("#EFEFEF"), QColor("#1E293B"), "Win 11"),
            (QColor("#1E293B"), QColor("#CBD5E1"), "Oscura"),
        ]):
            tx = cx + 12 + t_idx * (tray_w + 8)
            p.setPen(QPen(QColor("#475569"), 1.0))
            p.setBrush(bg_col)
            p.drawRoundedRect(QRectF(tx, tray_y, tray_w, 46), 8, 8)
            p.save()
            p.translate(tx + 10, tray_y + 11)
            draw_logo(p, idx, 24)
            p.restore()
            p.setPen(txt_col)
            p.setFont(QFont("Segoe UI", 8.5, QFont.Weight.Bold))
            p.drawText(QRectF(tx + 38, tray_y, tray_w - 42, 46), Qt.AlignmentFlag.AlignVCenter | Qt.AlignmentFlag.AlignLeft, lbl)

    p.end()
    out_path.parent.mkdir(parents=True, exist_ok=True)
    pm.save(str(out_path), "PNG")
    print(f"Lámina de 10 logos libres generada en {out_path}")


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--export-ico", type=int, default=0, help="Exporta el logo elegido (1..20) a assets/capturultra.ico")
    parser.add_argument("--batch", type=int, default=1, help="Lote de logos a renderizar: 1 (#1-#10) o 2 (#11-#20)")
    args = parser.parse_args()

    app = QGuiApplication(sys.argv)
    fonts_dir = Path(r"C:\Windows\Fonts")
    for fname in ("segoeui.ttf", "segoeuib.ttf"):
        fpath = fonts_dir / fname
        if fpath.exists():
            QFontDatabase.addApplicationFont(str(fpath))

    if args.export_ico > 0:
        if args.export_ico < 1 or args.export_ico > 20:
            raise SystemExit("El número de logo debe estar entre 1 y 20.")
        export_ico(args.export_ico, ROOT / "assets" / "capturultra.ico")
    elif args.batch == 2:
        generate_sheet(
            ROOT / "samples" / "propuesta_10_logos_v3.png",
            LOGO_INFOS_V3,
            "CapturUltra — 10 nuevos logos estilo Fluent / Liquid Glass (#11 al #20)",
        )
    else:
        generate_sheet(
            ROOT / "samples" / "propuesta_10_logos.png",
            LOGO_INFOS,
            "CapturUltra — 10 logos de silueta libre (sin cuadrado de fondo)",
        )

    _ = app
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
