"""Gestión de configuración persistente local para CapturUltra."""

from __future__ import annotations

import json
import os
from dataclasses import asdict, dataclass
from pathlib import Path
from typing import Literal

from capturultra.version import APP_NAME


def default_config_path() -> Path:
    """Ruta estándar en %APPDATA%\\CapturUltra\\config.json."""
    appdata = os.environ.get("APPDATA")
    if appdata:
        base = Path(appdata)
    else:
        base = Path.home() / "AppData" / "Roaming"
    return base / APP_NAME / "config.json"


def default_save_dir() -> Path:
    """Carpeta por defecto para guardar capturas PNG."""
    pictures = Path.home() / "Pictures"
    if not pictures.exists():
        pictures = Path.home()
    return pictures / APP_NAME


@dataclass
class AppConfig:
    primary_hotkey: str = "PrintScreen"
    secondary_hotkey: str = "Ctrl+Shift+4"
    save_dir: str = ""
    quick_save: bool = False
    default_color: str = "#FF3B30"
    default_blur_mode: Literal["gaussian", "pixelate"] = "gaussian"
    default_blur_strength: int = 2
    default_stroke_size: int = 2  # 1=S, 2=M, 3=L
    show_notifications: bool = True
    ocr_language: str = "auto"
    ocr_auto_copy: bool = True

    def __post_init__(self) -> None:
        if not self.save_dir:
            self.save_dir = str(default_save_dir())
        if self.default_blur_mode not in ("gaussian", "pixelate"):
            self.default_blur_mode = "gaussian"
        self.default_blur_strength = max(1, min(3, int(self.default_blur_strength)))
        self.default_stroke_size = max(1, min(3, int(self.default_stroke_size)))

    def resolved_save_dir(self) -> Path:
        p = Path(self.save_dir) if self.save_dir else default_save_dir()
        return p

    def active_hotkeys(self) -> list[str]:
        keys: list[str] = []
        for k in (self.primary_hotkey, self.secondary_hotkey):
            k_clean = (k or "").strip()
            if k_clean and k_clean not in keys:
                keys.append(k_clean)
        return keys

    def save(self, path: Path | None = None) -> Path:
        target = path or default_config_path()
        target.parent.mkdir(parents=True, exist_ok=True)
        payload = asdict(self)
        target.write_text(json.dumps(payload, indent=2, ensure_ascii=False), encoding="utf-8")
        return target

    @classmethod
    def load(cls, path: Path | None = None) -> AppConfig:
        target = path or default_config_path()
        if not target.exists():
            return cls()
        try:
            raw = json.loads(target.read_text(encoding="utf-8"))
            if not isinstance(raw, dict):
                return cls()
            valid_fields = {f for f in cls.__dataclass_fields__}
            filtered = {k: v for k, v in raw.items() if k in valid_fields}
            return cls(**filtered)
        except Exception:
            return cls()
