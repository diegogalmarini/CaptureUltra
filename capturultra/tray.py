"""Aplicación en bandeja del sistema, instancia única IPC y coordinación principal."""

from __future__ import annotations

import os

from PySide6.QtCore import QObject, QTimer, Qt
from PySide6.QtGui import QAction
from PySide6.QtNetwork import QLocalServer
from PySide6.QtWidgets import QApplication, QMenu, QSystemTrayIcon

from capturultra.capture import capture_virtual_desktop
from capturultra.config import AppConfig
from capturultra.hotkey_parser import format_hotkey_display
from capturultra.hotkeys import GlobalHotkeyManager
from capturultra.icons import create_app_icon
from capturultra.ocr import transcribe_image_with_language
from capturultra.overlay import CaptureOverlay
from capturultra.settings_dialog import SettingsDialog
from capturultra.startup import is_startup_enabled, set_startup_enabled
from capturultra.transcription_dialog import TranscriptionDialog
from capturultra.version import APP_IPC_NAME, APP_NAME


class CapturUltraApp(QObject):
    """Controlador principal de CapturUltra en segundo plano."""

    def __init__(self, app: QApplication) -> None:
        super().__init__(app)
        self._app = app
        self._app.setQuitOnLastWindowClosed(False)
        self._app.setApplicationName(APP_NAME)
        self._icon = create_app_icon(64)
        self._app.setWindowIcon(self._icon)

        self._config = AppConfig.load()
        self._hotkey_manager = GlobalHotkeyManager(self)
        self._hotkey_manager.set_hotkeys(self._config.active_hotkeys())
        self._hotkey_manager.triggered.connect(self._on_hotkey_triggered, Qt.ConnectionType.QueuedConnection)
        self._hotkey_manager.hook_error.connect(self._on_hook_error, Qt.ConnectionType.QueuedConnection)

        self._overlay = CaptureOverlay(self._config)
        self._overlay.finished_copy.connect(self._on_capture_copied)
        self._overlay.finished_save.connect(self._on_capture_saved)
        self._overlay.transcribe_requested.connect(self._on_transcribe_requested)
        self._overlay.cancelled.connect(self._on_capture_cancelled)

        self._settings_dialog: SettingsDialog | None = None
        self._transcription_dialog: TranscriptionDialog | None = None

        self._setup_tray()
        self._setup_ipc_server()

    def start(self, initial_action: str = "minimized") -> None:
        self._hotkey_manager.start()
        self._refresh_tray_menu()
        self._tray.show()

        if initial_action == "capture":
            QTimer.singleShot(150, self.trigger_capture)
        elif initial_action == "settings":
            QTimer.singleShot(150, self.open_settings)
        elif self._config.show_notifications:
            hk = format_hotkey_display(self._config.primary_hotkey)
            self._tray.showMessage(
                APP_NAME,
                f"Listo en segundo plano. Pulsa {hk} para capturar.",
                QSystemTrayIcon.MessageIcon.Information,
                2500,
            )

    def _setup_tray(self) -> None:
        self._tray = QSystemTrayIcon(self._icon, self)
        self._tray.activated.connect(self._on_tray_activated)
        self._menu = QMenu()
        self._tray.setContextMenu(self._menu)

    def _refresh_tray_menu(self) -> None:
        self._menu.clear()
        hk = format_hotkey_display(self._config.primary_hotkey)
        self._tray.setToolTip(f"{APP_NAME} — Pulsa {hk} para capturar")

        act_capture = QAction(f"Nueva captura ({hk})", self._menu)
        act_capture.triggered.connect(self.trigger_capture)
        self._menu.addAction(act_capture)

        act_ocr = QAction("Transcribir texto (OCR)", self._menu)
        act_ocr.triggered.connect(self.trigger_ocr_capture)
        self._menu.addAction(act_ocr)

        act_folder = QAction("Abrir carpeta de capturas", self._menu)
        act_folder.triggered.connect(self._open_save_folder)
        self._menu.addAction(act_folder)

        self._menu.addSeparator()

        act_settings = QAction("Configuración y atajos…", self._menu)
        act_settings.triggered.connect(self.open_settings)
        self._menu.addAction(act_settings)

        act_startup = QAction("Iniciar con Windows", self._menu)
        act_startup.setCheckable(True)
        act_startup.setChecked(is_startup_enabled())
        act_startup.toggled.connect(self._toggle_startup)
        self._menu.addAction(act_startup)

        self._menu.addSeparator()

        act_quit = QAction("Salir", self._menu)
        act_quit.triggered.connect(self.quit_app)
        self._menu.addAction(act_quit)

    def _setup_ipc_server(self) -> None:
        QLocalServer.removeServer(APP_IPC_NAME)
        self._ipc_server = QLocalServer(self)
        self._ipc_server.newConnection.connect(self._on_ipc_connection)
        self._ipc_server.listen(APP_IPC_NAME)

    def _on_ipc_connection(self) -> None:
        sock = self._ipc_server.nextPendingConnection()
        if sock is None:
            return
        sock.readyRead.connect(lambda: self._handle_ipc_message(sock))

    def _handle_ipc_message(self, sock) -> None:
        data = bytes(sock.readAll()).decode("utf-8", errors="ignore").strip().upper()
        sock.disconnectFromServer()
        if data == "SETTINGS":
            self.open_settings()
        else:
            self.trigger_capture()

    def _on_tray_activated(self, reason: QSystemTrayIcon.ActivationReason) -> None:
        if reason in (
            QSystemTrayIcon.ActivationReason.Trigger,
            QSystemTrayIcon.ActivationReason.DoubleClick,
        ):
            self.trigger_capture()

    def _on_hotkey_triggered(self, _spec: str) -> None:
        if self._settings_dialog is not None and self._settings_dialog.isVisible():
            return
        self.trigger_capture()

    def _on_hook_error(self, message: str) -> None:
        self._tray.showMessage(APP_NAME, message, QSystemTrayIcon.MessageIcon.Warning, 5000)

    def trigger_capture(self, auto_transcribe: bool = False) -> None:
        if self._overlay.isVisible():
            return
        self._hotkey_manager.set_paused(True)
        capture = capture_virtual_desktop()
        self._overlay.start_capture(capture, auto_transcribe=auto_transcribe)

    def trigger_ocr_capture(self) -> None:
        self.trigger_capture(auto_transcribe=True)

    def _on_transcribe_requested(self, cropped_pil) -> None:
        self._hotkey_manager.set_paused(False)
        res = transcribe_image_with_language(cropped_pil, language_tag=self._config.ocr_language)
        copied = False
        if res.text and self._config.ocr_auto_copy:
            cb = QApplication.clipboard()
            if cb is not None:
                cb.setText(res.text)
                copied = True
        if self._config.show_notifications and res.text:
            msg = (
                f"Texto ({res.language_name}) copiado al portapapeles."
                if copied
                else f"Texto ({res.language_name}) transcrito."
            )
            self._tray.showMessage(
                APP_NAME,
                msg,
                QSystemTrayIcon.MessageIcon.Information,
                2500,
            )
        self._transcription_dialog = TranscriptionDialog(
            self._config,
            source_image=cropped_pil,
            initial_text=res.text,
            auto_copied=copied,
            detected_language=res.language_name,
            auto_detected=res.auto_detected,
        )
        self._transcription_dialog.show()
        self._transcription_dialog.raise_()
        self._transcription_dialog.activateWindow()

    def _on_capture_copied(self, dims: str) -> None:
        self._hotkey_manager.set_paused(False)
        if self._config.show_notifications:
            self._tray.showMessage(
                APP_NAME,
                f"Captura copiada al portapapeles ({dims}).",
                QSystemTrayIcon.MessageIcon.Information,
                2500,
            )

    def _on_capture_saved(self, path: str) -> None:
        self._hotkey_manager.set_paused(False)
        if self._config.show_notifications:
            self._tray.showMessage(
                APP_NAME,
                f"PNG guardado en:\n{path}",
                QSystemTrayIcon.MessageIcon.Information,
                3500,
            )

    def _on_capture_cancelled(self) -> None:
        self._hotkey_manager.set_paused(False)

    def open_settings(self) -> None:
        if self._settings_dialog is None:
            self._settings_dialog = SettingsDialog(self._config, self._hotkey_manager)
            self._settings_dialog.settings_applied.connect(self._refresh_tray_menu)
        self._settings_dialog._load_values()
        self._settings_dialog.show()
        self._settings_dialog.raise_()
        self._settings_dialog.activateWindow()

    def _open_save_folder(self) -> None:
        folder = self._config.resolved_save_dir()
        folder.mkdir(parents=True, exist_ok=True)
        os.startfile(str(folder))

    def _toggle_startup(self, checked: bool) -> None:
        set_startup_enabled(checked)
        self._refresh_tray_menu()

    def quit_app(self) -> None:
        self._hotkey_manager.stop()
        self._ipc_server.close()
        self._tray.hide()
        self._app.quit()
