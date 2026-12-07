"""Tests de persistencia de configuración local."""

from pathlib import Path

from capturultra.config import AppConfig


def test_config_roundtrip(tmp_path: Path) -> None:
    cfg_path = tmp_path / "CapturUltra" / "config.json"
    cfg = AppConfig(
        primary_hotkey="Ctrl+Shift+S",
        secondary_hotkey="PrintScreen",
        save_dir=str(tmp_path / "MisCapturas"),
        quick_save=True,
        default_blur_mode="pixelate",
        default_blur_strength=3,
    )
    cfg.save(cfg_path)

    loaded = AppConfig.load(cfg_path)
    assert loaded.primary_hotkey == "Ctrl+Shift+S"
    assert loaded.secondary_hotkey == "PrintScreen"
    assert loaded.quick_save is True
    assert loaded.default_blur_mode == "pixelate"
    assert loaded.default_blur_strength == 3
    assert loaded.active_hotkeys() == ["Ctrl+Shift+S", "PrintScreen"]
