import Foundation

enum I18n {
    static let supportedCodes = ["en", "es", "it", "fr", "de", "pt"]
    static private(set) var currentLang: String = detectSystemLang()

    private static let dict: [String: [String: String]] = [
        "en": [
            "lang_auto_system": "Auto (System)",
            "tray_tip": "CaptureUltra v%@ - Cmd+Shift+6 to capture",
            "menu_new_capture": "New capture (Cmd+Shift+6)",
            "menu_ocr": "Transcribe text - OCR (O)",
            "menu_open_folder": "Open captures folder",
            "menu_permissions": "Screen Recording permission...",
            "menu_language": "Language",
            "menu_support": "Support CaptureUltra",
            "menu_quit": "Quit",
            "perm_title": "CaptureUltra needs Screen Recording permission",
            "perm_body": "Go to System Settings -> Privacy & Security -> Screen Recording, enable CaptureUltra, and try again.",
            "perm_ok": "OK",

            "tip_select": "Move / Select (V)",
            "tip_freehand": "Pen (P)",
            "tip_line": "Line (L) · Shift: 45°",
            "tip_arrow": "Arrow (A) · Shift: 45°",
            "tip_rect": "Rectangle (R)",
            "tip_blur": "Hide private data (B) · Right-click: Gauss → Pixel → Redact",
            "blur_redact": "Solid redact (irreversible)",
            "tip_text": "Text (T)",
            "tip_color": "Color & blur mode",
            "tip_undo": "Undo (Cmd+Z)",
            "tip_ocr": "Transcribe selection (O) · Right-click: pick sub-region",
            "tip_copy": "Copy to clipboard (Cmd+C / Return)",
            "tip_save": "Save PNG (Cmd+S)",
            "tip_close": "Cancel (Esc)",

            "banner_ocr_start": "OCR mode: drag over the text you want to transcribe · Esc: cancel",
            "banner_drag_hint": "Drag to select · Double-click: full screen · Esc: cancel",
            "banner_ocr_sub": "OCR mode: drag over the text you want to transcribe · Esc: back",
            "file_prefix_capture": "Capture_",
            "dlg_save_png_title": "Save PNG capture",

            "ocr_win_title": "Transcribed text (local OCR) - CaptureUltra",
            "ocr_auto_short": "Auto (detect)",
            "btn_retranscribe": "Re-transcribe",
            "btn_new_ocr_zone": "New OCR zone",
            "btn_save_txt": "Save .txt",
            "btn_copy_text": "Copy text",
            "btn_copy_sel": "Copy selection",
            "btn_copied": "Copied!",
            "btn_close": "Close",
            "ocr_no_text": " No text detected ",
            "ocr_copied_badge": " Copied to clipboard ",
            "ocr_done_badge": " Text recognized ",
            "ocr_detected": "Detected",
            "ocr_language": "Language",
            "ocr_counts": "%d words · %d chars",
            "dlg_save_txt_title": "Save transcribed text",
            "file_prefix_transcript": "Transcript_"
        ],
        "es": [
            "lang_auto_system": "Automático (sistema)",
            "tray_tip": "CaptureUltra v%@ · Cmd+Shift+6 para capturar",
            "menu_new_capture": "Nueva captura (Cmd+Shift+6)",
            "menu_ocr": "Transcribir texto - OCR (O)",
            "menu_open_folder": "Abrir carpeta de capturas",
            "menu_permissions": "Permiso de Grabación de Pantalla...",
            "menu_language": "Idioma",
            "menu_support": "Apoyar a CaptureUltra",
            "menu_quit": "Salir",
            "perm_title": "CaptureUltra necesita permiso de Grabación de Pantalla",
            "perm_body": "Ve a Ajustes del Sistema -> Privacidad y seguridad -> Grabación de pantalla, activa CaptureUltra y vuelve a intentarlo.",
            "perm_ok": "Entendido",

            "tip_select": "Mover / Seleccionar (V)",
            "tip_freehand": "Lápiz (P)",
            "tip_line": "Línea (L) · Shift: 45°",
            "tip_arrow": "Flecha (A) · Shift: 45°",
            "tip_rect": "Rectángulo (R)",
            "tip_blur": "Ocultar datos privados (B) · Clic derecho: Gauss → Pixel → Tapado",
            "blur_redact": "Tapado sólido (irreversible)",
            "tip_text": "Texto (T)",
            "tip_color": "Color y modo de difuminado",
            "tip_undo": "Deshacer (Cmd+Z)",
            "tip_ocr": "Transcribir selección (O) · Clic derecho: elegir solo una parte",
            "tip_copy": "Copiar al portapapeles (Cmd+C / Intro)",
            "tip_save": "Guardar PNG (Cmd+S)",
            "tip_close": "Cancelar (Esc)",

            "banner_ocr_start": "Modo OCR: arrastra solo el texto que quieres transcribir · Esc: cancelar",
            "banner_drag_hint": "Arrastra para seleccionar · Doble clic: pantalla completa · Esc: cancelar",
            "banner_ocr_sub": "Modo OCR: arrastra solo el texto que quieres transcribir · Esc: volver",
            "file_prefix_capture": "Captura_",
            "dlg_save_png_title": "Guardar captura PNG",

            "ocr_win_title": "Texto transcrito (OCR local) - CaptureUltra",
            "ocr_auto_short": "Automático (detectar)",
            "btn_retranscribe": "Re-transcribir",
            "btn_new_ocr_zone": "Otra zona OCR",
            "btn_save_txt": "Guardar .txt",
            "btn_copy_text": "Copiar texto",
            "btn_copy_sel": "Copiar selección",
            "btn_copied": "¡Copiado!",
            "btn_close": "Cerrar",
            "ocr_no_text": " Sin texto detectado ",
            "ocr_copied_badge": " Copiado al portapapeles ",
            "ocr_done_badge": " Texto reconocido ",
            "ocr_detected": "Detectado",
            "ocr_language": "Idioma",
            "ocr_counts": "%d palabras · %d car.",
            "dlg_save_txt_title": "Guardar texto transcrito",
            "file_prefix_transcript": "Transcripcion_"
        ],
        "it": [
            "lang_auto_system": "Automatico (sistema)",
            "tray_tip": "CaptureUltra v%@ · Cmd+Shift+6 per catturare",
            "menu_new_capture": "Nuova cattura (Cmd+Shift+6)",
            "menu_ocr": "Trascrivi testo - OCR (O)",
            "menu_open_folder": "Apri cartella catture",
            "menu_permissions": "Permesso Registrazione schermo...",
            "menu_language": "Lingua",
            "menu_support": "Supporta CaptureUltra",
            "menu_quit": "Esci",
            "perm_title": "CaptureUltra richiede il permesso di Registrazione schermo",
            "perm_body": "Vai su Impostazioni di Sistema -> Privacy e sicurezza -> Registrazione schermo, abilita CaptureUltra e riprova.",
            "perm_ok": "Ho capito",

            "tip_select": "Sposta / Seleziona (V)",
            "tip_freehand": "Matita (P)",
            "tip_line": "Linea (L) · Shift: 45°",
            "tip_arrow": "Freccia (A) · Shift: 45°",
            "tip_rect": "Rettangolo (R)",
            "tip_blur": "Nascondi dati privati (B) · Tasto destro: Gauss → Pixel → Copertura",
            "blur_redact": "Copertura piena (irreversibile)",
            "tip_text": "Testo (T)",
            "tip_color": "Colore e modalità sfocatura",
            "tip_undo": "Annulla (Cmd+Z)",
            "tip_ocr": "Trascrivi selezione (O) · Tasto destro: scegli una zona",
            "tip_copy": "Copia negli appunti (Cmd+C / Invio)",
            "tip_save": "Salva PNG (Cmd+S)",
            "tip_close": "Annulla (Esc)",

            "banner_ocr_start": "Modalità OCR: trascina solo sul testo da trascrivere · Esc: annulla",
            "banner_drag_hint": "Trascina per selezionare · Doppio clic: schermo intero · Esc: annulla",
            "banner_ocr_sub": "Modalità OCR: trascina solo sul testo da trascrivere · Esc: indietro",
            "file_prefix_capture": "Cattura_",
            "dlg_save_png_title": "Salva cattura PNG",

            "ocr_win_title": "Testo trascritto (OCR locale) - CaptureUltra",
            "ocr_auto_short": "Automatico (rileva)",
            "btn_retranscribe": "Ritrascrivi",
            "btn_new_ocr_zone": "Altra zona OCR",
            "btn_save_txt": "Salva .txt",
            "btn_copy_text": "Copia testo",
            "btn_copy_sel": "Copia selezione",
            "btn_copied": "Copiato!",
            "btn_close": "Chiudi",
            "ocr_no_text": " Nessun testo rilevato ",
            "ocr_copied_badge": " Copiato negli appunti ",
            "ocr_done_badge": " Testo riconosciuto ",
            "ocr_detected": "Rilevato",
            "ocr_language": "Lingua",
            "ocr_counts": "%d parole · %d car.",
            "dlg_save_txt_title": "Salva testo trascritto",
            "file_prefix_transcript": "Trascrizione_"
        ],
        "fr": [
            "lang_auto_system": "Automatique (système)",
            "tray_tip": "CaptureUltra v%@ · Cmd+Shift+6 pour capturer",
            "menu_new_capture": "Nouvelle capture (Cmd+Shift+6)",
            "menu_ocr": "Transcrire le texte - OCR (O)",
            "menu_open_folder": "Ouvrir le dossier de captures",
            "menu_permissions": "Autorisation Enregistrement de l'écran...",
            "menu_language": "Langue",
            "menu_support": "Soutenir CaptureUltra",
            "menu_quit": "Quitter",
            "perm_title": "CaptureUltra nécessite l'autorisation d'enregistrement d'écran",
            "perm_body": "Allez dans Réglages Système -> Confidentialité et sécurité -> Enregistrement de l'écran, activez CaptureUltra puis réessayez.",
            "perm_ok": "Compris",

            "tip_select": "Déplacer / Sélectionner (V)",
            "tip_freehand": "Crayon (P)",
            "tip_line": "Ligne (L) · Maj : 45°",
            "tip_arrow": "Flèche (A) · Maj : 45°",
            "tip_rect": "Rectangle (R)",
            "tip_blur": "Masquer les données privées (B) · Clic droit : Gauss → Pixel → Masqué",
            "blur_redact": "Masquage plein (irréversible)",
            "tip_text": "Texte (T)",
            "tip_color": "Couleur et mode de floutage",
            "tip_undo": "Annuler (Cmd+Z)",
            "tip_ocr": "Transcrire la sélection (O) · Clic droit : sous-zone",
            "tip_copy": "Copier dans le presse-papiers (Cmd+C / Entrée)",
            "tip_save": "Enregistrer PNG (Cmd+S)",
            "tip_close": "Annuler (Échap)",

            "banner_ocr_start": "Mode OCR : sélectionnez uniquement le texte à transcrire · Échap : annuler",
            "banner_drag_hint": "Glissez pour sélectionner · Double-clic : plein écran · Échap : annuler",
            "banner_ocr_sub": "Mode OCR : sélectionnez uniquement le texte à transcrire · Échap : retour",
            "file_prefix_capture": "Capture_",
            "dlg_save_png_title": "Enregistrer la capture PNG",

            "ocr_win_title": "Texte transcrit (OCR local) - CaptureUltra",
            "ocr_auto_short": "Auto (détecter)",
            "btn_retranscribe": "Réanalyser",
            "btn_new_ocr_zone": "Autre zone OCR",
            "btn_save_txt": "Enregistrer .txt",
            "btn_copy_text": "Copier le texte",
            "btn_copy_sel": "Copier sélection",
            "btn_copied": "Copié !",
            "btn_close": "Fermer",
            "ocr_no_text": " Aucun texte détecté ",
            "ocr_copied_badge": " Copié dans le presse-papiers ",
            "ocr_done_badge": " Texte reconnu ",
            "ocr_detected": "Détecté",
            "ocr_language": "Langue",
            "ocr_counts": "%d mots · %d car.",
            "dlg_save_txt_title": "Enregistrer le texte transcrit",
            "file_prefix_transcript": "Transcription_"
        ],
        "de": [
            "lang_auto_system": "Automatisch (System)",
            "tray_tip": "CaptureUltra v%@ · Cmd+Shift+6 für Aufnahme",
            "menu_new_capture": "Neue Aufnahme (Cmd+Shift+6)",
            "menu_ocr": "Text erkennen - OCR (O)",
            "menu_open_folder": "Aufnahmeordner öffnen",
            "menu_permissions": "Berechtigung Bildschirmaufnahme...",
            "menu_language": "Sprache",
            "menu_support": "CaptureUltra unterstützen",
            "menu_quit": "Beenden",
            "perm_title": "CaptureUltra benötigt die Berechtigung Bildschirmaufnahme",
            "perm_body": "Öffne Systemeinstellungen -> Datenschutz & Sicherheit -> Bildschirmaufnahme, aktiviere CaptureUltra und versuche es erneut.",
            "perm_ok": "Verstanden",

            "tip_select": "Verschieben / Auswählen (V)",
            "tip_freehand": "Stift (P)",
            "tip_line": "Linie (L) · Shift: 45°",
            "tip_arrow": "Pfeil (A) · Shift: 45°",
            "tip_rect": "Rechteck (R)",
            "tip_blur": "Daten unkenntlich machen (B) · Rechtsklick: Gauß → Pixel → Schwärzen",
            "blur_redact": "Schwärzen (unumkehrbar)",
            "tip_text": "Text (T)",
            "tip_color": "Farbe & Unschärfe-Modus",
            "tip_undo": "Rückgängig (Cmd+Z)",
            "tip_ocr": "Auswahl per OCR lesen (O) · Rechtsklick: Teilbereich",
            "tip_copy": "In Zwischenablage kopieren (Cmd+C / Eingabe)",
            "tip_save": "PNG speichern (Cmd+S)",
            "tip_close": "Abbrechen (Esc)",

            "banner_ocr_start": "OCR-Modus: Bereich mit Text aufziehen · Esc: abbrechen",
            "banner_drag_hint": "Ziehen zum Auswählen · Doppelklick: Vollbild · Esc: abbrechen",
            "banner_ocr_sub": "OCR-Modus: Bereich mit Text aufziehen · Esc: zurück",
            "file_prefix_capture": "Aufnahme_",
            "dlg_save_png_title": "PNG-Aufnahme speichern",

            "ocr_win_title": "Erkannter Text (lokales OCR) - CaptureUltra",
            "ocr_auto_short": "Auto (erkennen)",
            "btn_retranscribe": "Neu erkennen",
            "btn_new_ocr_zone": "Neuer OCR-Bereich",
            "btn_save_txt": ".txt speichern",
            "btn_copy_text": "Text kopieren",
            "btn_copy_sel": "Auswahl kopieren",
            "btn_copied": "Kopiert!",
            "btn_close": "Schließen",
            "ocr_no_text": " Kein Text erkannt ",
            "ocr_copied_badge": " In Zwischenablage kopiert ",
            "ocr_done_badge": " Text erkannt ",
            "ocr_detected": "Erkannt",
            "ocr_language": "Sprache",
            "ocr_counts": "%d Wörter · %d Zeichen",
            "dlg_save_txt_title": "Erkannten Text speichern",
            "file_prefix_transcript": "Transkript_"
        ],
        "pt": [
            "lang_auto_system": "Automático (sistema)",
            "tray_tip": "CaptureUltra v%@ · Cmd+Shift+6 para capturar",
            "menu_new_capture": "Nova captura (Cmd+Shift+6)",
            "menu_ocr": "Transcrever texto - OCR (O)",
            "menu_open_folder": "Abrir pasta de capturas",
            "menu_permissions": "Permissão de Gravação de Tela...",
            "menu_language": "Idioma",
            "menu_support": "Apoiar o CaptureUltra",
            "menu_quit": "Sair",
            "perm_title": "O CaptureUltra precisa de permissão de Gravação de Tela",
            "perm_body": "Acesse Ajustes do Sistema -> Privacidade e Segurança -> Gravação de Tela, ative o CaptureUltra e tente novamente.",
            "perm_ok": "Entendi",

            "tip_select": "Mover / Selecionar (V)",
            "tip_freehand": "Lápis (P)",
            "tip_line": "Linha (L) · Shift: 45°",
            "tip_arrow": "Seta (A) · Shift: 45°",
            "tip_rect": "Retângulo (R)",
            "tip_blur": "Ocultar dados privados (B) · Clique direito: Gauss → Pixel → Tarja",
            "blur_redact": "Tarja sólida (irreversível)",
            "tip_text": "Texto (T)",
            "tip_color": "Cor e modo de desfoque",
            "tip_undo": "Desfazer (Cmd+Z)",
            "tip_ocr": "Transcrever seleção (O) · Clique direito: escolher trecho",
            "tip_copy": "Copiar para a área de transferência (Cmd+C / Enter)",
            "tip_save": "Salvar PNG (Cmd+S)",
            "tip_close": "Cancelar (Esc)",

            "banner_ocr_start": "Modo OCR: arraste apenas sobre o texto para transcrever · Esc: cancelar",
            "banner_drag_hint": "Arraste para selecionar · Duplo clique: tela inteira · Esc: cancelar",
            "banner_ocr_sub": "Modo OCR: arraste apenas sobre o texto para transcrever · Esc: voltar",
            "file_prefix_capture": "Captura_",
            "dlg_save_png_title": "Salvar captura PNG",

            "ocr_win_title": "Texto transcrito (OCR local) - CaptureUltra",
            "ocr_auto_short": "Automático (detectar)",
            "btn_retranscribe": "Retranscrever",
            "btn_new_ocr_zone": "Outra zona OCR",
            "btn_save_txt": "Salvar .txt",
            "btn_copy_text": "Copiar texto",
            "btn_copy_sel": "Copiar seleção",
            "btn_copied": "Copiado!",
            "btn_close": "Fechar",
            "ocr_no_text": " Nenhum texto detectado ",
            "ocr_copied_badge": " Copiado para a área de transferência ",
            "ocr_done_badge": " Texto reconhecido ",
            "ocr_detected": "Detectado",
            "ocr_language": "Idioma",
            "ocr_counts": "%d palavras · %d car.",
            "dlg_save_txt_title": "Salvar texto transcrito",
            "file_prefix_transcript": "Transcricao_"
        ]
    ]

    static func detectSystemLang() -> String {
        for pref in Locale.preferredLanguages {
            let low = pref.lowercased()
            let two = String(low.prefix(2))
            if supportedCodes.contains(two) {
                return two
            }
        }
        return "en"
    }

    static func normalizeCode(_ code: String?) -> String {
        guard let raw = code?.trimmingCharacters(in: .whitespacesAndNewlines).lowercased(), !raw.isEmpty else {
            return "auto"
        }
        if raw == "auto" { return "auto" }
        let two = String(raw.prefix(2))
        return supportedCodes.contains(two) ? two : "en"
    }

    static func setLanguage(_ code: String?) {
        let norm = normalizeCode(code)
        currentLang = (norm == "auto") ? detectSystemLang() : norm
    }

    static func t(_ key: String) -> String {
        if let val = dict[currentLang]?[key] { return val }
        if let fallback = dict["en"]?[key] { return fallback }
        return key
    }

    static func tf(_ key: String, _ args: CVarArg...) -> String {
        return String(format: t(key), arguments: args)
    }
}
