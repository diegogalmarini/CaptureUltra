"""Tests de registro de inicio automático en una clave aislada de HKCU."""

import winreg

from capturultra.startup import get_startup_command, is_startup_enabled, set_startup_enabled


def test_startup_registry_isolated_roundtrip() -> None:
    test_subkey = r"Software\CapturUltra_UnitTest_Temp"
    value_name = "CapturUltraTest"
    try:
        set_startup_enabled(False, subkey=test_subkey, value_name=value_name)
        assert is_startup_enabled(subkey=test_subkey, value_name=value_name) is False

        cmd = '"C:\\Test\\CapturUltra.exe" --minimized'
        set_startup_enabled(True, command=cmd, subkey=test_subkey, value_name=value_name)
        assert is_startup_enabled(subkey=test_subkey, value_name=value_name) is True
        assert get_startup_command(subkey=test_subkey, value_name=value_name) == cmd

        set_startup_enabled(False, subkey=test_subkey, value_name=value_name)
        assert is_startup_enabled(subkey=test_subkey, value_name=value_name) is False
    finally:
        try:
            winreg.DeleteKey(winreg.HKEY_CURRENT_USER, test_subkey)
        except OSError:
            pass
