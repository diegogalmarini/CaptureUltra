"""Integración con el inicio automático de Windows (HKCU Run) y detección de entorno."""

from __future__ import annotations

import csv
import io
import subprocess
import sys
import winreg
from pathlib import Path

RUN_SUBKEY = r"Software\Microsoft\Windows\CurrentVersion\Run"
RUN_VALUE_NAME = "CapturUltra"


def get_launch_command() -> str:
    """Devuelve la línea de comandos apropiada para arrancar CapturUltra minimizado al inicio."""
    if getattr(sys, "frozen", False):
        exe_path = Path(sys.executable).resolve()
        return f'"{exe_path}" --minimized'

    main_script = Path(__file__).resolve().parent.parent / "main.py"
    python_exe = Path(sys.executable)
    pythonw_exe = python_exe.with_name("pythonw.exe")
    runner = pythonw_exe if pythonw_exe.exists() else python_exe
    return f'"{runner}" "{main_script}" --minimized'


def is_startup_enabled(
    subkey: str = RUN_SUBKEY,
    value_name: str = RUN_VALUE_NAME,
) -> bool:
    """Comprueba si existe la entrada de inicio automático en HKCU."""
    try:
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, subkey, 0, winreg.KEY_READ) as key:
            val, _ = winreg.QueryValueEx(key, value_name)
            return bool(str(val).strip())
    except FileNotFoundError:
        return False
    except OSError:
        return False


def get_startup_command(
    subkey: str = RUN_SUBKEY,
    value_name: str = RUN_VALUE_NAME,
) -> str | None:
    try:
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, subkey, 0, winreg.KEY_READ) as key:
            val, _ = winreg.QueryValueEx(key, value_name)
            return str(val)
    except OSError:
        return None


def set_startup_enabled(
    enabled: bool,
    command: str | None = None,
    subkey: str = RUN_SUBKEY,
    value_name: str = RUN_VALUE_NAME,
) -> bool:
    """Habilita o deshabilita el inicio automático con Windows en HKCU\\...\\Run."""
    if enabled:
        cmd = command or get_launch_command()
        with winreg.CreateKeyEx(winreg.HKEY_CURRENT_USER, subkey, 0, winreg.KEY_SET_VALUE) as key:
            winreg.SetValueEx(key, value_name, 0, winreg.REG_SZ, cmd)
        return True

    try:
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, subkey, 0, winreg.KEY_SET_VALUE) as key:
            winreg.DeleteValue(key, value_name)
    except FileNotFoundError:
        pass
    return False


def is_lightshot_running() -> bool:
    """Detecta si Lightshot.exe está ejecutándose actualmente (solo informativo)."""
    try:
        out = subprocess.check_output(
            ["tasklist", "/FI", "IMAGENAME eq Lightshot.exe", "/FO", "CSV", "/NH"],
            text=True,
            creationflags=subprocess.CREATE_NO_WINDOW,
            timeout=2.0,
        )
        rows = list(csv.reader(io.StringIO(out)))
        return any(row and row[0].lower() == "lightshot.exe" for row in rows)
    except Exception:
        return False
