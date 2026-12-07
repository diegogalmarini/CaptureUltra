"""Ventana de resultados de transcripción OCR local con idioma identificado."""

from __future__ import annotations

from datetime import datetime
from pathlib import Path

from PIL import Image
from PySide6.QtCore import Qt, QTimer
from PySide6.QtWidgets import (
    QComboBox,
    QDialog,
    QFileDialog,
    QHBoxLayout,
    QLabel,
    QPlainTextEdit,
    QPushButton,
    QVBoxLayout,
    QWidget,
)

from capturultra.config import AppConfig
from capturultra.icons import create_app_icon, create_tool_icon
from capturultra.ocr import get_available_ocr_languages, transcribe_image_with_language


class TranscriptionDialog(QDialog):
    """Muestra el texto transcrito de una captura, su idioma detectado y permite copiar/guardar."""

    def __init__(
        self,
        config: AppConfig,
        source_image: Image.Image | None = None,
        initial_text: str = "",
        auto_copied: bool = False,
        detected_language: str = "",
        auto_detected: bool = False,
        parent: QWidget | None = None,
    ) -> None:
        super().__init__(parent)
        self._config = config
        self._source_image = source_image

        self.setWindowTitle("Texto transcrito (OCR local) — CapturUltra")
        self.setWindowIcon(create_app_icon(64))
        self.setMinimumSize(700, 430)

        self._build_ui()
        self._apply_theme()
        self._populate_languages()
        self.set_result(
            initial_text,
            copied=auto_copied,
            detected_language=detected_language,
            auto_detected=auto_detected,
        )

    def _build_ui(self) -> None:
        root = QVBoxLayout(self)
        root.setContentsMargins(16, 16, 16, 16)
        root.setSpacing(10)

        # Cabecera: estado + selector OCR + botón Re-transcribir
        top_row = QHBoxLayout()
        self._status_badge = QLabel(self)
        self._status_badge.setObjectName("StatusBadge")
        top_row.addWidget(self._status_badge)

        top_row.addStretch(1)

        lang_lbl = QLabel("OCR:", self)
        self._lang_combo = QComboBox(self)
        self._lang_combo.setMinimumWidth(195)
        self._btn_retry = QPushButton("Re-transcribir", self)
        self._btn_retry.setCursor(Qt.CursorShape.PointingHandCursor)
        self._btn_retry.clicked.connect(self._retranscribe)
        self._btn_retry.setEnabled(self._source_image is not None)

        top_row.addWidget(lang_lbl)
        top_row.addWidget(self._lang_combo)
        top_row.addWidget(self._btn_retry)
        root.addLayout(top_row)

        # Área de texto editable
        self._editor = QPlainTextEdit(self)
        self._editor.setPlaceholderText("No se detectó texto legible en el área seleccionada.")
        self._editor.textChanged.connect(self._update_counts)
        root.addWidget(self._editor, 1)

        # Pie: idioma detectado + conteo y botones de acción
        bottom_row = QHBoxLayout()
        self._lang_detected_badge = QLabel(self)
        self._lang_detected_badge.setObjectName("LangBadge")
        bottom_row.addWidget(self._lang_detected_badge)

        self._count_label = QLabel(self)
        self._count_label.setStyleSheet("color: #94A3B8; font-size: 11px;")
        bottom_row.addWidget(self._count_label, 1)

        self._btn_save_txt = QPushButton(" Guardar .txt", self)
        self._btn_save_txt.setIcon(create_tool_icon("save", "#E2E8F0"))
        self._btn_save_txt.setCursor(Qt.CursorShape.PointingHandCursor)
        self._btn_save_txt.clicked.connect(self._save_txt)

        self._btn_copy = QPushButton(" Copiar texto", self)
        self._btn_copy.setObjectName("PrimaryBtn")
        self._btn_copy.setIcon(create_tool_icon("copy", "#FFFFFF"))
        self._btn_copy.setCursor(Qt.CursorShape.PointingHandCursor)
        self._btn_copy.clicked.connect(self._copy_text)

        self._btn_close = QPushButton("Cerrar", self)
        self._btn_close.setCursor(Qt.CursorShape.PointingHandCursor)
        self._btn_close.clicked.connect(self.accept)

        bottom_row.addWidget(self._btn_save_txt)
        bottom_row.addWidget(self._btn_copy)
        bottom_row.addWidget(self._btn_close)
        root.addLayout(bottom_row)

    def _apply_theme(self) -> None:
        self.setStyleSheet(
            """
            QDialog {
                background-color: #0F172A;
                color: #F1F5F9;
                font-family: "Segoe UI";
                font-size: 12px;
            }
            QLabel { color: #E2E8F0; }
            QLabel#StatusBadge {
                background-color: rgba(109, 40, 217, 0.22);
                border: 1px solid rgba(167, 139, 250, 0.55);
                border-radius: 7px;
                color: #EDE9FE;
                padding: 5px 10px;
                font-weight: 600;
            }
            QLabel#LangBadge {
                background-color: rgba(2, 132, 199, 0.20);
                border: 1px solid rgba(56, 189, 248, 0.55);
                border-radius: 7px;
                color: #BAE6FD;
                padding: 5px 10px;
                font-weight: 600;
            }
            QPlainTextEdit {
                background-color: #1E293B;
                border: 1px solid #334155;
                border-radius: 10px;
                padding: 10px;
                color: #F8FAFC;
                font-family: "Segoe UI", "Consolas";
                font-size: 13px;
                selection-background-color: #6D28D9;
            }
            QComboBox {
                background-color: #1E293B;
                border: 1px solid #334155;
                border-radius: 6px;
                padding: 5px 10px;
                min-height: 22px;
                color: #F8FAFC;
            }
            QPushButton {
                background-color: #1E293B;
                border: 1px solid #334155;
                border-radius: 7px;
                color: #F8FAFC;
                padding: 6px 12px;
                min-height: 22px;
                font-weight: 600;
            }
            QPushButton:hover { border-color: #A78BFA; }
            QPushButton#PrimaryBtn {
                background-color: #6D28D9;
                border-color: #A78BFA;
                color: #FFFFFF;
            }
            QPushButton#PrimaryBtn:hover { background-color: #5B21B6; }
            """
        )

    def _populate_languages(self) -> None:
        self._lang_combo.clear()
        self._lang_combo.addItem("Automático (detectar)", "auto")
        for tag, name in get_available_ocr_languages():
            self._lang_combo.addItem(f"{name} ({tag})", tag)
        idx = self._lang_combo.findData(self._config.ocr_language)
        self._lang_combo.setCurrentIndex(idx if idx >= 0 else 0)

    def set_result(
        self,
        text: str,
        copied: bool = False,
        detected_language: str = "",
        auto_detected: bool = False,
    ) -> None:
        clean = text.strip()
        self._editor.setPlainText(clean)
        if not clean:
            self._status_badge.setText("Sin texto detectado")
            self._lang_detected_badge.hide()
        else:
            self._status_badge.setText("Copiado al portapapeles" if copied else "Texto reconocido")
            if detected_language:
                prefix = "Detectado" if auto_detected else "Idioma"
                self._lang_detected_badge.setText(f"{prefix}: {detected_language}")
                self._lang_detected_badge.show()
            else:
                self._lang_detected_badge.hide()
        self._update_counts()

    def _update_counts(self) -> None:
        txt = self._editor.toPlainText().strip()
        if not txt:
            self._count_label.setText("0 palabras · 0 caracteres")
            return
        words = len(txt.split())
        self._count_label.setText(f"{words} palabras · {len(txt)} caracteres")

    def _copy_text(self) -> None:
        from PySide6.QtWidgets import QApplication

        txt = self._editor.toPlainText()
        cb = QApplication.clipboard()
        if cb is not None:
            cb.setText(txt)
        self._btn_copy.setText(" ¡Copiado!")
        QTimer.singleShot(1400, lambda: self._btn_copy.setText(" Copiar texto"))

    def _save_txt(self) -> None:
        save_dir = self._config.resolved_save_dir()
        save_dir.mkdir(parents=True, exist_ok=True)
        default_path = save_dir / f"Transcripcion_{datetime.now().strftime('%Y-%m-%d_%H-%M-%S')}.txt"
        chosen, _ = QFileDialog.getSaveFileName(
            self,
            "Guardar texto transcrito",
            str(default_path),
            "Texto plano (*.txt)",
        )
        if chosen:
            Path(chosen).write_text(self._editor.toPlainText(), encoding="utf-8")

    def _retranscribe(self) -> None:
        if self._source_image is None:
            return
        tag = self._lang_combo.currentData() or self._config.ocr_language
        self._config.ocr_language = tag
        self._config.save()
        res = transcribe_image_with_language(self._source_image, language_tag=tag)
        copied = False
        if res.text and self._config.ocr_auto_copy:
            from PySide6.QtWidgets import QApplication

            cb = QApplication.clipboard()
            if cb is not None:
                cb.setText(res.text)
                copied = True
        self.set_result(
            res.text,
            copied=copied,
            detected_language=res.language_name,
            auto_detected=res.auto_detected,
        )
