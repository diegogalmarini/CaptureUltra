#define _POSIX_C_SOURCE 200809L
#include "i18n.h"
#include <ctype.h>
#include <stdlib.h>
#include <string.h>

typedef enum {
    LANG_EN = 0,
    LANG_ES = 1,
    LANG_IT = 2,
    LANG_FR = 3,
    LANG_DE = 4,
    LANG_PT = 5
} LangId;

typedef struct {
    const char *key;
    const char *text[6];
} I18nEntry;

static const char *LANG_CODES[6] = {"en", "es", "it", "fr", "de", "pt"};
static LangId g_lang = LANG_EN;
static int g_lang_init = 0;

static const I18nEntry ENTRIES[] = {
    {"banner_ocr_start", {
        "OCR mode: drag over the text you want to transcribe \xc2\xb7 Esc: cancel",
        "Modo OCR: arrastra solo el texto que quieres transcribir \xc2\xb7 Esc: cancelar",
        "Modalit\xc3\xa0 OCR: trascina solo sul testo da trascrivere \xc2\xb7 Esc: annulla",
        "Mode OCR : glissez uniquement sur le texte \xc3\xa0 lire \xc2\xb7 \xc3\x89chap : annuler",
        "OCR-Modus: Bereich mit Text aufziehen \xc2\xb7 Esc: abbrechen",
        "Modo OCR: arraste apenas sobre o texto \xc2\xb7 Esc: cancelar"
    }},
    {"banner_drag_hint", {
        "Drag to select \xc2\xb7 Double-click: full screen \xc2\xb7 Esc: cancel",
        "Arrastra para seleccionar \xc2\xb7 Doble clic: pantalla completa \xc2\xb7 Esc: cancelar",
        "Trascina per selezionare \xc2\xb7 Doppio clic: schermo intero \xc2\xb7 Esc: annulla",
        "Glissez pour s\xc3\xa9lectionner \xc2\xb7 Double-clic : plein \xc3\xa9cran \xc2\xb7 \xc3\x89chap : annuler",
        "Ziehen zum Ausw\xc3\xa4hlen \xc2\xb7 Doppelklick: Vollbild \xc2\xb7 Esc: abbrechen",
        "Arraste para selecionar \xc2\xb7 Duplo clique: tela inteira \xc2\xb7 Esc: cancelar"
    }},
    {"file_prefix_capture", {
        "Capture", "Captura", "Cattura", "Capture", "Aufnahme", "Captura"
    }},
    {"dlg_save_png_title", {
        "Save PNG capture", "Guardar captura PNG", "Salva cattura PNG",
        "Enregistrer la capture PNG", "PNG-Aufnahme speichern", "Salvar captura PNG"
    }},
    {"gtk_cancel", {
        "_Cancel", "_Cancelar", "_Annulla", "_Annuler", "_Abbrechen", "_Cancelar"
    }},
    {"gtk_save", {
        "_Save", "_Guardar", "_Salva", "_Enregistrer", "_Speichern", "_Salvar"
    }},
    {"err_capture_failed", {
        "CaptureUltra: failed to capture screen (check grim on Wayland or X11).\n",
        "CaptureUltra: no se pudo capturar pantalla (revisa grim en Wayland o X11).\n",
        "CaptureUltra: impossibile catturare lo schermo (verifica grim su Wayland o X11).\n",
        "CaptureUltra : \xc3\xa9chec de capture d'\xc3\xa9cran (v\xc3\xa9rifiez grim sous Wayland ou X11).\n",
        "CaptureUltra: Bildschirmaufnahme fehlgeschlagen (grim unter Wayland oder X11 pr\xc3\xbcfen).\n",
        "CaptureUltra: falha ao capturar a tela (verifique o grim no Wayland ou X11).\n"
    }},
    {"err_tesseract_missing", {
        "Install tesseract-ocr (sudo apt install tesseract-ocr tesseract-ocr-eng) for offline OCR.",
        "Instala tesseract-ocr (sudo apt install tesseract-ocr tesseract-ocr-spa tesseract-ocr-eng) para OCR offline.",
        "Installa tesseract-ocr (sudo apt install tesseract-ocr tesseract-ocr-ita tesseract-ocr-eng) per l'OCR offline.",
        "Installez tesseract-ocr (sudo apt install tesseract-ocr tesseract-ocr-fra tesseract-ocr-eng) pour l'OCR hors ligne.",
        "Installiere tesseract-ocr (sudo apt install tesseract-ocr tesseract-ocr-deu tesseract-ocr-eng) f\xc3\xbcr Offline-OCR.",
        "Instale tesseract-ocr (sudo apt install tesseract-ocr tesseract-ocr-por tesseract-ocr-eng) para OCR offline."
    }},
    {"ocr_win_title", {
        "Transcribed text (local OCR) - CaptureUltra",
        "Texto transcrito (OCR local) - CaptureUltra",
        "Testo trascritto (OCR locale) - CaptureUltra",
        "Texte transcrit (OCR local) - CaptureUltra",
        "Erkannter Text (lokales OCR) - CaptureUltra",
        "Texto transcrito (OCR local) - CaptureUltra"
    }},
    {"ocr_auto_short", {
        "Auto (detect)", "Autom\xc3\xa1tico (detectar)", "Automatico (rileva)",
        "Auto (d\xc3\xa9tecter)", "Auto (erkennen)", "Autom\xc3\xa1tico (detectar)"
    }},
    {"ocr_copied_badge", {
        "Copied to clipboard", "Copiado al portapapeles", "Copiato negli appunti",
        "Copi\xc3\xa9 dans le presse-papiers", "In Zwischenablage kopiert", "Copiado para a \xc3\xa1rea de transfer\xc3\xaancia"
    }},
    {"ocr_done_badge", {
        "Text recognized", "Texto reconocido", "Testo riconosciuto",
        "Texte reconnu", "Text erkannt", "Texto reconhecido"
    }},
    {"ocr_detected", {
        "Detected", "Detectado", "Rilevato", "D\xc3\xa9tect\xc3\xa9", "Erkannt", "Detectado"
    }},
    {"ocr_language", {
        "Language", "Idioma", "Lingua", "Langue", "Sprache", "Idioma"
    }},
    {"btn_retranscribe", {
        "Re-transcribe", "Re-transcribir", "Ritrascrivi",
        "R\xc3\xa9analyser", "Neu erkennen", "Retranscrever"
    }},
    {"btn_new_ocr_zone", {
        "New OCR zone", "Otra zona OCR", "Altra zona OCR",
        "Autre zone OCR", "Neuer OCR-Bereich", "Outra zona OCR"
    }},
    {"btn_save_txt", {
        "Save .txt", "Guardar .txt", "Salva .txt",
        "Enregistrer .txt", ".txt speichern", "Salvar .txt"
    }},
    {"btn_copy_text", {
        "Copy text", "Copiar texto", "Copia testo",
        "Copier le texte", "Text kopieren", "Copiar texto"
    }},
    {"btn_copy_sel", {
        "Copy selection", "Copiar selecci\xc3\xb3n", "Copia selezione",
        "Copier s\xc3\xa9lection", "Auswahl kopieren", "Copiar sele\xc3\xa7\xc3\xa3o"
    }},
    {"btn_copied", {
        "Copied!", "\xc2\xa1Copiado!", "Copiato!", "Copi\xc3\xa9 !", "Kopiert!", "Copiado!"
    }},
    {"btn_close", {
        "Close", "Cerrar", "Chiudi", "Fermer", "Schlie\xc3\x9fen", "Fechar"
    }},
    {"unit_words", {
        "words", "palabras", "parole", "mots", "W\xc3\xb6rter", "palavras"
    }},
    {"unit_chars", {
        "chars", "car.", "car.", "car.", "Zeichen", "car."
    }},
    {"dlg_save_txt_title", {
        "Save transcribed text", "Guardar texto transcrito", "Salva testo trascritto",
        "Enregistrer le texte transcrit", "Erkannten Text speichern", "Salvar texto transcrito"
    }},
    {"txt_default_filename", {
        "Transcript.txt", "Transcripcion.txt", "Trascrizione.txt",
        "Transcription.txt", "Transkript.txt", "Transcricao.txt"
    }}
};

