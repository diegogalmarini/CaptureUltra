using System;
using System.Collections.Generic;
using System.Globalization;

namespace CapturUltra
{
    public static class I18n
    {
        public static readonly string[] SupportedCodes = new string[] { "en", "es", "it", "fr", "de", "pt" };

        private static readonly Dictionary<string, Dictionary<string, string>> Dict =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        private static string _currentLang = "en";

        public static string CurrentLang
        {
            get { return _currentLang; }
        }

        static I18n()
        {
            Register("en", new Dictionary<string, string>
            {
                {"lang_auto_system", "Auto (System)"},
                {"tray_ready", "Ready in background. Press {0} to capture."},
                {"tray_tip", "CaptureUltra v{0} - Press {1}"},
                {"menu_new_capture", "New capture ({0})"},
                {"menu_ocr", "Transcribe text (OCR)"},
                {"menu_open_folder", "Open captures folder"},
                {"menu_settings", "Settings & hotkeys..."},
                {"menu_startup", "Start with Windows"},
                {"menu_support", "Support CaptureUltra"},
                {"menu_quit", "Quit"},
                {"notif_copied", "Capture copied to clipboard ({0})."},
                {"notif_saved", "PNG saved to:\n{0}"},
                {"notif_ocr_copied", "Text ({0}) copied to clipboard."},
                {"notif_ocr_done", "Text ({0}) transcribed."},

                {"key_printscreen", "PrtSc"},
                {"key_printscreen_short", "PrtSc"},
                {"key_delete", "Del"},
                {"key_space", "Space"},
                {"key_pageup", "PgUp"},
                {"key_pagedown", "PgDn"},
                {"key_home", "Home"},
                {"key_end", "End"},
                {"key_unassigned", "Unassigned"},
                {"err_hotkey_hook", "Could not install global keyboard hook (Win32 error {0})."},

                {"settings_title", "Settings - CaptureUltra"},
                {"rec_press_now", "Press shortcut now... (Esc to cancel)"},
                {"rec_unassigned", "Unassigned (click to record)"},
                {"grp_hotkeys", "Global keyboard shortcuts"},
                {"lbl_primary_hk", "Primary hotkey:"},
                {"lbl_secondary_hk", "Alternate hotkey:"},
                {"btn_clear", "Clear"},
                {"lbl_quick_presets", "Quick presets:"},
                {"grp_general", "Saving, OCR & system (100% local)"},
                {"lbl_save_dir", "Default folder:"},
                {"btn_browse", "Browse..."},
                {"cb_quick_save", "Quick save without file dialog (in chosen folder)"},
                {"lbl_blur_mode", "Privacy mode:"},
                {"blur_gaussian", "Gaussian blur"},
                {"blur_pixelate", "Block pixelate"},
                {"lbl_ocr_lang", "OCR language:"},
                {"ocr_auto_detect", "Auto (detect language)"},
                {"lbl_app_lang", "App language:"},
                {"cb_ocr_auto_copy", "Automatically copy text after OCR"},
                {"cb_startup", "Launch CaptureUltra automatically at Windows startup"},
                {"cb_notifications", "Show tray notification when copying or saving PNG"},
                {"btn_cancel", "Cancel"},
                {"btn_save", "Save settings"},
                {"hk_none", "no hotkeys"},
                {"hk_status_active", "Global hotkey active: {0}"},
                {"hk_status_inactive", "Global hotkey status: Inactive - use tray icon or check permissions."},
                {"dlg_select_folder", "Choose captures folder"},
                {"err_primary_required", "You must assign at least a primary shortcut."},
                {"err_startup_failed", "Could not update Windows startup setting:\n{0}"},

                {"tip_select", "Move / Select (V)"},
                {"tip_freehand", "Pen (P)"},
                {"tip_line", "Line (L) · Shift: straight or 45°"},
                {"tip_arrow", "Arrow (A) · Shift: straight or 45°"},
                {"tip_rect", "Rectangle (R)"},
                {"tip_blur_mode", "Privacy: {0} (B) · Right-click cycles Gaussian → Pixelate → Redact"},
                {"blur_gauss_short", "Gaussian"},
                {"blur_pixel_short", "Pixelate"},
                {"blur_redact_short", "Redact"},
                {"tip_blur_pixel", "Pixelate (B) · solid blocks, the default"},
                {"tip_blur_redact", "Redact (B) · solid cover, safest for keys, tokens and emails"},
                {"tip_blur_gauss", "Gaussian blur (B) · soft, not for small text"},
                {"blur_redact", "Solid redact (irreversible)"},
                {"lbl_redact_color", "Redact color:"},
                {"redact_black", "Black"},
                {"redact_dark_gray", "Dark gray"},
                {"tip_text", "Text (T)"},
                {"tip_color", "Color & width (or mouse wheel)"},
                {"tip_undo", "Undo (Ctrl+Z)"},
                {"tip_ocr", "Transcribe selection (O) · Right-click: pick sub-region"},
                {"tip_copy", "Copy to clipboard (Ctrl+C)"},
                {"tip_save", "Save PNG (Ctrl+S)"},
                {"tip_close", "Cancel (Esc)"},

                {"banner_ocr_sub", "OCR mode: drag over the text you want to transcribe · Esc: back"},
                {"banner_ocr_start", "OCR mode: drag over the text you want to transcribe · Esc: cancel"},
                {"banner_drag_hint", "Drag to select · Double-click: full screen · Esc: cancel"},
                {"file_prefix_capture", "Capture_"},
                {"dlg_save_png_title", "Save PNG capture"},
                {"dlg_save_png_filter", "PNG Images (*.png)|*.png"},

                {"ocr_win_title", "Transcribed text (local OCR) - CaptureUltra"},
                {"ocr_auto_short", "Auto (detect)"},
                {"btn_retranscribe", "Re-transcribe"},
                {"btn_new_ocr_zone", "New OCR zone"},
                {"btn_save_txt", "Save .txt"},
                {"btn_copy_text", "Copy text"},
                {"btn_copy_sel", "Copy selection"},
                {"btn_copied", "Copied!"},
                {"btn_close", "Close"},
                {"ocr_no_text", "No text detected"},
                {"ocr_copied_badge", "Copied to clipboard"},
                {"ocr_done_badge", "Text recognized"},
                {"ocr_detected", "Detected"},
                {"ocr_language", "Language"},
                {"ocr_counts", "{0} words · {1} chars"},
                {"dlg_save_txt_title", "Save transcribed text"},
                {"dlg_save_txt_filter", "Plain text (*.txt)|*.txt"},
                {"file_prefix_transcript", "Transcript_"}
            });

            Register("es", new Dictionary<string, string>
            {
                {"lang_auto_system", "Automático (sistema)"},
                {"tray_ready", "Listo en segundo plano. Pulsa {0} para capturar."},
                {"tray_tip", "CaptureUltra v{0} - Pulsa {1}"},
                {"menu_new_capture", "Nueva captura ({0})"},
                {"menu_ocr", "Transcribir texto (OCR)"},
                {"menu_open_folder", "Abrir carpeta de capturas"},
                {"menu_settings", "Configuración y atajos..."},
                {"menu_startup", "Iniciar con Windows"},
                {"menu_support", "Apoyar a CaptureUltra"},
                {"menu_quit", "Salir"},
                {"notif_copied", "Captura copiada al portapapeles ({0})."},
                {"notif_saved", "PNG guardado en:\n{0}"},
                {"notif_ocr_copied", "Texto ({0}) copiado al portapapeles."},
                {"notif_ocr_done", "Texto ({0}) transcrito."},

                {"key_printscreen", "Imp Pant"},
                {"key_printscreen_short", "Imp Pant"},
                {"key_delete", "Supr"},
                {"key_space", "Espacio"},
                {"key_pageup", "Re Pág"},
                {"key_pagedown", "Av Pág"},
                {"key_home", "Inicio"},
                {"key_end", "Fin"},
                {"key_unassigned", "Sin asignar"},
                {"err_hotkey_hook", "No se pudo instalar el hook global de teclado (error Win32 {0})."},

                {"settings_title", "Configuración - CaptureUltra"},
                {"rec_press_now", "Pulsa tu atajo ahora... (Esc para cancelar)"},
                {"rec_unassigned", "Sin asignar (clic para grabar)"},
                {"grp_hotkeys", "Atajos de teclado globales"},
                {"lbl_primary_hk", "Atajo principal:"},
                {"lbl_secondary_hk", "Atajo alternativo:"},
                {"btn_clear", "Limpiar"},
                {"lbl_quick_presets", "Opciones rápidas:"},
                {"grp_general", "Guardado, OCR y sistema (100% local)"},
                {"lbl_save_dir", "Carpeta por defecto:"},
                {"btn_browse", "Elegir..."},
                {"cb_quick_save", "Guardado rápido sin diálogo de archivo (en la carpeta elegida)"},
                {"lbl_blur_mode", "Modo de privacidad:"},
                {"blur_gaussian", "Difuminado gaussiano"},
                {"blur_pixelate", "Pixelado por bloques"},
                {"lbl_ocr_lang", "Idioma OCR:"},
                {"ocr_auto_detect", "Automático (detectar idioma)"},
                {"lbl_app_lang", "Idioma de la app:"},
                {"cb_ocr_auto_copy", "Copiar automáticamente el texto al transcribir"},
                {"cb_startup", "Ejecutar CaptureUltra automáticamente al iniciar Windows"},
                {"cb_notifications", "Mostrar aviso en bandeja al copiar o guardar PNG"},
                {"btn_cancel", "Cancelar"},
                {"btn_save", "Guardar configuración"},
                {"hk_none", "sin atajos"},
                {"hk_status_active", "Teclado global activo: {0}"},
                {"hk_status_inactive", "Estado del teclado global: Inactivo - usa el icono de bandeja o revisa permisos."},
                {"dlg_select_folder", "Seleccionar carpeta de capturas"},
                {"err_primary_required", "Debes asignar al menos un atajo principal."},
                {"err_startup_failed", "No se pudo actualizar el inicio con Windows:\n{0}"},

                {"tip_select", "Mover / Seleccionar (V)"},
                {"tip_freehand", "Lápiz (P)"},
                {"tip_line", "Línea (L) · Shift: recta o 45°"},
                {"tip_arrow", "Flecha (A) · Shift: recta o 45°"},
                {"tip_rect", "Rectángulo (R)"},
                {"tip_blur_mode", "Privacidad: {0} (B) · Clic derecho: Gaussiano → Pixelado → Tapado"},
                {"blur_gauss_short", "Gaussiano"},
                {"blur_pixel_short", "Pixelado"},
                {"blur_redact_short", "Tapado"},
                {"tip_blur_pixel", "Pixelado (B) · bloques sólidos, el modo por defecto"},
                {"tip_blur_redact", "Tapado (B) · color sólido, lo más seguro para claves, tokens y correos"},
                {"tip_blur_gauss", "Desenfoque gaussiano (B) · suave, no sirve para texto pequeño"},
                {"blur_redact", "Tapado sólido (irreversible)"},
                {"lbl_redact_color", "Color del tapado:"},
                {"redact_black", "Negro"},
                {"redact_dark_gray", "Gris oscuro"},
                {"tip_text", "Texto (T)"},
                {"tip_color", "Color y grosor (o rueda del ratón)"},
                {"tip_undo", "Deshacer (Ctrl+Z)"},
                {"tip_ocr", "Transcribir selección (O) · Clic derecho: elegir solo una parte"},
                {"tip_copy", "Copiar al portapapeles (Ctrl+C)"},
                {"tip_save", "Guardar PNG (Ctrl+S)"},
                {"tip_close", "Cancelar (Esc)"},

                {"banner_ocr_sub", "Modo OCR: arrastra solo el texto que quieres transcribir · Esc: volver"},
                {"banner_ocr_start", "Modo OCR: arrastra solo el texto que quieres transcribir · Esc: cancelar"},
                {"banner_drag_hint", "Arrastra para seleccionar · Doble clic: pantalla completa · Esc: cancelar"},
                {"file_prefix_capture", "Captura_"},
                {"dlg_save_png_title", "Guardar captura PNG"},
                {"dlg_save_png_filter", "Imágenes PNG (*.png)|*.png"},

                {"ocr_win_title", "Texto transcrito (OCR local) - CaptureUltra"},
                {"ocr_auto_short", "Automático (detectar)"},
                {"btn_retranscribe", "Re-transcribir"},
                {"btn_new_ocr_zone", "Otra zona OCR"},
                {"btn_save_txt", "Guardar .txt"},
                {"btn_copy_text", "Copiar texto"},
                {"btn_copy_sel", "Copiar selección"},
                {"btn_copied", "¡Copiado!"},
                {"btn_close", "Cerrar"},
                {"ocr_no_text", "Sin texto detectado"},
                {"ocr_copied_badge", "Copiado al portapapeles"},
                {"ocr_done_badge", "Texto reconocido"},
                {"ocr_detected", "Detectado"},
                {"ocr_language", "Idioma"},
                {"ocr_counts", "{0} palabras · {1} car."},
                {"dlg_save_txt_title", "Guardar texto transcrito"},
                {"dlg_save_txt_filter", "Texto plano (*.txt)|*.txt"},
                {"file_prefix_transcript", "Transcripcion_"}
            });

            Register("it", new Dictionary<string, string>
            {
                {"lang_auto_system", "Automatico (sistema)"},
                {"tray_ready", "Pronto in background. Premi {0} per catturare."},
                {"tray_tip", "CaptureUltra v{0} - Premi {1}"},
                {"menu_new_capture", "Nuova cattura ({0})"},
                {"menu_ocr", "Trascrivi testo (OCR)"},
                {"menu_open_folder", "Apri cartella catture"},
                {"menu_settings", "Impostazioni e scorciatoie..."},
                {"menu_startup", "Avvia con Windows"},
                {"menu_support", "Supporta CaptureUltra"},
                {"menu_quit", "Esci"},
                {"notif_copied", "Cattura copiata negli appunti ({0})."},
                {"notif_saved", "PNG salvato in:\n{0}"},
                {"notif_ocr_copied", "Testo ({0}) copiato negli appunti."},
                {"notif_ocr_done", "Testo ({0}) trascritto."},

                {"key_printscreen", "Stamp"},
                {"key_printscreen_short", "Stamp"},
                {"key_delete", "Canc"},
                {"key_space", "Spazio"},
                {"key_pageup", "PagSu"},
                {"key_pagedown", "PagGiù"},
                {"key_home", "Inizio"},
                {"key_end", "Fine"},
                {"key_unassigned", "Non assegnato"},
                {"err_hotkey_hook", "Impossibile installare l'hook globale (errore Win32 {0})."},

                {"settings_title", "Impostazioni - CaptureUltra"},
                {"rec_press_now", "Premi la scorciatoia... (Esc per annullare)"},
                {"rec_unassigned", "Non assegnato (clic per registrare)"},
                {"grp_hotkeys", "Scorciatoie da tastiera globali"},
                {"lbl_primary_hk", "Tasto principale:"},
                {"lbl_secondary_hk", "Tasto alternativo:"},
                {"btn_clear", "Cancella"},
                {"lbl_quick_presets", "Opzioni rapide:"},
                {"grp_general", "Salvataggio, OCR e sistema (100% locale)"},
                {"lbl_save_dir", "Cartella predefinita:"},
                {"btn_browse", "Sfoglia..."},
                {"cb_quick_save", "Salvataggio rapido senza finestra di dialogo (nella cartella scelta)"},
                {"lbl_blur_mode", "Modalità privacy:"},
                {"blur_gaussian", "Sfocatura gaussiana"},
                {"blur_pixelate", "Pixelatura a blocchi"},
                {"lbl_ocr_lang", "Lingua OCR:"},
                {"ocr_auto_detect", "Automatico (rileva lingua)"},
                {"lbl_app_lang", "Lingua dell'app:"},
                {"cb_ocr_auto_copy", "Copia automaticamente il testo dopo OCR"},
                {"cb_startup", "Avvia CaptureUltra automaticamente con Windows"},
                {"cb_notifications", "Mostra avviso nella barra quando copi o salvi PNG"},
                {"btn_cancel", "Annulla"},
                {"btn_save", "Salva impostazioni"},
                {"hk_none", "nessuna scorciatoia"},
                {"hk_status_active", "Tasti rapidi globali attivi: {0}"},
                {"hk_status_inactive", "Stato tasti rapidi: Inattivo - usa l'icona nella barra o verifica i permessi."},
                {"dlg_select_folder", "Seleziona cartella catture"},
                {"err_primary_required", "Devi assegnare almeno una scorciatoia principale."},
                {"err_startup_failed", "Impossibile aggiornare l'avvio con Windows:\n{0}"},

                {"tip_select", "Sposta / Seleziona (V)"},
                {"tip_freehand", "Matita (P)"},
                {"tip_line", "Linea (L) · Shift: retta o 45°"},
                {"tip_arrow", "Freccia (A) · Shift: retta o 45°"},
                {"tip_rect", "Rettangolo (R)"},
                {"tip_blur_mode", "Privacy: {0} (B) · Tasto destro: Gaussiana → Pixel → Copertura"},
                {"blur_gauss_short", "Gaussiana"},
                {"blur_pixel_short", "Pixel"},
                {"blur_redact_short", "Copertura"},
                {"tip_blur_pixel", "Pixel (B) · blocchi pieni, la modalità predefinita"},
                {"tip_blur_redact", "Copertura (B) · colore pieno, il più sicuro per chiavi, token ed email"},
                {"tip_blur_gauss", "Sfocatura gaussiana (B) · morbida, non adatta al testo piccolo"},
                {"blur_redact", "Copertura piena (irreversibile)"},
                {"lbl_redact_color", "Colore copertura:"},
                {"redact_black", "Nero"},
                {"redact_dark_gray", "Grigio scuro"},
                {"tip_text", "Testo (T)"},
                {"tip_color", "Colore e spessore (o rotella del mouse)"},
                {"tip_undo", "Annulla (Ctrl+Z)"},
                {"tip_ocr", "Trascrivi selezione (O) · Tasto destro: scegli solo una zona"},
                {"tip_copy", "Copia negli appunti (Ctrl+C)"},
                {"tip_save", "Salva PNG (Ctrl+S)"},
                {"tip_close", "Annulla (Esc)"},

                {"banner_ocr_sub", "Modalità OCR: trascina solo sul testo da trascrivere · Esc: indietro"},
                {"banner_ocr_start", "Modalità OCR: trascina solo sul testo da trascrivere · Esc: annulla"},
                {"banner_drag_hint", "Trascina per selezionare · Doppio clic: schermo intero · Esc: annulla"},
                {"file_prefix_capture", "Cattura_"},
                {"dlg_save_png_title", "Salva cattura PNG"},
                {"dlg_save_png_filter", "Immagini PNG (*.png)|*.png"},

                {"ocr_win_title", "Testo trascritto (OCR locale) - CaptureUltra"},
                {"ocr_auto_short", "Automatico (rileva)"},
                {"btn_retranscribe", "Ritrascrivi"},
                {"btn_new_ocr_zone", "Altra zona OCR"},
                {"btn_save_txt", "Salva .txt"},
                {"btn_copy_text", "Copia testo"},
                {"btn_copy_sel", "Copia selezione"},
                {"btn_copied", "Copiato!"},
                {"btn_close", "Chiudi"},
                {"ocr_no_text", "Nessun testo rilevato"},
                {"ocr_copied_badge", "Copiato negli appunti"},
                {"ocr_done_badge", "Testo riconosciuto"},
                {"ocr_detected", "Rilevato"},
                {"ocr_language", "Lingua"},
                {"ocr_counts", "{0} parole · {1} car."},
                {"dlg_save_txt_title", "Salva testo trascritto"},
                {"dlg_save_txt_filter", "Testo semplice (*.txt)|*.txt"},
                {"file_prefix_transcript", "Trascrizione_"}
            });

            Register("fr", new Dictionary<string, string>
            {
                {"lang_auto_system", "Automatique (système)"},
                {"tray_ready", "Prêt en arrière-plan. Appuyez sur {0} pour capturer."},
                {"tray_tip", "CaptureUltra v{0} - Appuyez sur {1}"},
                {"menu_new_capture", "Nouvelle capture ({0})"},
                {"menu_ocr", "Transcrire le texte (OCR)"},
                {"menu_open_folder", "Ouvrir le dossier de captures"},
                {"menu_settings", "Paramètres et raccourcis..."},
                {"menu_startup", "Lancer avec Windows"},
                {"menu_support", "Soutenir CaptureUltra"},
                {"menu_quit", "Quitter"},
                {"notif_copied", "Capture copiée dans le presse-papiers ({0})."},
                {"notif_saved", "PNG enregistré dans :\n{0}"},
                {"notif_ocr_copied", "Texte ({0}) copié dans le presse-papiers."},
                {"notif_ocr_done", "Texte ({0}) transcrit."},

                {"key_printscreen", "Impr. écran"},
                {"key_printscreen_short", "Impr."},
                {"key_delete", "Suppr"},
                {"key_space", "Espace"},
                {"key_pageup", "PgPréc"},
                {"key_pagedown", "PgSuiv"},
                {"key_home", "Début"},
                {"key_end", "Fin"},
                {"key_unassigned", "Non assigné"},
                {"err_hotkey_hook", "Impossible d'installer le raccourci global (erreur Win32 {0})."},

                {"settings_title", "Paramètres - CaptureUltra"},
                {"rec_press_now", "Appuyez sur la touche... (Échap pour annuler)"},
                {"rec_unassigned", "Non assigné (cliquer pour définir)"},
                {"grp_hotkeys", "Raccourcis clavier globaux"},
                {"lbl_primary_hk", "Raccourci principal :"},
                {"lbl_secondary_hk", "Raccourci alternatif :"},
                {"btn_clear", "Effacer"},
                {"lbl_quick_presets", "Préréglages :"},
                {"grp_general", "Enregistrement, OCR et système (100% local)"},
                {"lbl_save_dir", "Dossier par défaut :"},
                {"btn_browse", "Parcourir..."},
                {"cb_quick_save", "Enregistrement rapide sans dialogue (dans le dossier choisi)"},
                {"lbl_blur_mode", "Mode confidentialité :"},
                {"blur_gaussian", "Flou gaussien"},
                {"blur_pixelate", "Pixellisation par blocs"},
                {"lbl_ocr_lang", "Langue OCR :"},
                {"ocr_auto_detect", "Automatique (détecter la langue)"},
                {"lbl_app_lang", "Langue de l'app :"},
                {"cb_ocr_auto_copy", "Copier automatiquement le texte après OCR"},
                {"cb_startup", "Lancer CaptureUltra automatiquement au démarrage de Windows"},
                {"cb_notifications", "Afficher une notification lors de la copie ou de l'enregistrement"},
                {"btn_cancel", "Annuler"},
                {"btn_save", "Enregistrer"},
                {"hk_none", "aucun raccourci"},
                {"hk_status_active", "Raccourci global actif : {0}"},
                {"hk_status_inactive", "Raccourci global inactif - utilisez l'icône ou vérifiez les droits."},
                {"dlg_select_folder", "Choisir le dossier des captures"},
                {"err_primary_required", "Vous devez définir au moins un raccourci principal."},
                {"err_startup_failed", "Impossible de mettre à jour le démarrage Windows :\n{0}"},

                {"tip_select", "Déplacer / Sélectionner (V)"},
                {"tip_freehand", "Crayon (P)"},
                {"tip_line", "Ligne (L) · Maj : droite ou 45°"},
                {"tip_arrow", "Flèche (A) · Maj : droite ou 45°"},
                {"tip_rect", "Rectangle (R)"},
                {"tip_blur_mode", "Confidentialité : {0} (B) · Clic droit : Gaussien → Pixellisé → Masqué"},
                {"blur_gauss_short", "Gaussien"},
                {"blur_pixel_short", "Pixellisé"},
                {"blur_redact_short", "Masqué"},
                {"tip_blur_pixel", "Pixellisé (B) · blocs pleins, le mode par défaut"},
                {"tip_blur_redact", "Masqué (B) · couleur pleine, le plus sûr pour clés, jetons et e-mails"},
                {"tip_blur_gauss", "Flou gaussien (B) · doux, pas pour le petit texte"},
                {"blur_redact", "Masquage plein (irréversible)"},
                {"lbl_redact_color", "Couleur du masque :"},
                {"redact_black", "Noir"},
                {"redact_dark_gray", "Gris foncé"},
                {"tip_text", "Texte (T)"},
                {"tip_color", "Couleur et épaisseur (ou molette)"},
                {"tip_undo", "Annuler (Ctrl+Z)"},
                {"tip_ocr", "Transcrire la sélection (O) · Clic droit : sous-zone"},
                {"tip_copy", "Copier dans le presse-papiers (Ctrl+C)"},
                {"tip_save", "Enregistrer PNG (Ctrl+S)"},
                {"tip_close", "Annuler (Échap)"},

                {"banner_ocr_sub", "Mode OCR : sélectionnez uniquement le texte à transcrire · Échap : retour"},
                {"banner_ocr_start", "Mode OCR : sélectionnez uniquement le texte à transcrire · Échap : annuler"},
                {"banner_drag_hint", "Glissez pour sélectionner · Double-clic : plein écran · Échap : annuler"},
                {"file_prefix_capture", "Capture_"},
                {"dlg_save_png_title", "Enregistrer la capture PNG"},
                {"dlg_save_png_filter", "Images PNG (*.png)|*.png"},

                {"ocr_win_title", "Texte transcrit (OCR local) - CaptureUltra"},
                {"ocr_auto_short", "Auto (détecter)"},
                {"btn_retranscribe", "Réanalyser"},
                {"btn_new_ocr_zone", "Autre zone OCR"},
                {"btn_save_txt", "Enregistrer .txt"},
                {"btn_copy_text", "Copier le texte"},
                {"btn_copy_sel", "Copier sélection"},
                {"btn_copied", "Copié !"},
                {"btn_close", "Fermer"},
                {"ocr_no_text", "Aucun texte détecté"},
                {"ocr_copied_badge", "Copié dans le presse-papiers"},
                {"ocr_done_badge", "Texte reconnu"},
                {"ocr_detected", "Détecté"},
                {"ocr_language", "Langue"},
                {"ocr_counts", "{0} mots · {1} car."},
                {"dlg_save_txt_title", "Enregistrer le texte transcrit"},
                {"dlg_save_txt_filter", "Texte brut (*.txt)|*.txt"},
                {"file_prefix_transcript", "Transcription_"}
            });

            Register("de", new Dictionary<string, string>
            {
                {"lang_auto_system", "Automatisch (System)"},
                {"tray_ready", "Bereit im Hintergrund. Drücke {0} für einen Screenshot."},
                {"tray_tip", "CaptureUltra v{0} - Drücke {1}"},
                {"menu_new_capture", "Neue Aufnahme ({0})"},
                {"menu_ocr", "Text erkennen (OCR)"},
                {"menu_open_folder", "Aufnahmeordner öffnen"},
                {"menu_settings", "Einstellungen & Kürzel..."},
                {"menu_startup", "Mit Windows starten"},
                {"menu_support", "CaptureUltra unterstützen"},
                {"menu_quit", "Beenden"},
                {"notif_copied", "Aufnahme in Zwischenablage kopiert ({0})."},
                {"notif_saved", "PNG gespeichert unter:\n{0}"},
                {"notif_ocr_copied", "Text ({0}) in Zwischenablage kopiert."},
                {"notif_ocr_done", "Text ({0}) erkannt."},

                {"key_printscreen", "Druck"},
                {"key_printscreen_short", "Druck"},
                {"key_delete", "Entf"},
                {"key_space", "Leertaste"},
                {"key_pageup", "BildAuf"},
                {"key_pagedown", "BildAb"},
                {"key_home", "Pos1"},
                {"key_end", "Ende"},
                {"key_unassigned", "Nicht belegt"},
                {"err_hotkey_hook", "Globaler Tastatur-Hook konnte nicht installiert werden (Win32-Fehler {0})."},

                {"settings_title", "Einstellungen - CaptureUltra"},
                {"rec_press_now", "Taste jetzt drücken... (Esc zum Abbrechen)"},
                {"rec_unassigned", "Nicht belegt (klicken zum Aufnehmen)"},
                {"grp_hotkeys", "Globale Tastenkürzel"},
                {"lbl_primary_hk", "Hauptkürzel:"},
                {"lbl_secondary_hk", "Zweitkürzel:"},
                {"btn_clear", "Leeren"},
                {"lbl_quick_presets", "Schnellwahl:"},
                {"grp_general", "Speichern, OCR & System (100% lokal)"},
                {"lbl_save_dir", "Standardordner:"},
                {"btn_browse", "Wählen..."},
                {"cb_quick_save", "Schnellspeichern ohne Dialog (im gewählten Ordner)"},
                {"lbl_blur_mode", "Datenschutz-Modus:"},
                {"blur_gaussian", "Gaußsche Unschärfe"},
                {"blur_pixelate", "Verpixeln"},
                {"lbl_ocr_lang", "OCR-Sprache:"},
                {"ocr_auto_detect", "Automatisch (Sprache erkennen)"},
                {"lbl_app_lang", "App-Sprache:"},
                {"cb_ocr_auto_copy", "Erkannten Text automatisch kopieren"},
                {"cb_startup", "CaptureUltra beim Windows-Start automatisch starten"},
                {"cb_notifications", "Tray-Hinweis beim Kopieren oder Speichern anzeigen"},
                {"btn_cancel", "Abbrechen"},
                {"btn_save", "Speichern"},
                {"hk_none", "keine Kürzel"},
                {"hk_status_active", "Globales Tastenkürzel aktiv: {0}"},
                {"hk_status_inactive", "Tastenkürzel inaktiv - Tray-Symbol nutzen oder Rechte prüfen."},
                {"dlg_select_folder", "Aufnahmeordner wählen"},
                {"err_primary_required", "Mindestens ein Hauptkürzel muss zugewiesen sein."},
                {"err_startup_failed", "Windows-Autostart konnte nicht aktualisiert werden:\n{0}"},

                {"tip_select", "Verschieben / Auswählen (V)"},
                {"tip_freehand", "Stift (P)"},
                {"tip_line", "Linie (L) · Shift: gerade oder 45°"},
                {"tip_arrow", "Pfeil (A) · Shift: gerade oder 45°"},
                {"tip_rect", "Rechteck (R)"},
                {"tip_blur_mode", "Datenschutz: {0} (B) · Rechtsklick: Gauß → Pixel → Schwärzen"},
                {"blur_gauss_short", "Gauß"},
                {"blur_pixel_short", "Pixel"},
                {"blur_redact_short", "Schwärzen"},
                {"tip_blur_pixel", "Pixel (B) · volle Blöcke, der Standardmodus"},
                {"tip_blur_redact", "Schwärzen (B) · volle Farbe, am sichersten für Schlüssel, Tokens und E-Mails"},
                {"tip_blur_gauss", "Gaußscher Weichzeichner (B) · weich, nicht für kleinen Text"},
                {"blur_redact", "Schwärzen (unumkehrbar)"},
                {"lbl_redact_color", "Farbe der Schwärzung:"},
                {"redact_black", "Schwarz"},
                {"redact_dark_gray", "Dunkelgrau"},
                {"tip_text", "Text (T)"},
                {"tip_color", "Farbe & Stärke (oder Mausrad)"},
                {"tip_undo", "Rückgängig (Strg+Z)"},
                {"tip_ocr", "Auswahl per OCR lesen (O) · Rechtsklick: Teilbereich"},
                {"tip_copy", "In Zwischenablage kopieren (Strg+C)"},
                {"tip_save", "PNG speichern (Strg+S)"},
                {"tip_close", "Abbrechen (Esc)"},

                {"banner_ocr_sub", "OCR-Modus: Bereich mit Text aufziehen · Esc: zurück"},
                {"banner_ocr_start", "OCR-Modus: Bereich mit Text aufziehen · Esc: abbrechen"},
                {"banner_drag_hint", "Ziehen zum Auswählen · Doppelklick: Vollbild · Esc: abbrechen"},
                {"file_prefix_capture", "Aufnahme_"},
                {"dlg_save_png_title", "PNG-Aufnahme speichern"},
                {"dlg_save_png_filter", "PNG-Bilder (*.png)|*.png"},

                {"ocr_win_title", "Erkannter Text (lokales OCR) - CaptureUltra"},
                {"ocr_auto_short", "Auto (erkennen)"},
                {"btn_retranscribe", "Neu erkennen"},
                {"btn_new_ocr_zone", "Neuer OCR-Bereich"},
                {"btn_save_txt", ".txt speichern"},
                {"btn_copy_text", "Text kopieren"},
                {"btn_copy_sel", "Auswahl kopieren"},
                {"btn_copied", "Kopiert!"},
                {"btn_close", "Schließen"},
                {"ocr_no_text", "Kein Text erkannt"},
                {"ocr_copied_badge", "In Zwischenablage kopiert"},
                {"ocr_done_badge", "Text erkannt"},
                {"ocr_detected", "Erkannt"},
                {"ocr_language", "Sprache"},
                {"ocr_counts", "{0} Wörter · {1} Zeichen"},
                {"dlg_save_txt_title", "Erkannten Text speichern"},
                {"dlg_save_txt_filter", "Reintext (*.txt)|*.txt"},
                {"file_prefix_transcript", "Transkript_"}
            });

            Register("pt", new Dictionary<string, string>
            {
                {"lang_auto_system", "Automático (sistema)"},
                {"tray_ready", "Pronto em segundo plano. Pressione {0} para capturar."},
                {"tray_tip", "CaptureUltra v{0} - Pressione {1}"},
                {"menu_new_capture", "Nova captura ({0})"},
                {"menu_ocr", "Transcrever texto (OCR)"},
                {"menu_open_folder", "Abrir pasta de capturas"},
                {"menu_settings", "Configurações e atalhos..."},
                {"menu_startup", "Iniciar com o Windows"},
                {"menu_support", "Apoiar o CaptureUltra"},
                {"menu_quit", "Sair"},
                {"notif_copied", "Captura copiada para a área de transferência ({0})."},
                {"notif_saved", "PNG salvo em:\n{0}"},
                {"notif_ocr_copied", "Texto ({0}) copiado para a área de transferência."},
                {"notif_ocr_done", "Texto ({0}) transcrito."},

                {"key_printscreen", "PrintScreen"},
                {"key_printscreen_short", "PrtSc"},
                {"key_delete", "Del"},
                {"key_space", "Espaço"},
                {"key_pageup", "PgUp"},
                {"key_pagedown", "PgDn"},
                {"key_home", "Home"},
                {"key_end", "End"},
                {"key_unassigned", "Sem atalho"},
                {"err_hotkey_hook", "Não foi possível instalar o atalho global (erro Win32 {0})."},

                {"settings_title", "Configurações - CaptureUltra"},
                {"rec_press_now", "Pressione seu atalho agora... (Esc para cancelar)"},
                {"rec_unassigned", "Sem atalho (clique para gravar)"},
                {"grp_hotkeys", "Atalhos globais de teclado"},
                {"lbl_primary_hk", "Atalho principal:"},
                {"lbl_secondary_hk", "Atalho alternativo:"},
                {"btn_clear", "Limpar"},
                {"lbl_quick_presets", "Opções rápidas:"},
                {"grp_general", "Salvamento, OCR e sistema (100% local)"},
                {"lbl_save_dir", "Pasta padrão:"},
                {"btn_browse", "Escolher..."},
                {"cb_quick_save", "Salvamento rápido sem diálogo (na pasta escolhida)"},
                {"lbl_blur_mode", "Modo de privacidade:"},
                {"blur_gaussian", "Desfoque gaussiano"},
                {"blur_pixelate", "Pixelado em blocos"},
                {"lbl_ocr_lang", "Idioma do OCR:"},
                {"ocr_auto_detect", "Automático (detectar idioma)"},
                {"lbl_app_lang", "Idioma do app:"},
                {"cb_ocr_auto_copy", "Copiar o texto automaticamente ao transcrever"},
                {"cb_startup", "Executar o CaptureUltra ao iniciar o Windows"},
                {"cb_notifications", "Mostrar aviso na bandeja ao copiar ou salvar PNG"},
                {"btn_cancel", "Cancelar"},
                {"btn_save", "Salvar configurações"},
                {"hk_none", "sem atalhos"},
                {"hk_status_active", "Atalho global ativo: {0}"},
                {"hk_status_inactive", "Atalho global inativo - use o ícone da bandeja ou veja permissões."},
                {"dlg_select_folder", "Escolher pasta de capturas"},
                {"err_primary_required", "Defina pelo menos um atalho principal."},
                {"err_startup_failed", "Não foi possível atualizar a inicialização com o Windows:\n{0}"},

                {"tip_select", "Mover / Selecionar (V)"},
                {"tip_freehand", "Lápis (P)"},
                {"tip_line", "Linha (L) · Shift: reta ou 45°"},
                {"tip_arrow", "Seta (A) · Shift: reta ou 45°"},
                {"tip_rect", "Retângulo (R)"},
                {"tip_blur_mode", "Privacidade: {0} (B) · Clique direito: Gaussiano → Pixel → Tarja"},
                {"blur_gauss_short", "Gaussiano"},
                {"blur_pixel_short", "Pixel"},
                {"blur_redact_short", "Tarja"},
                {"tip_blur_pixel", "Pixel (B) · blocos sólidos, o modo padrão"},
                {"tip_blur_redact", "Tarja (B) · cor sólida, o mais seguro para chaves, tokens e e-mails"},
                {"tip_blur_gauss", "Desfoque gaussiano (B) · suave, não serve para texto pequeno"},
                {"blur_redact", "Tarja sólida (irreversível)"},
                {"lbl_redact_color", "Cor da tarja:"},
                {"redact_black", "Preto"},
                {"redact_dark_gray", "Cinza-escuro"},
                {"tip_text", "Texto (T)"},
                {"tip_color", "Cor e espessura (ou roda do mouse)"},
                {"tip_undo", "Desfazer (Ctrl+Z)"},
                {"tip_ocr", "Transcrever seleção (O) · Clique direito: escolher trecho"},
                {"tip_copy", "Copiar para a área de transferência (Ctrl+C)"},
                {"tip_save", "Salvar PNG (Ctrl+S)"},
                {"tip_close", "Cancelar (Esc)"},

                {"banner_ocr_sub", "Modo OCR: arraste apenas sobre o texto para transcrever · Esc: voltar"},
                {"banner_ocr_start", "Modo OCR: arraste apenas sobre o texto para transcrever · Esc: cancelar"},
                {"banner_drag_hint", "Arraste para selecionar · Duplo clique: tela inteira · Esc: cancelar"},
                {"file_prefix_capture", "Captura_"},
                {"dlg_save_png_title", "Salvar captura PNG"},
                {"dlg_save_png_filter", "Imagens PNG (*.png)|*.png"},

                {"ocr_win_title", "Texto transcrito (OCR local) - CaptureUltra"},
                {"ocr_auto_short", "Automático (detectar)"},
                {"btn_retranscribe", "Retranscrever"},
                {"btn_new_ocr_zone", "Outra zona OCR"},
                {"btn_save_txt", "Salvar .txt"},
                {"btn_copy_text", "Copiar texto"},
                {"btn_copy_sel", "Copiar seleção"},
                {"btn_copied", "Copiado!"},
                {"btn_close", "Fechar"},
                {"ocr_no_text", "Nenhum texto detectado"},
                {"ocr_copied_badge", "Copiado para a área de transferência"},
                {"ocr_done_badge", "Texto reconhecido"},
                {"ocr_detected", "Detectado"},
                {"ocr_language", "Idioma"},
                {"ocr_counts", "{0} palavras · {1} car."},
                {"dlg_save_txt_title", "Salvar texto transcrito"},
                {"dlg_save_txt_filter", "Texto simples (*.txt)|*.txt"},
                {"file_prefix_transcript", "Transcricao_"}
            });

            _currentLang = DetectSystemLang();
        }

