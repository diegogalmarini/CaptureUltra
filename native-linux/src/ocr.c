#define _POSIX_C_SOURCE 200809L
#include "ocr.h"
#include "i18n.h"
#include "renderer.h"
#include <gio/gio.h>
#include <glib/gstdio.h>
#include <stdlib.h>
#include <string.h>
#include <stdio.h>
#include <unistd.h>
#include <ctype.h>

/* Ejecuta Tesseract sobre un archivo o, si path es NULL, sobre la entrada
   estándar. Devuelve el texto (g_free) o NULL si falló. */
static char *run_tesseract(const char *path, GBytes *stdin_png, const char *lang) {
    GError *err = NULL;
    GSubprocessFlags fl = G_SUBPROCESS_FLAGS_STDOUT_PIPE | G_SUBPROCESS_FLAGS_STDERR_SILENCE;
    if (!path) fl |= G_SUBPROCESS_FLAGS_STDIN_PIPE;
    GSubprocess *proc = g_subprocess_new(fl, &err, "tesseract", path ? path : "stdin", "stdout",
                                         "-l", lang, "--psm", "6", NULL);
    if (!proc) { g_clear_error(&err); return NULL; }
    GBytes *out = NULL;
    char *text = NULL;
    if (g_subprocess_communicate(proc, path ? NULL : stdin_png, NULL, &out, NULL, &err) &&
        g_subprocess_get_successful(proc) && out) {
        gsize len = 0;
        const char *data = g_bytes_get_data(out, &len);
        text = g_strndup(data ? data : "", len);
    }
    if (out) g_bytes_unref(out);
    g_clear_error(&err);
    g_object_unref(proc);
    return text;
}

void ocr_outcome_free(OcrOutcome *out) {
    if (!out) return;
    free(out->text);
    out->text = NULL;
}

const char *ocr_tag_to_tess(const char *tag) {
    if (!tag || g_ascii_strcasecmp(tag, "auto") == 0) return "spa+eng";
    if (g_ascii_strncasecmp(tag, "es", 2) == 0 || g_ascii_strcasecmp(tag, "spa") == 0) return "spa";
    if (g_ascii_strncasecmp(tag, "en", 2) == 0 || g_ascii_strcasecmp(tag, "eng") == 0) return "eng";
    if (g_ascii_strncasecmp(tag, "fr", 2) == 0 || g_ascii_strcasecmp(tag, "fra") == 0) return "fra";
    if (g_ascii_strncasecmp(tag, "pt", 2) == 0 || g_ascii_strcasecmp(tag, "por") == 0) return "por";
    if (g_ascii_strncasecmp(tag, "de", 2) == 0 || g_ascii_strcasecmp(tag, "deu") == 0) return "deu";
    if (g_ascii_strncasecmp(tag, "it", 2) == 0 || g_ascii_strcasecmp(tag, "ita") == 0) return "ita";
    return "eng";
}

static GdkPixbuf *upscale_with_margin(GdkPixbuf *src) {
    int w = gdk_pixbuf_get_width(src);
    int h = gdk_pixbuf_get_height(src);
    double scale = (w < 80 || h < 80) ? 2.5 : ((w <= 1400 && h <= 1400) ? 2.0 : 1.0);
    int sw = (int)(w * scale + 0.5);
    int sh = (int)(h * scale + 0.5);
    int pad = 20;
    GdkPixbuf *scaled = gdk_pixbuf_scale_simple(src, sw, sh, GDK_INTERP_HYPER);
    if (!scaled) return (GdkPixbuf *)g_object_ref(src);

    GdkPixbuf *canvas = gdk_pixbuf_new(GDK_COLORSPACE_RGB, gdk_pixbuf_get_has_alpha(scaled), 8, sw + pad * 2, sh + pad * 2);
    if (!canvas) { g_object_unref(scaled); return (GdkPixbuf *)g_object_ref(src); }

    unsigned char *sp = gdk_pixbuf_get_pixels(src);
    guint32 fill_rgba = ((guint32)sp[0] << 24) | ((guint32)sp[1] << 16) | ((guint32)sp[2] << 8) | 0xFFu;
    gdk_pixbuf_fill(canvas, fill_rgba);
    gdk_pixbuf_copy_area(scaled, 0, 0, sw, sh, canvas, pad, pad);
    g_object_unref(scaled);
    return canvas;
}

