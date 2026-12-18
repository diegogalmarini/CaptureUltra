#define _POSIX_C_SOURCE 200809L
#include "models.h"
#include "renderer.h"
#include "ocr.h"
#include "i18n.h"
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>
#include <glib/gstdio.h>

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

#define CU_FAIL(...) do { g_printerr(__VA_ARGS__); return 1; } while (0)

/* Tipos de chunk de un PNG separados por comas (IHDR,IDAT,...). */
static void png_chunk_types(const guchar *d, gsize n, char *out, size_t outlen) {
    out[0] = '\0';
    size_t pos = 8, used = 0;
    while (pos + 8 <= n) {
        guint32 len = ((guint32)d[pos] << 24) | ((guint32)d[pos + 1] << 16) | ((guint32)d[pos + 2] << 8) | d[pos + 3];
        char type[5] = {(char)d[pos + 4], (char)d[pos + 5], (char)d[pos + 6], (char)d[pos + 7], 0};
        used += (size_t)snprintf(out + used, outlen > used ? outlen - used : 0, "%s%s", used ? "," : "", type);
        pos += 12 + (size_t)len;
        if (strcmp(type, "IEND") == 0 || used >= outlen) break;
    }
}

static int count_not_color(GdkPixbuf *pb, CuRect a, unsigned char r, unsigned char g, unsigned char b, int tol) {
    int ch = gdk_pixbuf_get_n_channels(pb), stride = gdk_pixbuf_get_rowstride(pb);
    const unsigned char *px = gdk_pixbuf_get_pixels(pb);
    int bad = 0;
    for (int y = a.y; y < a.y + a.height; y++) {
        for (int x = a.x; x < a.x + a.width; x++) {
            const unsigned char *p = px + (size_t)y * stride + (size_t)x * ch;
            if (abs(p[0] - r) > tol || abs(p[1] - g) > tol || abs(p[2] - b) > tol || (ch == 4 && p[3] != 255)) bad++;
        }
    }
    return bad;
}

/* 7-11. Modos de privacidad: Redact sólido, pixelado por media real, PNG
   aplanado sin metadatos, OCR sobre la imagen aplanada y config. */
