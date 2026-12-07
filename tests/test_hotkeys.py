"""Tests de parseo, formato y traducciones de atajos de teclado."""

from capturultra.hotkey_parser import VK_SNAPSHOT, format_hotkey_display, parse_hotkey


def test_parse_printscreen_aliases() -> None:
    for alias in ("PrintScreen", "prtsc", "Imp Pant", "snapshot"):
        parsed = parse_hotkey(alias)
        assert parsed is not None
        assert parsed.canonical == "PrintScreen"
        assert parsed.vk == VK_SNAPSHOT
        assert parsed.display() == "Imp Pant"


def test_parse_modifier_combinations() -> None:
    parsed = parse_hotkey("shift + ctrl + s")
    assert parsed is not None
    assert parsed.canonical == "Ctrl+Shift+S"
    assert parsed.ctrl is True
    assert parsed.shift is True
    assert parsed.alt is False
    assert parsed.vk == ord("S")
    assert format_hotkey_display(parsed.canonical) == "Ctrl + Shift + S"


def test_invalid_hotkey_returns_none() -> None:
    assert parse_hotkey("") is None
    assert parse_hotkey("Ctrl+Shift") is None
    assert parse_hotkey("TeclaInexistente") is None