static bool has_lang(const char *tess_lang) {
    char cmd[256];
    snprintf(cmd, sizeof(cmd), "tesseract --list-langs 2>/dev/null | grep -qx '%s'", tess_lang);
    return system(cmd) == 0;
}

static void detect_spanish_or_english(const char *txt, char *tag_out, size_t tag_sz, char *name_out, size_t name_sz) {
    if (strstr(txt, "á") || strstr(txt, "é") || strstr(txt, "í") || strstr(txt, "ó") ||
        strstr(txt, "ú") || strstr(txt, "ñ") || strstr(txt, "¿") || strstr(txt, "factura") ||
        strstr(txt, "pulsa") || strstr(txt, "archivo") || strstr(txt, "correo")) {
        snprintf(tag_out, tag_sz, "es-ES");
        snprintf(name_out, name_sz, "Español (España)");
        return;
    }
    snprintf(tag_out, tag_sz, "en-US");
    snprintf(name_out, name_sz, "English (US)");
}

OcrOutcome ocr_transcribe(GdkPixbuf *pix, const char *language_tag) {
    OcrOutcome out;
    memset(&out, 0, sizeof(out));
    out.text = strdup("");
    snprintf(out.language_tag, sizeof(out.language_tag), "es-ES");
    snprintf(out.language_name, sizeof(out.language_name), "Español (España)");
    out.auto_detected = (!language_tag || g_ascii_strcasecmp(language_tag, "auto") == 0);

    if (!pix) return out;
    char *tess_path = g_find_program_in_path("tesseract");
    if (!tess_path) {
        free(out.text);
        out.text = strdup(i18n_t("err_tesseract_missing"));
        return out;
    }
    g_free(tess_path);

    const char *req_lang = ocr_tag_to_tess(language_tag);
    char resolved_lang[32];
    if (strcmp(req_lang, "spa+eng") == 0) {
        bool s = has_lang("spa");
        bool e = has_lang("eng");
        if (s && e) snprintf(resolved_lang, sizeof(resolved_lang), "spa+eng");
        else if (s) snprintf(resolved_lang, sizeof(resolved_lang), "spa");
        else snprintf(resolved_lang, sizeof(resolved_lang), "eng");
    } else if (has_lang(req_lang)) {
        snprintf(resolved_lang, sizeof(resolved_lang), "%s", req_lang);
    } else {
        snprintf(resolved_lang, sizeof(resolved_lang), "eng");
    }

    /* La imagen ya llega aplanada (difuminados, pixelados y tapados
       aplicados). Se le pasa a Tesseract por la entrada estándar para no
       dejarla en disco; si esta versión de Tesseract no admite "stdin", se
       usa un archivo en una carpeta privada que se borra siempre. */
    GdkPixbuf *prep = upscale_with_margin(pix);
    gchar *png = NULL;
    gsize png_len = 0;
    gboolean encoded = gdk_pixbuf_save_to_buffer(prep, &png, &png_len, "png", NULL, NULL);
    char *text = NULL;
    if (encoded) {
        GBytes *in = g_bytes_new_take(png, png_len);
        png = NULL;
        text = run_tesseract(NULL, in, resolved_lang);
        if (!text) {
            char *dir = cu_make_private_dir();
            if (dir) {
                char *path = g_build_filename(dir, "ocr.png", NULL);
                gsize len = 0;
                const guchar *data = g_bytes_get_data(in, &len);
                if (g_file_set_contents(path, (const gchar *)data, (gssize)len, NULL)) {
                    g_chmod(path, 0600);
                    text = run_tesseract(path, NULL, resolved_lang);
                }
                g_unlink(path);
                g_rmdir(dir);
                g_free(path);
                g_free(dir);
            }
        }
        g_bytes_unref(in);
    }
    g_free(png);
    g_object_unref(prep);
    if (text) {
        g_strstrip(text);
        free(out.text);
        out.text = strdup(text);
        g_free(text);
    }

    if (out.auto_detected) {
        detect_spanish_or_english(out.text, out.language_tag, sizeof(out.language_tag), out.language_name, sizeof(out.language_name));
    } else {
        snprintf(out.language_tag, sizeof(out.language_tag), "%s", language_tag ? language_tag : "es-ES");
        snprintf(out.language_name, sizeof(out.language_name), "%s", out.language_tag);
    }
    return out;
}
