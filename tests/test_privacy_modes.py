"""Tests de los modos de privacidad: tapado sólido (Redact), pixelado por media real,
salidas aplanadas y PNG sin metadatos (1.3.0)."""

from __future__ import annotations

import json
import math
import struct
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

from capturultra.config import AppConfig
from capturultra.models import BlurAnnotation, Rect
from capturultra.renderer import (
    PIXELATE_BLOCKS,
    REDACT_BLACK,
    REDACT_DARK_GRAY,
    apply_blurs_to_crop,
    effective_pixel_block,
    export_annotated_png,
    parse_redact_color,
    render_annotated_image,
)

SECRET = "API_KEY sk-live-4f9a2c7e81"


def _text_source() -> Image.Image:
    """Imagen con texto conocido: un secreto y una línea que no se tapa."""
    img = Image.new("RGB", (900, 220), (255, 255, 255))
    draw = ImageDraw.Draw(img)
    try:
        font = ImageFont.truetype("arial.ttf", 30)
    except OSError:
        font = ImageFont.load_default()
    draw.text((36, 40), SECRET, fill=(15, 23, 42), font=font)
    draw.text((36, 120), "correo.privado@ejemplo.com", fill=(15, 23, 42), font=font)
    return img


AREA = Rect(30, 34, 640, 46)


def _area_box() -> tuple[int, int, int, int]:
    return AREA.to_int_tuple()


def _ink_pixels(img: Image.Image, box: tuple[int, int, int, int]) -> int:
    return sum(1 for px in img.crop(box).getdata() if px != (255, 255, 255))


def test_text_source_has_ink_in_area() -> None:
    assert _ink_pixels(_text_source(), _area_box()) > 300


def test_redact_fills_every_pixel_with_solid_color() -> None:
    src = _text_source()
    crop = Rect(0, 0, src.width, src.height)
    for color in (REDACT_BLACK, REDACT_DARK_GRAY, "#80FF0000"):
        expected = parse_redact_color(color)
        ann = BlurAnnotation(rect=AREA, mode="redact", redact_color=color)
        flat = apply_blurs_to_crop(src, crop, [ann]).convert("RGBA")
        pixels = list(flat.crop(_area_box()).getdata())
        assert pixels, "el área debe tener píxeles"
        assert all(px == (*expected, 255) for px in pixels), f"Redact {color}: hay píxeles que no son el color sólido"
        # Fuera del área no se toca nada
        assert flat.getpixel((5, 5)) == (255, 255, 255, 255)


def test_redact_render_annotated_is_opaque_solid() -> None:
    src = _text_source().convert("RGBA")
    ann = BlurAnnotation(rect=AREA, mode="redact")
    qimg = render_annotated_image(src, Rect(0, 0, src.width, src.height), [ann])
    left, top, right, bottom = _area_box()
    for y in range(top, bottom):
        for x in range(left, right):
            c = qimg.pixelColor(x, y)
            assert (c.red(), c.green(), c.blue(), c.alpha()) == (0, 0, 0, 255)


def test_pixelate_blocks_are_uniform_and_true_mean() -> None:
    src = _text_source()
    crop = Rect(0, 0, src.width, src.height)
    for area in (AREA, Rect(30, 30, 640, 90)):
        ann = BlurAnnotation(rect=area, mode="pixelate", strength=2)
        flat = apply_blurs_to_crop(src, crop, [ann])
        left, top, right, bottom = area.to_int_tuple()
        block = effective_pixel_block(PIXELATE_BLOCKS[2], bottom - top)
        assert block >= math.ceil((bottom - top) / 3)
        for by in range(top, bottom, block):
            for bx in range(left, right, block):
                box = (bx, by, min(bx + block, right), min(by + block, bottom))
                out_tile = list(flat.crop(box).getdata())
                assert len(set(out_tile)) == 1, f"Bloque no uniforme en {box}"
                src_tile = list(src.crop(box).getdata())
                n = len(src_tile)
                mean = tuple((sum(p[i] for p in src_tile) + n // 2) // n for i in range(3))
                assert all(abs(out_tile[0][i] - mean[i]) <= 1 for i in range(3)), "El bloque debe ser la media real"


def test_pixelate_min_block_is_third_of_height() -> None:
    assert effective_pixel_block(10, 30) == 10
    assert effective_pixel_block(10, 60) == 20
    assert effective_pixel_block(24, 30) == 24
    assert effective_pixel_block(16, 100) == 34


def _png_chunk_types(path: Path) -> list[str]:
    data = path.read_bytes()
    assert data[:8] == b"\x89PNG\r\n\x1a\n"
    pos, types = 8, []
    while pos + 8 <= len(data):
        (length,) = struct.unpack(">I", data[pos : pos + 4])
        ctype = data[pos + 4 : pos + 8].decode("ascii")
        types.append(ctype)
        pos += 12 + length
        if ctype == "IEND":
            break
    return types


def test_exported_png_is_flattened_and_has_no_metadata(tmp_path: Path) -> None:
    src = _text_source()
    src.info["Comment"] = "metadatos de la captura original"
    out = tmp_path / "tapado.png"
    export_annotated_png(src, Rect(0, 0, src.width, src.height), [BlurAnnotation(rect=AREA, mode="redact")], out)
    chunks = _png_chunk_types(out)
    for forbidden in ("tEXt", "iTXt", "zTXt", "eXIf", "tIME"):
        assert forbidden not in chunks, f"El PNG no debe llevar {forbidden}: {chunks}"
    loaded = Image.open(out).convert("RGB")
    assert all(px == (0, 0, 0) for px in loaded.crop(_area_box()).getdata())
    assert not any(k.lower() in ("comment", "exif") for k in Image.open(out).info)


def test_clipboard_payload_is_flattened() -> None:
    """El portapapeles recibe el mismo QImage aplanado que se exporta."""
    from PySide6.QtCore import QBuffer, QIODevice

    src = _text_source()
    qimg = render_annotated_image(src, Rect(0, 0, src.width, src.height), [BlurAnnotation(rect=AREA, mode="redact")])
    buf = QBuffer()
    buf.open(QIODevice.OpenModeFlag.WriteOnly)
    qimg.save(buf, "PNG")
    data = bytes(buf.data())
    buf.close()
    from io import BytesIO

    loaded = Image.open(BytesIO(data)).convert("RGB")
    assert all(px == (0, 0, 0) for px in loaded.crop(_area_box()).getdata())


def test_default_blur_mode_is_pixelate() -> None:
    assert AppConfig().default_blur_mode == "pixelate"
    assert BlurAnnotation(rect=AREA).mode == "pixelate"


def test_config_migration_respects_user_choice(tmp_path: Path) -> None:
    p = tmp_path / "config.json"
    p.write_text(json.dumps({"default_blur_mode": "gaussian"}), encoding="utf-8")
    assert AppConfig.load(p).default_blur_mode == "pixelate"

    p.write_text(json.dumps({"default_blur_mode": "pixelate"}), encoding="utf-8")
    kept = AppConfig.load(p)
    assert kept.default_blur_mode == "pixelate" and kept.blur_mode_user_set

    p.write_text(json.dumps({"default_blur_mode": "gaussian", "blur_mode_user_set": True}), encoding="utf-8")
    assert AppConfig.load(p).default_blur_mode == "gaussian"

    p.write_text(json.dumps({"default_blur_mode": "redact", "redact_color": "dark_gray"}), encoding="utf-8")
    rc = AppConfig.load(p)
    assert rc.default_blur_mode == "redact" and rc.resolved_redact_color() == REDACT_DARK_GRAY
