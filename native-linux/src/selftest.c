#define _POSIX_C_SOURCE 200809L
#include "models.h"
#include "renderer.h"
#include "ocr.h"
#include "i18n.h"
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>

static double mean_edge_energy(GdkPixbuf *pix, CuRect roi) {
    CuRect r = cu_clamp_rect(roi, gdk_pixbuf_get_width(pix), gdk_pixbuf_get_height(pix));
    int ch = gdk_pixbuf_get_n_channels(pix);
    int stride = gdk_pixbuf_get_rowstride(pix);
    const unsigned char *buf = gdk_pixbuf_get_pixels(pix);
    double sum = 0.0;
    long count = 0;
    for (int y = r.y; y < r.y + r.height - 1; y++) {
        const unsigned char *row = buf + y * stride;
        const unsigned char *nrow = buf + (y + 1) * stride;
        for (int x = r.x; x < r.x + r.width - 1; x++) {
            int p = x * ch, px = (x + 1) * ch;
            int l0 = (row[p] * 299 + row[p + 1] * 587 + row[p + 2] * 114) / 1000;
            int lx = (row[px] * 299 + row[px + 1] * 587 + row[px + 2] * 114) / 1000;
            int ly = (nrow[p] * 299 + nrow[p + 1] * 587 + nrow[p + 2] * 114) / 1000;
            sum += abs(l0 - lx) + abs(l0 - ly);
            count++;
        }
    }
    return count > 0 ? sum / count : 0.0;
}

static GdkPixbuf *make_synthetic_sample(void) {
    int w = 820, h = 220;
    cairo_surface_t *surf = cairo_image_surface_create(CAIRO_FORMAT_ARGB32, w, h);
    cairo_t *cr = cairo_create(surf);
    cairo_set_source_rgb(cr, 1, 1, 1);
    cairo_paint(cr);
    cairo_set_source_rgb(cr, 0.08, 0.08, 0.09);
    cairo_select_font_face(cr, "DejaVu Sans", CAIRO_FONT_SLANT_NORMAL, CAIRO_FONT_WEIGHT_BOLD);
    cairo_set_font_size(cr, 24.0);
    cairo_move_to(cr, 32, 54);
    cairo_show_text(cr, "CaptureUltra — Capturas locales");
    cairo_move_to(cr, 32, 102);
    cairo_show_text(cr, "Factura privada: 48920 EUR");
    cairo_move_to(cr, 32, 152);
    cairo_show_text(cr, "Token secreto: sk_live_demo_123456");
    cairo_destroy(cr);

    GdkPixbuf *pb = cu_pixbuf_from_cairo_surface(surf);
    cairo_surface_destroy(surf);
    return pb;
}

