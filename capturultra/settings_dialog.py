"""Ventana de configuración de CapturUltra: atajos personalizados, inicio con Windows y guardado."""

from __future__ import annotations

from pathlib import Path

from PySide6.QtCore import Qt, Signal
from PySide6.QtGui import QKeyEvent
from PySide6.QtWidgets import (
    QCheckBox,
    QComboBox,
    QDialog,
    QFileDialog,
    QFormLayout,
    QFrame,
    QGroupBox,
    QHBoxLayout,
    QLabel,
    QLineEdit,
    QMessageBox,
    QPushButton,
    QVBoxLayout,
    QWidget,
)

from capturultra.config import AppConfig
from capturultra.hotkey_parser import format_hotkey_display, parse_hotkey, qt_key_event_to_spec
from capturultra.hotkeys import GlobalHotkeyManager
from capturultra.icons import create_app_icon
from capturultra.ocr import get_available_ocr_languages
from capturultra.startup import is_lightshot_running, is_startup_enabled, set_startup_enabled


class HotkeyRecorderButton(QPushButton):
    """Botón interactivo para grabar un atajo de teclado (incluyendo Imp Pant)."""

    recording_changed = Signal(bool)
    hotkey_changed = Signal(str)

    def __init__(self, initial_spec: str = "", allow_empty: bool = False, parent: QWidget | None = None) -> None:
        super().__init__(parent)
        self._spec = initial_spec
        self._allow_empty = allow_empty
        self._recording = False
        self.setCheckable(False)
        self.setMinimumHeight(34)
        self.setCursor(Qt.CursorShape.PointingHandCursor)
        self.clicked.connect(self._start_recording)
        self._refresh_text()

    def spec(self) -> str:
        return self._spec

    def set_spec(self, spec: str) -> None:
        parsed = parse_hotkey(spec)
        self._spec = parsed.canonical if parsed else ""
        self._recording = False
        self._refresh_text()
        self.hotkey_changed.emit(self._spec)

    def _refresh_text(self) -> None:
        if self._recording:
            self.setText("Pulsa tu atajo ahora… (Esc para cancelar)")
            self.setStyleSheet(
                "QPushButton { background-color: rgba(56, 189, 248, 0.22); "
                "border: 1.5px solid #38BDF8; border-radius: 7px; color: #FFFFFF; font-weight: 600; padding: 4px 10px; }"
            )
        else:
            label = format_hotkey_display(self._spec) if self._spec else "Sin asignar (clic para grabar)"
            self.setText(label)
            self.setStyleSheet(
                "QPushButton { background-color: #1E293B; border: 1px solid #334155; "
                "border-radius: 7px; color: #F8FAFC; font-weight: 600; padding: 4px 10px; }"
                "QPushButton:hover { border-color: #38BDF8; }"
            )

    def _start_recording(self) -> None:
        self._recording = True
        self._refresh_text()
        self.setFocus()
        self.recording_changed.emit(True)

    def _stop_recording(self) -> None:
        if self._recording:
            self._recording = False
            self._refresh_text()
            self.recording_changed.emit(False)

    def _handle_key(self, event: QKeyEvent) -> bool:
        if not self._recording:
            return False
        if event.key() == Qt.Key.Key_Escape:
            self._stop_recording()
            return True
        if self._allow_empty and event.key() in (Qt.Key.Key_Backspace, Qt.Key.Key_Delete) and event.modifiers() == Qt.KeyboardModifier.NoModifier:
            self._spec = ""
            self._stop_recording()
            self.hotkey_changed.emit("")
            return True

        spec = qt_key_event_to_spec(event)
        if spec:
            self._spec = spec
            self._stop_recording()
            self.hotkey_changed.emit(spec)
            return True
        return False

    def keyPressEvent(self, event: QKeyEvent) -> None:
        if self._handle_key(event):
            event.accept()
            return
        if self._recording:
            event.accept()
            return
        super().keyPressEvent(event)

    def keyReleaseEvent(self, event: QKeyEvent) -> None:
        # En Windows, Qt suele entregar Qt.Key_Print solo en keyReleaseEvent
        if self._handle_key(event):
            event.accept()
            return
        super().keyReleaseEvent(event)

    def focusOutEvent(self, event) -> None:
        self._stop_recording()
        super().focusOutEvent(event)


