"""Motor unificado de renderizado (difuminado + anotaciones vectoriales + exportación PNG)."""

from __future__ import annotations

import math
from pathlib import Path
from typing import Iterable

from PIL import Image, ImageFilter
from PySide6.QtCore import QPointF, QRectF, Qt
from PySide6.QtGui import QColor, QFont, QImage, QPainter, QPainterPath, QPen, QPolygonF

from capturultra.models import (
    Annotation,
    ArrowAnnotation,
    BlurAnnotation,
    FreehandAnnotation,
    Rect,
    RectAnnotation,
    TextAnnotation,
)

# Parámetros de intensidad S (1), M (2), L (3)
GAUSSIAN_RADII = {1: 12, 2: 20, 3: 30}
PIXELATE_BLOCKS = {1: 10, 2: 16, 3: 24}
STROKE_WIDTHS = {1: 3, 2: 5, 3: 8}
FONT_SIZES = {1: 16, 2: 22, 3: 30}


def strength_to_stroke(strength: int) -> int:
    return STROKE_WIDTHS.get(max(1, min(3, int(strength))), 5)


def strength_to_font_size(strength: int) -> int:
    return FONT_SIZES.get(max(1, min(3, int(strength))), 22)


def pil_to_qimage(pil_img: Image.Image) -> QImage:
    """Convierte una imagen PIL a QImage RGBA8888 copiando el buffer en memoria."""
    rgba = pil_img.convert("RGBA")
    data = rgba.tobytes("raw", "RGBA")
    qimg = QImage(data, rgba.width, rgba.height, rgba.width * 4, QImage.Format.Format_RGBA8888)
    return qimg.copy()


def apply_blur_region(
    pil_img: Image.Image,
    rect: Rect,
    mode: str = "gaussian",
    strength: int = 2,
) -> Image.Image:
    """Aplica difuminado gaussiano o pixelado sobre un rectángulo dentro de pil_img (in-place sobre copia)."""
    clamped = rect.clamped(pil_img.width, pil_img.height)
    left, top, right, bottom = clamped.to_int_tuple()
    w = right - left
    h = bottom - top
    if w < 2 or h < 2:
        return pil_img

    s = max(1, min(3, int(strength)))
    if mode == "pixelate":
        patch = pil_img.crop((left, top, right, bottom))
        block = PIXELATE_BLOCKS.get(s, 16)
        small_w = max(1, round(w / block))
        small_h = max(1, round(h / block))
        down = patch.resize((small_w, small_h), resample=Image.Resampling.BILINEAR)
        pixelated = down.resize((w, h), resample=Image.Resampling.NEAREST)
        pil_img.paste(pixelated, (left, top))
    else:
        radius = GAUSSIAN_RADII.get(s, 20)
        # Incluir margen para evitar artefactos en los bordes del recorte
        margin = radius * 2
        ext_left = max(0, left - margin)
        ext_top = max(0, top - margin)
        ext_right = min(pil_img.width, right + margin)
        ext_bottom = min(pil_img.height, bottom + margin)
        ext_patch = pil_img.crop((ext_left, ext_top, ext_right, ext_bottom))
        blurred_ext = ext_patch.filter(ImageFilter.GaussianBlur(radius=radius))
        inner_box = (
            left - ext_left,
            top - ext_top,
            right - ext_left,
            bottom - ext_top,
        )
        blurred = blurred_ext.crop(inner_box)
        pil_img.paste(blurred, (left, top))

    return pil_img


def apply_blurs_to_crop(
    base_image: Image.Image,
    crop_rect: Rect,
    annotations: Iterable[Annotation],
) -> Image.Image:
    """Recorta crop_rect de base_image y aplica secuencialmente todos los BlurAnnotation."""
    clamped_crop = crop_rect.clamped(base_image.width, base_image.height)
    c_left, c_top, c_right, c_bottom = clamped_crop.to_int_tuple()
    if c_right <= c_left or c_bottom <= c_top:
        raise ValueError("El área de recorte debe tener tamaño positivo.")

    cropped = base_image.crop((c_left, c_top, c_right, c_bottom)).copy()
    for ann in annotations:
        if isinstance(ann, BlurAnnotation):
            local_rect = Rect(
                ann.rect.x - c_left,
                ann.rect.y - c_top,
                ann.rect.w,
                ann.rect.h,
            )
            apply_blur_region(cropped, local_rect, mode=ann.mode, strength=ann.strength)
    return cropped


