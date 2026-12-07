"""Punto de entrada de CapturUltra con soporte DPI Per-Monitor V2 e instancia única."""

from __future__ import annotations

import argparse
import ctypes
import os
import sys

# Evitar cargas innecesarias de OpenGL en drivers de vídeo
os.environ.setdefault("QT_OPENGL", "software")

from PySide6.QtNetwork import QLocalSocket
from PySide6.QtWidgets import QApplication

from capturultra.tray import CapturUltraApp
from capturultra.version import APP_IPC_NAME


def _enable_per_monitor_dpi_awareness() -> None:
    """Activa DPI Awareness Per-Monitor V2 antes de inicializar Qt."""
    try:
        # DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4
        ctypes.windll.user32.SetProcessDpiAwarenessContext(ctypes.c_void_p(-4))
    except Exception:
        try:
            ctypes.windll.shcore.SetProcessDpiAwareness(2)
        except Exception:
            pass


def _notify_running_instance(command: str) -> bool:
    """Si ya existe una instancia de CapturUltra, le envía el comando y devuelve True."""
    socket = QLocalSocket()
    socket.connectToServer(APP_IPC_NAME)
    if not socket.waitForConnected(250):
        return False
    socket.write(command.encode("utf-8"))
    socket.flush()
    socket.waitForBytesWritten(300)
    socket.disconnectFromServer()
    return True


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="CapturUltra - Capturas de pantalla locales para Windows")
    parser.add_argument("--minimized", action="store_true", help="Iniciar minimizado en la bandeja del sistema")
    parser.add_argument("--capture", action="store_true", help="Lanzar una captura inmediatamente")
    parser.add_argument("--settings", action="store_true", help="Abrir la ventana de configuración")
    args, qt_args = parser.parse_args(argv)

    _enable_per_monitor_dpi_awareness()
    app = QApplication([sys.argv[0], *qt_args])

    if args.settings:
        initial_action = "settings"
        ipc_cmd = "SETTINGS"
    elif args.capture:
        initial_action = "capture"
        ipc_cmd = "CAPTURE"
    elif args.minimized:
        initial_action = "minimized"
        ipc_cmd = "CAPTURE"
    else:
        # Al abrir CapturUltra manualmente sin flags, queda en bandeja; si ya corría, abre captura
        initial_action = "minimized"
        ipc_cmd = "CAPTURE"

    if _notify_running_instance(ipc_cmd):
        return 0

    controller = CapturUltraApp(app)
    controller.start(initial_action=initial_action)
    return app.exec()


if __name__ == "__main__":
    raise SystemExit(main())