class SettingsDialog(QDialog):
    """Diálogo de preferencias locales de CapturUltra."""

    settings_applied = Signal()

    def __init__(
        self,
        config: AppConfig,
        hotkey_manager: GlobalHotkeyManager,
        parent: QWidget | None = None,
    ) -> None:
        super().__init__(parent)
        self._config = config
        self._hotkey_manager = hotkey_manager

        self.setWindowTitle("Configuración — CapturUltra")
        self.setWindowIcon(create_app_icon(64))
        self.setMinimumWidth(680)
        self._build_ui()
        self._apply_theme()
        self._load_values()

    def _build_ui(self) -> None:
        root = QVBoxLayout(self)
        root.setSpacing(12)
        root.setContentsMargins(16, 16, 16, 16)

        # Estado de atajos y LightShot
        self._status_label = QLabel(self)
        self._status_label.setWordWrap(True)
        root.addWidget(self._status_label)

        self._lightshot_banner = QFrame(self)
        self._lightshot_banner.setObjectName("WarningBanner")
        lb_layout = QVBoxLayout(self._lightshot_banner)
        lb_layout.setContentsMargins(10, 8, 10, 8)
        self._lightshot_text = QLabel(
            "Aviso: LightShot está ejecutándose ahora mismo en tu equipo. CapturUltra usa un hook de "
            "teclado global para capturar Imp Pant igualmente, pero te recomendamos cerrar o desactivar "
            "LightShot desde la bandeja del sistema para evitar solapamientos.",
            self._lightshot_banner,
        )
        self._lightshot_text.setWordWrap(True)
        lb_layout.addWidget(self._lightshot_text)
        root.addWidget(self._lightshot_banner)

        # Grupo: Atajos de teclado
        hk_group = QGroupBox("Atajos de teclado globales", self)
        hk_layout = QVBoxLayout(hk_group)
        hk_form = QFormLayout()
        hk_form.setSpacing(8)

        self._primary_recorder = HotkeyRecorderButton(allow_empty=False, parent=self)
        self._primary_recorder.recording_changed.connect(self._on_recording_state)

        self._secondary_recorder = HotkeyRecorderButton(allow_empty=True, parent=self)
        self._secondary_recorder.recording_changed.connect(self._on_recording_state)

        sec_row = QHBoxLayout()
        sec_row.addWidget(self._secondary_recorder, 1)
        btn_clear_sec = QPushButton("Limpiar", self)
        btn_clear_sec.setFixedHeight(34)
        btn_clear_sec.clicked.connect(lambda: self._secondary_recorder.set_spec(""))
        sec_row.addWidget(btn_clear_sec)

        hk_form.addRow("Atajo principal:", self._primary_recorder)
        hk_form.addRow("Atajo alternativo:", sec_row)
        hk_layout.addLayout(hk_form)

        # Presets rápidos para el atajo principal
        presets_row = QHBoxLayout()
        presets_lbl = QLabel("Opciones rápidas:", self)
        presets_row.addWidget(presets_lbl)
        for spec, label in [
            ("PrintScreen", "Imp Pant"),
            ("Ctrl+Shift+S", "Ctrl+Shift+S"),
            ("Ctrl+Shift+4", "Ctrl+Shift+4"),
            ("Alt+PrintScreen", "Alt+Imp Pant"),
            ("Ctrl+Alt+A", "Ctrl+Alt+A"),
        ]:
            pbtn = QPushButton(label, self)
            pbtn.setFixedHeight(28)
            pbtn.setStyleSheet("padding: 2px 10px;")
            pbtn.setCursor(Qt.CursorShape.PointingHandCursor)
            pbtn.clicked.connect(lambda _c=False, s=spec: self._primary_recorder.set_spec(s))
            presets_row.addWidget(pbtn)
        presets_row.addStretch(1)
        hk_layout.addLayout(presets_row)
        root.addWidget(hk_group)

        # Grupo: Guardado y preferencias
        save_group = QGroupBox("Guardado y herramientas (100% local)", self)
        save_form = QFormLayout(save_group)
        save_form.setSpacing(8)

        dir_row = QHBoxLayout()
        self._save_dir_edit = QLineEdit(self)
        btn_browse = QPushButton("Elegir…", self)
        btn_browse.clicked.connect(self._browse_dir)
        dir_row.addWidget(self._save_dir_edit, 1)
        dir_row.addWidget(btn_browse)
        save_form.addRow("Carpeta por defecto:", dir_row)

        self._quick_save_cb = QCheckBox("Guardado rápido sin diálogo de archivo (en la carpeta elegida)", self)
        save_form.addRow("", self._quick_save_cb)

        self._blur_mode_combo = QComboBox(self)
        self._blur_mode_combo.addItem("Pixelado por bloques", "pixelate")
        self._blur_mode_combo.addItem("Tapado sólido (irreversible)", "redact")
        self._blur_mode_combo.addItem("Difuminado gaussiano", "gaussian")
        save_form.addRow("Modo de privacidad:", self._blur_mode_combo)

        self._redact_color_combo = QComboBox(self)
        self._redact_color_combo.addItem("Negro", "black")
        self._redact_color_combo.addItem("Gris oscuro", "dark_gray")
        save_form.addRow("Color del tapado:", self._redact_color_combo)

        self._ocr_lang_combo = QComboBox(self)
        self._ocr_lang_combo.addItem("Automático (detectar idioma)", "auto")
        for tag, name in get_available_ocr_languages():
            self._ocr_lang_combo.addItem(f"{name} ({tag})", tag)
        save_form.addRow("Idioma de transcripción (OCR):", self._ocr_lang_combo)

        self._ocr_auto_copy_cb = QCheckBox("Copiar automáticamente el texto al transcribir", self)
        save_form.addRow("", self._ocr_auto_copy_cb)

        self._startup_cb = QCheckBox("Ejecutar CapturUltra automáticamente al iniciar Windows", self)
        save_form.addRow("", self._startup_cb)

        self._notif_cb = QCheckBox("Mostrar aviso en bandeja al copiar o guardar PNG", self)
        save_form.addRow("", self._notif_cb)
        root.addWidget(save_group)

        # Botones inferiores
        btn_row = QHBoxLayout()
        btn_row.addStretch(1)
        btn_cancel = QPushButton("Cancelar", self)
        btn_cancel.clicked.connect(self.reject)
        btn_save = QPushButton("Guardar configuración", self)
        btn_save.setObjectName("PrimaryBtn")
        btn_save.clicked.connect(self._save_and_accept)
        btn_row.addWidget(btn_cancel)
        btn_row.addWidget(btn_save)
        root.addLayout(btn_row)

    def _apply_theme(self) -> None:
        self.setStyleSheet(
            """
            QDialog {
                background-color: #0F172A;
                color: #F1F5F9;
                font-family: "Segoe UI";
                font-size: 12px;
            }
            QGroupBox {
                border: 1px solid #334155;
                border-radius: 10px;
                margin-top: 10px;
                padding: 12px 10px 10px 10px;
                font-weight: 600;
                color: #38BDF8;
            }
            QGroupBox::title {
                subcontrol-origin: margin;
                left: 12px;
                padding: 0 6px;
            }
            QLabel, QCheckBox { color: #E2E8F0; }
            QCheckBox { spacing: 8px; padding: 2px 0; }
            QLineEdit, QComboBox {
                background-color: #1E293B;
                border: 1px solid #334155;
                border-radius: 6px;
                padding: 5px 10px;
                min-height: 24px;
                color: #F8FAFC;
            }
            QPushButton {
                background-color: #1E293B;
                border: 1px solid #334155;
                border-radius: 7px;
                color: #F8FAFC;
                padding: 5px 12px;
                min-height: 24px;
            }
            QPushButton:hover { border-color: #38BDF8; }
            QPushButton#PrimaryBtn {
                background-color: #0284C7;
                border-color: #38BDF8;
                font-weight: 600;
            }
            QPushButton#PrimaryBtn:hover { background-color: #0369A1; }
            QFrame#WarningBanner {
                background-color: rgba(245, 158, 11, 0.14);
                border: 1px solid rgba(245, 158, 11, 0.55);
                border-radius: 8px;
            }
            """
        )

    def _load_values(self) -> None:
        self._primary_recorder.set_spec(self._config.primary_hotkey)
        self._secondary_recorder.set_spec(self._config.secondary_hotkey)
        self._save_dir_edit.setText(str(self._config.resolved_save_dir()))
        self._quick_save_cb.setChecked(self._config.quick_save)
        idx = self._blur_mode_combo.findData(self._config.default_blur_mode)
        self._blur_mode_combo.setCurrentIndex(max(0, idx))
        rc_idx = self._redact_color_combo.findData(self._config.redact_color)
        self._redact_color_combo.setCurrentIndex(max(0, rc_idx))
        ocr_idx = self._ocr_lang_combo.findData(self._config.ocr_language)
        self._ocr_lang_combo.setCurrentIndex(max(0, ocr_idx))
        self._ocr_auto_copy_cb.setChecked(self._config.ocr_auto_copy)
        self._startup_cb.setChecked(is_startup_enabled())
        self._notif_cb.setChecked(self._config.show_notifications)

        hook_ok = self._hotkey_manager.is_running()
        if hook_ok:
            self._status_label.setText(
                "Estado del teclado global: <b style='color:#34D399'>Activo</b> — escucha en segundo plano sin conexión."
            )
        else:
            self._status_label.setText(
                "Estado del teclado global: <b style='color:#F87171'>Inactivo</b> — usa el icono de la bandeja o revisa permisos."
            )
        self._lightshot_banner.setVisible(is_lightshot_running())

    def _on_recording_state(self, recording: bool) -> None:
        self._hotkey_manager.set_paused(recording)

    def _browse_dir(self) -> None:
        chosen = QFileDialog.getExistingDirectory(
            self,
            "Seleccionar carpeta de capturas",
            self._save_dir_edit.text() or str(Path.home()),
        )
        if chosen:
            self._save_dir_edit.setText(chosen)

    def _save_and_accept(self) -> None:
        primary = self._primary_recorder.spec().strip()
        if not primary:
            QMessageBox.warning(self, "CapturUltra", "Debes asignar al menos un atajo principal.")
            return

        secondary = self._secondary_recorder.spec().strip()
        if secondary == primary:
            secondary = ""

        self._config.primary_hotkey = primary
        self._config.secondary_hotkey = secondary
        self._config.save_dir = self._save_dir_edit.text().strip() or str(self._config.resolved_save_dir())
        self._config.quick_save = self._quick_save_cb.isChecked()
        chosen_mode = self._blur_mode_combo.currentData()
        if chosen_mode != self._config.default_blur_mode:
            self._config.blur_mode_user_set = True
        self._config.default_blur_mode = chosen_mode
        self._config.redact_color = self._redact_color_combo.currentData() or "black"
        if self._ocr_lang_combo.currentData():
            self._config.ocr_language = self._ocr_lang_combo.currentData()
        self._config.ocr_auto_copy = self._ocr_auto_copy_cb.isChecked()
        self._config.show_notifications = self._notif_cb.isChecked()
        self._config.save()

        try:
            set_startup_enabled(self._startup_cb.isChecked())
        except OSError as exc:
            QMessageBox.warning(self, "Inicio con Windows", f"No se pudo actualizar el Registro:\n{exc}")

        self._hotkey_manager.set_paused(False)
        self._hotkey_manager.set_hotkeys(self._config.active_hotkeys())
        self.settings_applied.emit()
        self.accept()

    def closeEvent(self, event) -> None:
        self._hotkey_manager.set_paused(False)
        super().closeEvent(event)

    def reject(self) -> None:
        self._hotkey_manager.set_paused(False)
        super().reject()