int cu_run_selftest(const char *report_path) {
    char log[4096];
    int off = 0;

    GdkPixbuf *sample = make_synthetic_sample();
    if (!sample) return 1;

    CuRect full = {0, 0, 820, 220};
    CuRect blur_rect = {24, 122, 700, 56};

    AnnotationItem *gblur = ann_new(TOOL_BLUR);
    gblur->blur_mode = BLUR_GAUSSIAN;
    gblur->strength = 3;
    gblur->blur_radius_px = 24;
    gblur->bounds = blur_rect;

    AnnotationItem *rect = ann_new(TOOL_RECT);
    rect->bounds = (CuRect){26, 72, 420, 42};
    snprintf(rect->color_hex, sizeof(rect->color_hex), "#EF4444");

    AnnotationItem *arr1[2] = {gblur, rect};
    GdkPixbuf *out_gauss = cu_render_annotated(sample, full, arr1, 2);
    if (!out_gauss) return 1;

    double e0 = mean_edge_energy(sample, blur_rect);
    double e1 = mean_edge_energy(out_gauss, blur_rect);
    double red_g = (1.0 - (e1 / (e0 > 0.001 ? e0 : 0.001))) * 100.0;
    off += snprintf(log + off, sizeof(log) - (size_t)off, "1. Linux Gaussian blur=%.1f%%\n", red_g);
    g_object_unref(out_gauss);
    if (red_g <= 75.0) { g_printerr("FAIL Gaussian blur %.1f%%\n", red_g); return 1; }

    AnnotationItem *pblur = ann_new(TOOL_BLUR);
    pblur->blur_mode = BLUR_PIXELATE;
    pblur->strength = 2;
    pblur->blur_radius_px = 18;
    pblur->bounds = blur_rect;
    AnnotationItem *arr2[1] = {pblur};
    GdkPixbuf *out_pix = cu_apply_blurs_to_crop(sample, full, arr2, 1);
    double e2 = mean_edge_energy(out_pix, blur_rect);
    double red_p = (1.0 - (e2 / (e0 > 0.001 ? e0 : 0.001))) * 100.0;
    off += snprintf(log + off, sizeof(log) - (size_t)off, "2. Linux Pixelate=%.1f%%\n", red_p);
    g_object_unref(out_pix);
    if (red_p <= 55.0) { g_printerr("FAIL Pixelate %.1f%%\n", red_p); return 1; }

    // 3. Translate / snapshot / restore
    AnnotationItem *snap = ann_clone(rect);
    ann_translate(rect, 25, -12);
    if (rect->bounds.x != 51 || rect->bounds.y != 60) { g_printerr("FAIL translate\n"); return 1; }
    ann_restore_geometry(rect, snap);
    if (rect->bounds.x != 26 || rect->bounds.y != 72) { g_printerr("FAIL restore\n"); return 1; }
    ann_free(snap);
    off += snprintf(log + off, sizeof(log) - (size_t)off, "3. Annotation translate/restore: OK\n");

    // 4. Export PNG roundtrip
    const char *tmp_png = "/tmp/captureultra_linux_selftest.png";
    if (!cu_export_png(sample, full, arr1, 2, tmp_png)) { g_printerr("FAIL PNG export\n"); return 1; }
    unlink(tmp_png);
    off += snprintf(log + off, sizeof(log) - (size_t)off, "4. Export PNG: OK\n");

    // 5. Offline Tesseract OCR check
    OcrOutcome ocr = ocr_transcribe(sample, "auto");
    off += snprintf(log + off, sizeof(log) - (size_t)off, "5. Tesseract OCR (%s): %s\n", ocr.language_tag, ocr.text ? ocr.text : "");
    bool ok_ocr = ocr.text && (strstr(ocr.text, "Factura") || strstr(ocr.text, "factura") || strstr(ocr.text, "CaptureUltra"));
    ocr_outcome_free(&ocr);
    if (!ok_ocr) { g_printerr("FAIL OCR verification\n"); return 1; }

    ann_free(gblur);
    ann_free(rect);
    ann_free(pblur);
    g_object_unref(sample);

    const char *langs[6] = {"en", "es", "it", "fr", "de", "pt"};
    for (int i = 0; i < 6; i++) {
        i18n_set_language(langs[i]);
        if (strcmp(i18n_current_lang(), langs[i]) != 0) { g_printerr("FAIL i18n lang %s\n", langs[i]); return 1; }
        const char *t1 = i18n_t("ocr_win_title");
        const char *t2 = i18n_t("btn_copy_text");
        if (!t1 || !*t1 || strcmp(t1, "ocr_win_title") == 0 || !t2 || !*t2 || strcmp(t2, "btn_copy_text") == 0) {
            g_printerr("FAIL i18n key missing %s\n", langs[i]);
            return 1;
        }
    }
    i18n_set_language("auto");
    off += snprintf(log + off, sizeof(log) - (size_t)off, "6. 6-language I18n (en/es/it/fr/de/pt): OK\n");

    off += snprintf(log + off, sizeof(log) - (size_t)off, "ALL_SELFTESTS_PASSED\n");
    printf("%s", log);
    if (report_path && *report_path) {
        g_file_set_contents(report_path, log, -1, NULL);
    }
    return 0;
}