static int match_two(const char *s) {
    if (!s || !s[0] || !s[1]) return -1;
    char c0 = (char)tolower((unsigned char)s[0]);
    char c1 = (char)tolower((unsigned char)s[1]);
    if (s[2] != '\0' && s[2] != '-' && s[2] != '_' && s[2] != '.' && s[2] != ':' && s[2] != '@') {
        return -1;
    }
    if (c0 == 'e' && c1 == 'n') return LANG_EN;
    if (c0 == 'e' && c1 == 's') return LANG_ES;
    if (c0 == 'i' && c1 == 't') return LANG_IT;
    if (c0 == 'f' && c1 == 'r') return LANG_FR;
    if (c0 == 'd' && c1 == 'e') return LANG_DE;
    if (c0 == 'p' && c1 == 't') return LANG_PT;
    return -1;
}

static LangId detect_system_lang(void) {
    const char *vars[4] = {"LANGUAGE", "LC_ALL", "LC_MESSAGES", "LANG"};
    for (int i = 0; i < 4; i++) {
        const char *v = getenv(vars[i]);
        if (!v || !*v) continue;
        if (strcmp(v, "C") == 0 || strcmp(v, "POSIX") == 0) continue;
        int m = match_two(v);
        if (m >= 0) return (LangId)m;
    }
    return LANG_EN;
}

void i18n_set_language(const char *code) {
    g_lang_init = 1;
    if (!code || !*code || strcmp(code, "auto") == 0 || strcmp(code, "AUTO") == 0) {
        g_lang = detect_system_lang();
        return;
    }
    int m = match_two(code);
    g_lang = (m >= 0) ? (LangId)m : LANG_EN;
}

const char *i18n_current_lang(void) {
    if (!g_lang_init) {
        g_lang = detect_system_lang();
        g_lang_init = 1;
    }
    return LANG_CODES[(int)g_lang];
}

const char *i18n_t(const char *key) {
    if (!g_lang_init) {
        g_lang = detect_system_lang();
        g_lang_init = 1;
    }
    if (!key) return "";
    size_t n = sizeof(ENTRIES) / sizeof(ENTRIES[0]);
    for (size_t i = 0; i < n; i++) {
        if (strcmp(ENTRIES[i].key, key) == 0) {
            return ENTRIES[i].text[(int)g_lang];
        }
    }
    return key;
}