        private static void Register(string code, Dictionary<string, string> entries)
        {
            Dict[code] = entries;
        }

        public static string NormalizeCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return "auto";
            string low = code.Trim().ToLowerInvariant();
            if (low == "auto") return "auto";
            for (int i = 0; i < SupportedCodes.Length; i++)
            {
                if (low == SupportedCodes[i] || low.StartsWith(SupportedCodes[i] + "-"))
                {
                    return SupportedCodes[i];
                }
            }
            return "en";
        }

        public static string DetectSystemLang()
        {
            try
            {
                string iso = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
                for (int i = 0; i < SupportedCodes.Length; i++)
                {
                    if (iso == SupportedCodes[i]) return SupportedCodes[i];
                }
            }
            catch { }
            return "en";
        }

        public static void SetLanguage(string code)
        {
            string norm = NormalizeCode(code);
            _currentLang = (norm == "auto") ? DetectSystemLang() : norm;
        }

        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            Dictionary<string, string> langMap;
            string val;
            if (Dict.TryGetValue(_currentLang, out langMap) && langMap.TryGetValue(key, out val))
            {
                return val;
            }
            Dictionary<string, string> enMap;
            if (Dict.TryGetValue("en", out enMap) && enMap.TryGetValue(key, out val))
            {
                return val;
            }
            return key;
        }

        public static string Tf(string key, params object[] args)
        {
            string fmt = T(key);
            if (args == null || args.Length == 0) return fmt;
            try
            {
                return string.Format(fmt, args);
            }
            catch
            {
                return fmt;
            }
        }
    }
}
