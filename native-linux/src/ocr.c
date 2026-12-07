#define _POSIX_C_SOURCE 200809L
#include "ocr.h"
#include <stdlib.h>
#include <string.h>
#include <stdio.h>
#include <unistd.h>
#include <ctype.h>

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
        out.text = strdup("Instala tesseract-ocr (sudo apt install tesseract-ocr tesseract-ocr-spa tesseract-ocr-eng) para OCR offline.");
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

    char tmp[256];
    snprintf(tmp, sizeof(tmp), "/tmp/captureultra_ocr_%d.png", (int)getpid());
    GdkPixbuf *prep = upscale_with_margin(pix);
    gdk_pixbuf_save(prep, tmp, "png", NULL, NULL);
    g_object_unref(prep);

    char cmd[512];
    snprintf(cmd, sizeof(cmd), "tesseract '%s' stdout -l %s --psm 6 2>/dev/null", tmp, resolved_lang);
    FILE *fp = popen(cmd, "r");
    if (fp) {
        size_t cap = 4096, len = 0;
        char *buf = (char *)malloc(cap);
        char line[1024];
        while (fgets(line, sizeof(line), fp)) {
            size_t ll = strlen(line);
            if (len + ll + 1 >= cap) {
                cap *= 2;
                buf = (char *)realloc(buf, cap);
            }
            memcpy(buf + len, line, ll);
            len += ll;
        }
        buf[len] = '\0';
        pclose(fp);
        g_strstrip(buf);
        free(out.text);
        out.text = buf;
    }
    unlink(tmp);

    if (out.auto_detected) {
        detect_spanish_or_english(out.text, out.language_tag, sizeof(out.language_tag), out.language_name, sizeof(out.language_name));
    } else {
        snprintf(out.language_tag, sizeof(out.language_tag), "%s", language_tag ? language_tag : "es-ES");
        snprintf(out.language_name, sizeof(out.language_name), "%s", out.language_tag);
    }
    return out;
}
