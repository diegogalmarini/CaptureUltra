"""Tests del motor de renderizado, difuminado de privacidad y exportación PNG."""

from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageStat

from capturultra.models import ArrowAnnotation, BlurAnnotation, Rect, RectAnnotation, TextAnnotation
from capturultra.renderer import export_annotated_png


def _mean_edge_energy(img: Image.Image) -> float:
    """Calcula la energía media de gradiente horizontal+vertical (indicador de nitidez)."""
    gray = img.convert("L")
    w, h = gray.size
    dx = ImageChops.difference(gray.crop((1, 0, w, h)), gray.crop((0, 0, w - 1, h)))
    dy = ImageChops.difference(gray.crop((0, 1, w, h)), gray.crop((0, 0, w, h - 1)))
    return ImageStat.Stat(dx).mean[0] + ImageStat.Stat(dy).mean[0]


def _make_high_contrast_source(width: int = 800, height: int = 500) -> Image.Image:
    """Crea una imagen nítida con texto secreto simulado de alto contraste."""
    img = Image.new("RGB", (width, height), (245, 247, 250))
    draw = ImageDraw.Draw(img)
    # Cabecera destacada
    draw.rectangle((40, 40, 320, 120), fill=(15, 23, 42))
    draw.rectangle((60, 60, 140, 100), fill=(56, 189, 248))

    # Zona privada: barras y líneas finas de muy alto contraste (simulando texto)
    for y in range(210, 310, 6):
        for x in range(120, 560, 10):
            draw.rectangle((x, y, x + 5, y + 3), fill=(12, 12, 16))
    draw.text((130, 230), "CLAVE SECRETA 123456 - PRIVADO", fill=(0, 0, 0))
    return img


def test_export_png_preserves_gaussian_blur_and_arrow(tmp_path: Path) -> None:
    src = _make_high_contrast_source()
    crop = Rect(20, 20, 660, 400)
    blur_abs = Rect(110, 195, 470, 130)
    arrow = ArrowAnnotation(x1=420, y1=150, x2=150, y2=85, color="#FF3B30", stroke_width=6)
    blur = BlurAnnotation(rect=blur_abs, mode="gaussian", strength=2)

    out_png = tmp_path / "exportada.png"
    export_annotated_png(src, crop, [blur, arrow], out_png)

    assert out_png.exists()
    loaded = Image.open(out_png).convert("RGB")
    assert loaded.size == (660, 400)

    # Coordenadas relativas dentro del recorte
    rel_blur = (
        int(blur_abs.x - crop.x),
        int(blur_abs.y - crop.y),
        int(blur_abs.right - crop.x),
        int(blur_abs.bottom - crop.y),
    )
    orig_cropped = src.crop((int(crop.x), int(crop.y), int(crop.right), int(crop.bottom)))

    orig_blur_patch = orig_cropped.crop(rel_blur)
    out_blur_patch = loaded.crop(rel_blur)

    orig_energy = _mean_edge_energy(orig_blur_patch)
    out_energy = _mean_edge_energy(out_blur_patch)
    assert orig_energy > 15.0
    assert out_energy < orig_energy * 0.25, (
        f"El difuminado gaussiano debe reducir >75% la energía de bordes (antes={orig_energy:.2f}, después={out_energy:.2f})"
    )

    diff = ImageChops.difference(orig_blur_patch, out_blur_patch)
    assert sum(ImageStat.Stat(diff).mean) / 3.0 > 8.0

    # Cero fuga fuera de la zona difuminada y fuera de la flecha (esquina inferior izquierda intacta)
    untouched_box = (0, 340, 120, 400)
    assert ImageChops.difference(orig_cropped.crop(untouched_box), loaded.crop(untouched_box)).getbbox() is None

    # Comprobar píxeles de la flecha roja (#FF3B30 = 255, 59, 48) en el PNG exportado
    red_pixels = [
        px
        for px in loaded.getdata()
        if px[0] > 215 and px[1] < 95 and px[2] < 85
    ]
    assert len(red_pixels) > 80


def test_export_png_pixelate_blur_reduces_sharpness(tmp_path: Path) -> None:
    src = _make_high_contrast_source()
    crop = Rect(0, 0, 700, 450)
    blur_rect = Rect(110, 195, 470, 130)
    blur = BlurAnnotation(rect=blur_rect, mode="pixelate", strength=2)
    rect_ann = RectAnnotation(rect=Rect(35, 35, 290, 90), color="#0A84FF", stroke_width=4)
    txt_ann = TextAnnotation(x=360, y=90, text="Detalle", color="#FF3B30", font_size=22)

    out_png = tmp_path / "pixelado.png"
    export_annotated_png(src, crop, [blur, rect_ann, txt_ann], out_png)

    loaded = Image.open(out_png).convert("RGB")
    box = blur_rect.to_int_tuple()
    orig_energy = _mean_edge_energy(src.crop(box))
    out_energy = _mean_edge_energy(loaded.crop(box))
    assert out_energy < orig_energy * 0.35
