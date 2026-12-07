"""Tests del motor local de transcripción OCR y autodetección de idioma."""

from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

from capturultra.ocr import (
    get_available_ocr_languages,
    transcribe_image,
    transcribe_image_with_language,
)


def _render_text_image(lines: list[str]) -> Image.Image:
    img = Image.new("RGB", (1100, 280), (255, 255, 255))
    draw = ImageDraw.Draw(img)
    try:
        font = ImageFont.truetype("segoeui.ttf", 34)
    except OSError:
        font = ImageFont.load_default(size=30)

    y = 45
    for line in lines:
        draw.text((40, y), line, fill=(15, 23, 42), font=font)
        y += 68
    return img


def test_available_ocr_languages_non_empty() -> None:
    langs = get_available_ocr_languages()
    assert len(langs) >= 1
    tags = {tag for tag, _name in langs}
    assert any(t.startswith(("es", "en")) for t in tags)


def test_transcribe_synthetic_spanish_text() -> None:
    img = _render_text_image([
        "Factura 2026 - Total 150 EUR",
        "CapturUltra transcripcion local",
    ])
    text = transcribe_image(img, language_tag="es-ES")
    low = text.lower()
    assert "factura" in low
    assert "2026" in low
    assert "150" in low


def test_auto_detect_spanish_language() -> None:
    img = _render_text_image([
        "Configuración de la cuenta:",
        "revisa tu dirección de correo y guarda el archivo.",
    ])
    res = transcribe_image_with_language(img, language_tag="auto")
    assert res.auto_detected is True
    assert res.language_tag.lower().startswith("es"), f"Detectó {res.language_tag} en lugar de es*"
    low = res.text.lower()
    assert "configuraci" in low
    assert "correo" in low
    assert "archivo" in low


def test_auto_detect_english_language() -> None:
    img = _render_text_image([
        "Please review your billing settings",
        "and click save to update your account.",
    ])
    res = transcribe_image_with_language(img, language_tag="auto")
    assert res.auto_detected is True
    assert res.language_tag.lower().startswith("en"), f"Detectó {res.language_tag} en lugar de en*"
    low = res.text.lower()
    assert "billing" in low
    assert "settings" in low
    assert "account" in low


def test_transcribe_sample_capture_image() -> None:
    sample_path = Path(__file__).resolve().parent.parent / "samples" / "captura_ejemplo_antes.png"
    if not sample_path.exists():
        return
    img = Image.open(sample_path).convert("RGB")
    res = transcribe_image_with_language(img, language_tag="auto")
    assert res.language_tag.lower().startswith("es")
    low = res.text.lower()
    assert "factura" in low or "configuraci" in low
    assert "diego.privado@ejemplo.com" in low or "sk-live" in low