def draw_vector_annotation(
    painter: QPainter,
    ann: Annotation,
    offset_x: float = 0.0,
    offset_y: float = 0.0,
    scale_x: float = 1.0,
    scale_y: float = 1.0,
) -> None:
    """Dibuja una anotación vectorial usando QPainter con transformaciones uniformes."""
    if isinstance(ann, BlurAnnotation):
        return

    avg_scale = (scale_x + scale_y) * 0.5
    painter.save()
    painter.setRenderHints(
        QPainter.RenderHint.Antialiasing
        | QPainter.RenderHint.TextAntialiasing
        | QPainter.RenderHint.SmoothPixmapTransform
    )

    if isinstance(ann, ArrowAnnotation):
        x1 = (ann.x1 - offset_x) * scale_x
        y1 = (ann.y1 - offset_y) * scale_y
        x2 = (ann.x2 - offset_x) * scale_x
        y2 = (ann.y2 - offset_y) * scale_y
        dx = x2 - x1
        dy = y2 - y1
        length = math.hypot(dx, dy)
        if length < 1.5:
            painter.restore()
            return

        color = QColor(ann.color)
        width = max(2.0, ann.stroke_width * avg_scale)
        head_len = min(max(14.0 * avg_scale, width * 3.6), length * 0.55)
        head_half_w = head_len * 0.48

        ux = dx / length
        uy = dy / length
        px = -uy
        py = ux

        # El cuerpo de la flecha termina ligeramente dentro de la punta para unión limpia
        shaft_end_x = x2 - ux * (head_len * 0.72)
        shaft_end_y = y2 - uy * (head_len * 0.72)

        pen = QPen(color, width, Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap, Qt.PenJoinStyle.RoundJoin)
        painter.setPen(pen)
        painter.drawLine(QPointF(x1, y1), QPointF(shaft_end_x, shaft_end_y))

        base_cx = x2 - ux * head_len
        base_cy = y2 - uy * head_len
        p_tip = QPointF(x2, y2)
        p_left = QPointF(base_cx + px * head_half_w, base_cy + py * head_half_w)
        p_notch = QPointF(x2 - ux * (head_len * 0.78), y2 - uy * (head_len * 0.78))
        p_right = QPointF(base_cx - px * head_half_w, base_cy - py * head_half_w)

        painter.setPen(Qt.PenStyle.NoPen)
        painter.setBrush(color)
        painter.drawPolygon(QPolygonF([p_tip, p_left, p_notch, p_right]))

    elif isinstance(ann, RectAnnotation):
        r = ann.rect.normalized()
        rx = (r.x - offset_x) * scale_x
        ry = (r.y - offset_y) * scale_y
        rw = r.w * scale_x
        rh = r.h * scale_y
        color = QColor(ann.color)
        width = max(2.0, ann.stroke_width * avg_scale)
        pen = QPen(color, width, Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap, Qt.PenJoinStyle.RoundJoin)
        painter.setPen(pen)
        painter.setBrush(Qt.BrushStyle.NoBrush)
        radius = min(6.0 * avg_scale, rw * 0.25, rh * 0.25)
        painter.drawRoundedRect(QRectF(rx, ry, rw, rh), radius, radius)

    elif isinstance(ann, FreehandAnnotation):
        if len(ann.points) < 2:
            painter.restore()
            return
        color = QColor(ann.color)
        width = max(2.0, ann.stroke_width * avg_scale)
        pen = QPen(color, width, Qt.PenStyle.SolidLine, Qt.PenCapStyle.RoundCap, Qt.PenJoinStyle.RoundJoin)
        painter.setPen(pen)
        painter.setBrush(Qt.BrushStyle.NoBrush)

        path = QPainterPath()
        p0x = (ann.points[0][0] - offset_x) * scale_x
        p0y = (ann.points[0][1] - offset_y) * scale_y
        path.moveTo(QPointF(p0x, p0y))
        for pt in ann.points[1:]:
            path.lineTo(QPointF((pt[0] - offset_x) * scale_x, (pt[1] - offset_y) * scale_y))
        painter.drawPath(path)

    elif isinstance(ann, TextAnnotation):
        if not ann.text.strip():
            painter.restore()
            return
        tx = (ann.x - offset_x) * scale_x
        ty = (ann.y - offset_y) * scale_y
        color = QColor(ann.color)
        font = QFont("Segoe UI", max(8, int(round(ann.font_size * avg_scale))))
        font.setBold(True)
        painter.setFont(font)

        # Sombra sutil oscura para garantizar contraste sobre fondos claros
        shadow_color = QColor(0, 0, 0, 150) if color.lightness() > 90 else QColor(255, 255, 255, 160)
        painter.setPen(shadow_color)
        painter.drawText(QPointF(tx + 1.5, ty + 1.5), ann.text)
        painter.setPen(color)
        painter.drawText(QPointF(tx, ty), ann.text)

    painter.restore()


def render_annotated_image(
    base_image: Image.Image,
    crop_rect: Rect,
    annotations: Iterable[Annotation],
) -> QImage:
    """Renderiza el recorte con difuminados aplicados y anotaciones vectoriales encima."""
    ann_list = list(annotations)
    clamped_crop = crop_rect.clamped(base_image.width, base_image.height)
    c_left, c_top, _, _ = clamped_crop.to_int_tuple()

    blurred_pil = apply_blurs_to_crop(base_image, clamped_crop, ann_list)
    qimg = pil_to_qimage(blurred_pil)

    painter = QPainter(qimg)
    try:
        for ann in ann_list:
            draw_vector_annotation(painter, ann, offset_x=float(c_left), offset_y=float(c_top))
    finally:
        painter.end()

    return qimg


def export_annotated_png(
    base_image: Image.Image,
    crop_rect: Rect,
    annotations: Iterable[Annotation],
    output_path: Path | str,
) -> Path:
    """Exporta la captura recortada y anotada a un archivo PNG en disco."""
    target = Path(output_path)
    target.parent.mkdir(parents=True, exist_ok=True)
    qimg = render_annotated_image(base_image, crop_rect, annotations)
    if not qimg.save(str(target), "PNG"):
        raise OSError(f"No se pudo guardar el archivo PNG en {target}")
    return target