static int run_privacy_mode_tests(GdkPixbuf *sample, char *log, int *off) {
    CuRect full = {0, 0, gdk_pixbuf_get_width(sample), gdk_pixbuf_get_height(sample)};
    CuRect area = {24, 126, 700, 40};
    int ink = 0;
    {
        int ch = gdk_pixbuf_get_n_channels(sample), stride = gdk_pixbuf_get_rowstride(sample);
        const unsigned char *px = gdk_pixbuf_get_pixels(sample);
        for (int y = area.y; y < area.y + area.height; y++)
            for (int x = area.x; x < area.x + area.width; x++)
                if (px[(size_t)y * stride + (size_t)x * ch] < 200) ink++;
    }
    if (ink < 300) CU_FAIL("FAIL el texto de prueba no pinta el area (%d)\n", ink);

    /* 7. Redact: todos los pixeles del area son el color solido opaco */
    const char *hexes[3] = {CU_REDACT_BLACK_HEX, CU_REDACT_DARK_GRAY_HEX, "#80FF0000"};
    for (int i = 0; i < 3; i++) {
        AnnotationItem *a = ann_new(TOOL_BLUR);
        a->blur_mode = BLUR_REDACT;
        snprintf(a->redact_color_hex, sizeof(a->redact_color_hex), "%s", hexes[i]);
        a->bounds = area;
        AnnotationItem *arr[1] = {a};
        unsigned char r, g, b;
        cu_parse_redact_color(hexes[i], &r, &g, &b);
        GdkPixbuf *flat = cu_apply_blurs_to_crop(sample, full, arr, 1);
        GdkPixbuf *rend = cu_render_annotated(sample, full, arr, 1);
        if (!flat || !rend) CU_FAIL("FAIL Redact render\n");
        int bad1 = count_not_color(flat, area, r, g, b, 0);
        int bad2 = count_not_color(rend, area, r, g, b, 0);
        g_object_unref(flat);
        g_object_unref(rend);
        ann_free(a);
        if (bad1 || bad2) CU_FAIL("FAIL Redact %s: pixeles distintos del color solido %d/%d\n", hexes[i], bad1, bad2);
    }
    *off += snprintf(log + *off, 8192 - (size_t)*off, "7. Linux Redact (negro, gris oscuro, alfa forzado a opaco): todos los pixeles del area = color solido OK\n");

    /* 8. Pixelado: bloques uniformes e iguales a la media real */
    CuRect pareas[2] = {area, {24, 120, 700, 60}};
    for (int ai = 0; ai < 2; ai++) {
        CuRect pa = pareas[ai];
        AnnotationItem *a = ann_new(TOOL_BLUR);
        a->blur_mode = BLUR_PIXELATE;
        a->strength = 2;
        a->blur_radius_px = 18;
        a->bounds = pa;
        AnnotationItem *arr[1] = {a};
        int block = cu_effective_pixel_block(cu_chosen_pixel_block(2, 18), pa.height);
        if (block < (pa.height + 2) / 3) CU_FAIL("FAIL bloque minimo alto/3\n");
        GdkPixbuf *flat = cu_apply_blurs_to_crop(sample, full, arr, 1);
        ann_free(a);
        if (!flat) CU_FAIL("FAIL Pixelate\n");
        int ch = gdk_pixbuf_get_n_channels(flat), st = gdk_pixbuf_get_rowstride(flat);
        int sch = gdk_pixbuf_get_n_channels(sample), sst = gdk_pixbuf_get_rowstride(sample);
        const unsigned char *o = gdk_pixbuf_get_pixels(flat);
        const unsigned char *sp = gdk_pixbuf_get_pixels(sample);
        int blocks = 0;
        for (int by = pa.y; by < pa.y + pa.height; by += block) {
            int bh = by + block <= pa.y + pa.height ? block : pa.y + pa.height - by;
            for (int bx = pa.x; bx < pa.x + pa.width; bx += block) {
                int bw = bx + block <= pa.x + pa.width ? block : pa.x + pa.width - bx;
                const unsigned char *f = o + (size_t)by * st + (size_t)bx * ch;
                long sum[3] = {0, 0, 0};
                for (int y = by; y < by + bh; y++) {
                    for (int x = bx; x < bx + bw; x++) {
                        const unsigned char *p = o + (size_t)y * st + (size_t)x * ch;
                        const unsigned char *q = sp + (size_t)y * sst + (size_t)x * sch;
                        if (p[0] != f[0] || p[1] != f[1] || p[2] != f[2]) {
                            g_object_unref(flat);
                            CU_FAIL("FAIL bloque no uniforme en (%d,%d)\n", bx, by);
                        }
                        sum[0] += q[0]; sum[1] += q[1]; sum[2] += q[2];
                    }
                }
                long n = (long)bw * bh;
                for (int c = 0; c < 3; c++) {
                    long mean = (sum[c] + n / 2) / n;
                    if (labs((long)f[c] - mean) > 1) { g_object_unref(flat); CU_FAIL("FAIL el bloque no es la media real\n"); }
                }
                blocks++;
            }
        }
        g_object_unref(flat);
        *off += snprintf(log + *off, 8192 - (size_t)*off, "8%c. Linux Pixelado %dx%d: bloque=%dpx, bloques=%d, uniformes y = media real OK\n",
                         ai == 0 ? 'a' : 'b', pa.width, pa.height, block, blocks);
    }

    /* 9. PNG exportado aplanado y sin metadatos de texto, EXIF ni fecha */
    char *dir = cu_make_private_dir();
    if (!dir) CU_FAIL("FAIL carpeta privada\n");
    char *png_path = g_build_filename(dir, "redact.png", NULL);
    AnnotationItem *red = ann_new(TOOL_BLUR);
    red->blur_mode = BLUR_REDACT;
    red->bounds = area;
    AnnotationItem *rarr[1] = {red};
    if (!cu_export_png(sample, full, rarr, 1, png_path)) CU_FAIL("FAIL export PNG redact\n");
    gchar *data = NULL;
    gsize dlen = 0;
    g_file_get_contents(png_path, &data, &dlen, NULL);
    char chunks[256];
    png_chunk_types((const guchar *)data, dlen, chunks, sizeof(chunks));
    const char *forbidden[5] = {"tEXt", "iTXt", "zTXt", "eXIf", "tIME"};
    for (int i = 0; i < 5; i++) {
        if (strstr(chunks, forbidden[i])) CU_FAIL("FAIL el PNG lleva %s: %s\n", forbidden[i], chunks);
    }
    GdkPixbuf *loaded = cu_pixbuf_from_png_bytes((const guchar *)data, dlen);
    g_free(data);
    g_unlink(png_path);
    g_rmdir(dir);
    g_free(png_path);
    g_free(dir);
    if (!loaded) CU_FAIL("FAIL releer PNG\n");
    int badpng = count_not_color(loaded, area, 0, 0, 0, 0);
    g_object_unref(loaded);
    if (badpng) CU_FAIL("FAIL el PNG guardado no lleva el area tapada (%d)\n", badpng);
    *off += snprintf(log + *off, 8192 - (size_t)*off, "9. Linux PNG aplanado; chunks=%s (sin texto, EXIF ni fecha) OK\n", chunks);

    /* 10. OCR sobre la imagen aplanada: no recupera el secreto */
    BlurKind modes[2] = {BLUR_REDACT, BLUR_PIXELATE};
    for (int i = 0; i < 2; i++) {
        red->blur_mode = modes[i];
        red->blur_radius_px = 18;
        GdkPixbuf *flat = cu_apply_blurs_to_crop(sample, full, rarr, 1);
        OcrOutcome o = ocr_transcribe(flat, "auto");
        g_object_unref(flat);
        bool leaked = o.text && (strstr(o.text, "sk_live") || strstr(o.text, "123456"));
        bool kept = o.text && (strstr(o.text, "Factura") || strstr(o.text, "factura"));
        *off += snprintf(log + *off, 8192 - (size_t)*off, "10%c. OCR %s: %s\n", i == 0 ? 'a' : 'b',
                         i == 0 ? "Redact" : "Pixelado", o.text ? o.text : "");
        ocr_outcome_free(&o);
        if (leaked) CU_FAIL("FAIL OCR lee el secreto tapado\n");
        if (!kept) CU_FAIL("FAIL OCR debe seguir leyendo el texto no tapado\n");
    }
    ann_free(red);
    *off += snprintf(log + *off, 8192 - (size_t)*off, "10. Linux OCR sobre imagen aplanada (por stdin): no lee el secreto OK\n");

    /* 11. Config: pixelado por defecto, migracion 1.2.0 y eleccion respetada */
    AppConfig cfg;
    config_init_defaults(&cfg);
    if (config_resolved_blur_mode(&cfg) != BLUR_PIXELATE) CU_FAIL("FAIL modo por defecto\n");
    char *cdir = cu_make_private_dir();
    if (!cdir) CU_FAIL("FAIL carpeta privada config\n");
    char *ini = g_build_filename(cdir, "config.ini", NULL);
    const char *cases[4] = {
        "[captureultra]\ndefault_blur_mode=gaussian\n",
        "[captureultra]\ndefault_blur_mode=pixelate\n",
        "[captureultra]\ndefault_blur_mode=gaussian\nblur_mode_user_set=true\n",
        "[captureultra]\ndefault_blur_mode=redact\nredact_color=dark_gray\n"};
    BlurKind expect[4] = {BLUR_PIXELATE, BLUR_PIXELATE, BLUR_GAUSSIAN, BLUR_REDACT};
    for (int i = 0; i < 4; i++) {
        g_file_set_contents(ini, cases[i], -1, NULL);
        config_load_from_file(&cfg, ini);
        if (config_resolved_blur_mode(&cfg) != expect[i]) CU_FAIL("FAIL config caso %d\n", i);
    }
    if (strcmp(config_resolved_redact_hex(&cfg), CU_REDACT_DARK_GRAY_HEX) != 0) CU_FAIL("FAIL config redact gris\n");
    g_unlink(ini);
    g_rmdir(cdir);
    g_free(ini);
    g_free(cdir);
    *off += snprintf(log + *off, 8192 - (size_t)*off, "11. Linux Config: pixelado por defecto, migracion 1.2.0 y eleccion respetada OK\n");
    return 0;
}

int cu_run_selftest(const char *report_path) {
    char log[8192];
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
    if (run_privacy_mode_tests(sample, log, &off) != 0) return 1;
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
