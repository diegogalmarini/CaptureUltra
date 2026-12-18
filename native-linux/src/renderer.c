#define _POSIX_C_SOURCE 200809L
#include "renderer.h"
#include <math.h>
#include <stdlib.h>
#include <string.h>
#include <stdio.h>
#include <unistd.h>
#include <glib/gstdio.h>
#include <gio/gio.h>

#ifndef M_PI
#define M_PI 3.14159265358979323846
#endif

void cu_parse_color(const char *hex, double *r, double *g, double *b) {
    if (hex && hex[0] == '#' && strlen(hex) == 7) {
        unsigned int v = (unsigned int)strtoul(hex + 1, NULL, 16);
        *r = ((v >> 16) & 0xFF) / 255.0;
        *g = ((v >> 8) & 0xFF) / 255.0;
        *b = (v & 0xFF) / 255.0;
        return;
    }
    *r = 242.0 / 255.0;
    *g = 92.0 / 255.0;
    *b = 5.0 / 255.0;
}

void cu_cairo_rounded_rect(cairo_t *cr, double x, double y, double w, double h, double r) {
    if (r <= 0.5) {
        cairo_rectangle(cr, x, y, w, h);
        return;
    }
    double maxr = (w < h ? w : h) * 0.5;
    if (r > maxr) r = maxr;
    cairo_new_sub_path(cr);
    cairo_arc(cr, x + w - r, y + r, r, -M_PI / 2.0, 0.0);
    cairo_arc(cr, x + w - r, y + h - r, r, 0.0, M_PI / 2.0);
    cairo_arc(cr, x + r, y + h - r, r, M_PI / 2.0, M_PI);
    cairo_arc(cr, x + r, y + r, r, M_PI, 1.5 * M_PI);
    cairo_close_path(cr);
}

static bool cmd_exists(const char *cmd) {
    char *found = g_find_program_in_path(cmd);
    if (found) { g_free(found); return true; }
    return false;
}

/* Carpeta privada (0700, nombre aleatorio) en XDG_RUNTIME_DIR, que suele estar
   en memoria (tmpfs); si no existe, en el directorio temporal. Sustituye a los
   nombres fijos en /tmp, que otros usuarios podían leer o suplantar. */
char *cu_make_private_dir(void) {
    const char *base = g_get_user_runtime_dir();
    if (!base || !g_file_test(base, G_FILE_TEST_IS_DIR)) base = g_get_tmp_dir();
    char *tmpl = g_build_filename(base, "captureultra-XXXXXX", NULL);
    if (!g_mkdtemp_full(tmpl, 0700)) {
        g_free(tmpl);
        return NULL;
    }
    return tmpl;
}

GdkPixbuf *cu_pixbuf_from_png_bytes(const guchar *data, gsize len) {
    if (!data || len == 0) return NULL;
    GdkPixbufLoader *ld = gdk_pixbuf_loader_new_with_type("png", NULL);
    if (!ld) return NULL;
    GdkPixbuf *pb = NULL;
    gboolean ok = gdk_pixbuf_loader_write(ld, data, len, NULL);
    if (gdk_pixbuf_loader_close(ld, NULL) && ok) {
        pb = gdk_pixbuf_loader_get_pixbuf(ld);
        if (pb) g_object_ref(pb);
    }
    g_object_unref(ld);
    return pb;
}

/* grim escribe el PNG por la salida estándar: la captura no toca el disco. */
static GdkPixbuf *capture_with_grim_stdout(void) {
    GError *err = NULL;
    GSubprocess *proc = g_subprocess_new(G_SUBPROCESS_FLAGS_STDOUT_PIPE | G_SUBPROCESS_FLAGS_STDERR_SILENCE,
                                         &err, "grim", "-", NULL);
    if (!proc) { g_clear_error(&err); return NULL; }
    GBytes *out = NULL;
    GdkPixbuf *pb = NULL;
    if (g_subprocess_communicate(proc, NULL, NULL, &out, NULL, &err) && g_subprocess_get_successful(proc) && out) {
        gsize len = 0;
        const guchar *data = g_bytes_get_data(out, &len);
        pb = cu_pixbuf_from_png_bytes(data, len);
    }
    if (out) g_bytes_unref(out);
    g_clear_error(&err);
    g_object_unref(proc);
    return pb;
}

/* Herramientas que solo saben escribir a un archivo: se usa una carpeta
   privada y el archivo se borra siempre, haya funcionado o no. */
static GdkPixbuf *capture_via_private_file(const char *tool) {
    char *dir = cu_make_private_dir();
    if (!dir) return NULL;
    char *path = g_build_filename(dir, "shot.png", NULL);
    GSubprocessFlags fl = G_SUBPROCESS_FLAGS_STDOUT_SILENCE | G_SUBPROCESS_FLAGS_STDERR_SILENCE;
    GError *err = NULL;
    GSubprocess *proc = NULL;
    if (strcmp(tool, "gnome-screenshot") == 0) {
        proc = g_subprocess_new(fl, &err, "gnome-screenshot", "-f", path, NULL);
    } else if (strcmp(tool, "spectacle") == 0) {
        proc = g_subprocess_new(fl, &err, "spectacle", "-b", "-n", "-f", "-o", path, NULL);
    } else if (strcmp(tool, "scrot") == 0) {
        proc = g_subprocess_new(fl, &err, "scrot", path, NULL);
    }
    GdkPixbuf *pb = NULL;
    if (proc) {
        if (g_subprocess_wait(proc, NULL, NULL) && g_subprocess_get_successful(proc) &&
            g_file_test(path, G_FILE_TEST_EXISTS)) {
            pb = gdk_pixbuf_new_from_file(path, NULL);
        }
        g_object_unref(proc);
    }
    g_clear_error(&err);
    g_unlink(path);
    g_rmdir(dir);
    g_free(path);
    g_free(dir);
    return pb;
}

GdkPixbuf *cu_capture_desktop(void) {
    const char *wayland = g_getenv("WAYLAND_DISPLAY");
    if (wayland && *wayland) {
        if (cmd_exists("grim")) {
            GdkPixbuf *pb = capture_with_grim_stdout();
            if (pb) return pb;
        }
        if (cmd_exists("gnome-screenshot")) {
            GdkPixbuf *pb = capture_via_private_file("gnome-screenshot");
            if (pb) return pb;
        }
        if (cmd_exists("spectacle")) {
            GdkPixbuf *pb = capture_via_private_file("spectacle");
            if (pb) return pb;
        }
    }

    GdkScreen *scr = gdk_screen_get_default();
    if (scr) {
        GdkWindow *root = gdk_screen_get_root_window(scr);
        if (root) {
            int w = gdk_window_get_width(root);
            int h = gdk_window_get_height(root);
            if (w > 0 && h > 0) {
                GdkPixbuf *pb = gdk_pixbuf_get_from_window(root, 0, 0, w, h);
                if (pb) return pb;
            }
        }
    }

    if (cmd_exists("scrot")) {
        GdkPixbuf *pb = capture_via_private_file("scrot");
        if (pb) return pb;
    }
    return NULL;
}

static void box_blur_h(const unsigned char *src, unsigned char *dst, int w, int h, int ch, int r) {
    int diam = r * 2 + 1;
    int stride = w * ch;
    for (int y = 0; y < h; y++) {
        int row = y * stride;
        int sum[4] = {0, 0, 0, 0};
        for (int k = -r; k <= r; k++) {
            int sx = k < 0 ? 0 : (k >= w ? w - 1 : k);
            int p = row + sx * ch;
            for (int c = 0; c < ch; c++) sum[c] += src[p + c];
        }
        for (int x = 0; x < w; x++) {
            int dp = row + x * ch;
            for (int c = 0; c < ch; c++) dst[dp + c] = (unsigned char)(sum[c] / diam);
            int addx = (x + r + 1) < w ? (x + r + 1) : (w - 1);
            int subx = (x - r) > 0 ? (x - r) : 0;
            int ap = row + addx * ch;
            int sp = row + subx * ch;
            for (int c = 0; c < ch; c++) sum[c] += src[ap + c] - src[sp + c];
        }
    }
}

static void box_blur_v(const unsigned char *src, unsigned char *dst, int w, int h, int ch, int r) {
    int diam = r * 2 + 1;
    int stride = w * ch;
    for (int x = 0; x < w; x++) {
        int col = x * ch;
        int sum[4] = {0, 0, 0, 0};
        for (int k = -r; k <= r; k++) {
            int sy = k < 0 ? 0 : (k >= h ? h - 1 : k);
            int p = sy * stride + col;
            for (int c = 0; c < ch; c++) sum[c] += src[p + c];
        }
        for (int y = 0; y < h; y++) {
            int dp = y * stride + col;
            for (int c = 0; c < ch; c++) dst[dp + c] = (unsigned char)(sum[c] / diam);
            int addy = (y + r + 1) < h ? (y + r + 1) : (h - 1);
            int suby = (y - r) > 0 ? (y - r) : 0;
            int ap = addy * stride + col;
            int sp = suby * stride + col;
            for (int c = 0; c < ch; c++) sum[c] += src[ap + c] - src[sp + c];
        }
    }
}

/* Color opaco del tapado. "#RRGGBB" o "#AARRGGBB" (el alfa se descarta);
   cualquier otro valor cae a negro. */
void cu_parse_redact_color(const char *hex, unsigned char *r, unsigned char *g, unsigned char *b) {
    *r = 0; *g = 0; *b = 0;
    if (!hex || hex[0] != '#') return;
    size_t n = strlen(hex + 1);
    const char *digits = hex + 1;
    if (n == 8) { digits += 2; n = 6; }
    if (n != 6) return;
    for (size_t i = 0; i < 6; i++) {
        if (!g_ascii_isxdigit(digits[i])) return;
    }
    unsigned int v = (unsigned int)strtoul(digits, NULL, 16);
    *r = (unsigned char)((v >> 16) & 0xFF);
    *g = (unsigned char)((v >> 8) & 0xFF);
    *b = (unsigned char)(v & 0xFF);
}

/* Bloque elegido a partir del tamaño del pincel (mismo criterio que antes). */
int cu_chosen_pixel_block(int strength, int blur_radius_px) {
    int block = blur_radius_px >= 8 ? (blur_radius_px * 3) / 4 : (strength == 1 ? 8 : (strength == 3 ? 22 : 14));
    if (block < 6) block = 6;
    if (block > 32) block = 32;
    return block;
}

/* Bloque efectivo: nunca menor que el elegido ni que un tercio del alto, para
   que una línea de texto quede como mucho en tres filas de bloques. */
int cu_effective_pixel_block(int chosen_block, int rect_height) {
    int by_height = (rect_height + 2) / 3;
    int block = chosen_block > by_height ? chosen_block : by_height;
    return block < 2 ? 2 : block;
}

void cu_apply_blur_region(GdkPixbuf *pix, CuRect region, BlurKind mode, int strength, int blur_radius_px, const char *redact_hex) {
    if (!pix) return;
    int pw = gdk_pixbuf_get_width(pix);
    int ph = gdk_pixbuf_get_height(pix);
    CuRect r = cu_clamp_rect(region, pw, ph);
    if (r.width < 2 || r.height < 2) return;

    int ch = gdk_pixbuf_get_n_channels(pix);
    int rowstride = gdk_pixbuf_get_rowstride(pix);
    unsigned char *pixels = gdk_pixbuf_get_pixels(pix);

    if (mode == BLUR_REDACT) {
        unsigned char cr_, cg_, cb_;
        cu_parse_redact_color(redact_hex, &cr_, &cg_, &cb_);
        for (int y = r.y; y < r.y + r.height; y++) {
            unsigned char *row = pixels + (size_t)y * rowstride;
            for (int x = r.x; x < r.x + r.width; x++) {
                unsigned char *p = row + (size_t)x * ch;
                p[0] = cr_; p[1] = cg_; p[2] = cb_;
                if (ch == 4) p[3] = 255;
            }
        }
        return;
    }

    if (mode == BLUR_PIXELATE) {
        /* Cada bloque es la media exacta (redondeada) de sus propios píxeles. */
        int block = cu_effective_pixel_block(cu_chosen_pixel_block(strength, blur_radius_px), r.height);
        for (int by = r.y; by < r.y + r.height; by += block) {
            int bh = (by + block <= r.y + r.height) ? block : (r.y + r.height - by);
            for (int bx = r.x; bx < r.x + r.width; bx += block) {
                int bw = (bx + block <= r.x + r.width) ? block : (r.x + r.width - bx);
                long sum[4] = {0, 0, 0, 0};
                long cnt = (long)bw * bh;
                for (int y = by; y < by + bh; y++) {
                    unsigned char *row = pixels + y * rowstride;
                    for (int x = bx; x < bx + bw; x++) {
                        int p = x * ch;
                        for (int c = 0; c < ch; c++) sum[c] += row[p + c];
                    }
                }
                unsigned char avg[4];
                for (int c = 0; c < ch; c++) avg[c] = (unsigned char)((sum[c] + cnt / 2) / cnt);
                for (int y = by; y < by + bh; y++) {
                    unsigned char *row = pixels + y * rowstride;
                    for (int x = bx; x < bx + bw; x++) {
                        int p = x * ch;
                        for (int c = 0; c < ch; c++) row[p + c] = avg[c];
                    }
                }
            }
        }
        return;
    }

    int rad = blur_radius_px >= 8 ? (blur_radius_px / 2 + 1) : (strength == 1 ? 6 : (strength == 3 ? 18 : 11));
    if (rad < 3) rad = 3;
    if (rad > 28) rad = 28;
    int max_dim = r.width > r.height ? r.width : r.height;
    if (rad > max_dim) rad = max_dim;

    size_t roi_bytes = (size_t)r.width * r.height * ch;
    unsigned char *a = (unsigned char *)malloc(roi_bytes);
    unsigned char *b = (unsigned char *)malloc(roi_bytes);
    for (int y = 0; y < r.height; y++) {
        memcpy(a + (size_t)y * r.width * ch, pixels + (size_t)(r.y + y) * rowstride + r.x * ch, (size_t)r.width * ch);
    }
    for (int pass = 0; pass < 3; pass++) {
        box_blur_h(a, b, r.width, r.height, ch, rad);
        box_blur_v(b, a, r.width, r.height, ch, rad);
    }
    for (int y = 0; y < r.height; y++) {
        memcpy(pixels + (size_t)(r.y + y) * rowstride + r.x * ch, a + (size_t)y * r.width * ch, (size_t)r.width * ch);
    }
    free(a);
    free(b);
}

GdkPixbuf *cu_apply_blurs_to_crop(GdkPixbuf *base, CuRect crop, AnnotationItem **anns, int count) {
    if (!base) return NULL;
    CuRect c = cu_clamp_rect(crop, gdk_pixbuf_get_width(base), gdk_pixbuf_get_height(base));
    if (c.width < 1 || c.height < 1) return NULL;
    GdkPixbuf *sub = gdk_pixbuf_new_subpixbuf(base, c.x, c.y, c.width, c.height);
    GdkPixbuf *copy = gdk_pixbuf_copy(sub);
    g_object_unref(sub);
    if (!copy) return NULL;

    for (int i = 0; i < count; i++) {
        if (anns[i] && anns[i]->kind == TOOL_BLUR) {
            CuRect local = anns[i]->bounds;
            local.x -= c.x;
            local.y -= c.y;
            cu_apply_blur_region(copy, local, anns[i]->blur_mode, anns[i]->strength, anns[i]->blur_radius_px,
                                 anns[i]->redact_color_hex);
        }
    }
    return copy;
}

void cu_draw_vector_annotation(cairo_t *cr, const AnnotationItem *ann, double offset_x, double offset_y) {
    if (!cr || !ann || ann->kind == TOOL_BLUR || ann->kind == TOOL_SELECT) return;
    double r, g, b;
    cu_parse_color(ann->color_hex, &r, &g, &b);
    double lw = ann->stroke_width_px >= 2 ? ann->stroke_width_px : (ann->strength == 1 ? 3.0 : (ann->strength == 3 ? 11.0 : 6.0));

    cairo_save(cr);
    cairo_set_source_rgb(cr, r, g, b);
    cairo_set_line_width(cr, lw);
    cairo_set_line_cap(cr, CAIRO_LINE_CAP_ROUND);
    cairo_set_line_join(cr, CAIRO_LINE_JOIN_ROUND);

    if (ann->kind == TOOL_LINE) {
        cairo_move_to(cr, ann->start.x - offset_x, ann->start.y - offset_y);
        cairo_line_to(cr, ann->end.x - offset_x, ann->end.y - offset_y);
        cairo_stroke(cr);
    } else if (ann->kind == TOOL_ARROW) {
        double x1 = ann->start.x - offset_x, y1 = ann->start.y - offset_y;
        double x2 = ann->end.x - offset_x, y2 = ann->end.y - offset_y;
        double dx = x2 - x1, dy = y2 - y1;
        double len = hypot(dx, dy);
        if (len >= 2.0) {
            double head_len = fmin(fmax(14.0, lw * 3.6), len * 0.55);
            double head_hw = head_len * 0.48;
            double ux = dx / len, uy = dy / len;
            double px = -uy, py = ux;
            cairo_move_to(cr, x1, y1);
            cairo_line_to(cr, x2 - ux * head_len * 0.72, y2 - uy * head_len * 0.72);
            cairo_stroke(cr);

            double bcx = x2 - ux * head_len, bcy = y2 - uy * head_len;
            cairo_move_to(cr, x2, y2);
            cairo_line_to(cr, bcx + px * head_hw, bcy + py * head_hw);
            cairo_line_to(cr, x2 - ux * head_len * 0.78, y2 - uy * head_len * 0.78);
            cairo_line_to(cr, bcx - px * head_hw, bcy - py * head_hw);
            cairo_close_path(cr);
            cairo_fill(cr);
        }
    } else if (ann->kind == TOOL_RECT) {
        double rx = ann->bounds.x - offset_x, ry = ann->bounds.y - offset_y;
        double rw = ann->bounds.width, rh = ann->bounds.height;
        if (rw >= 2 && rh >= 2) {
            double rad = fmin(6.0, fmin(rw * 0.25, rh * 0.25));
            cu_cairo_rounded_rect(cr, rx, ry, rw, rh, rad);
            cairo_stroke(cr);
        }
    } else if (ann->kind == TOOL_FREEHAND && ann->point_count >= 2) {
        cairo_move_to(cr, ann->points[0].x - offset_x, ann->points[0].y - offset_y);
        for (int i = 1; i < ann->point_count; i++) {
            cairo_line_to(cr, ann->points[i].x - offset_x, ann->points[i].y - offset_y);
        }
        cairo_stroke(cr);
    } else if (ann->kind == TOOL_TEXT && ann->text_value && *ann->text_value) {
        double fsize = ann->stroke_width_px >= 2 ? fmax(12.0, fmin(48.0, 12.0 + ann->stroke_width_px * 2.0)) : 20.0;
        cairo_select_font_face(cr, "Sans", CAIRO_FONT_SLANT_NORMAL, CAIRO_FONT_WEIGHT_BOLD);
        cairo_set_font_size(cr, fsize);
        double tx = ann->start.x - offset_x;
        double ty = ann->start.y - offset_y;
        cairo_set_source_rgba(cr, 0, 0, 0, 0.55);
        cairo_move_to(cr, tx + 1.5, ty + 1.5);
        cairo_show_text(cr, ann->text_value);
        cairo_set_source_rgb(cr, r, g, b);
        cairo_move_to(cr, tx, ty);
        cairo_show_text(cr, ann->text_value);
    }
    cairo_restore(cr);
}

cairo_surface_t *cu_cairo_surface_from_pixbuf(GdkPixbuf *pix) {
    if (!pix) return NULL;
    int w = gdk_pixbuf_get_width(pix);
    int h = gdk_pixbuf_get_height(pix);
    int ch = gdk_pixbuf_get_n_channels(pix);
    int pstride = gdk_pixbuf_get_rowstride(pix);
    const unsigned char *src = gdk_pixbuf_get_pixels(pix);

    cairo_surface_t *surf = cairo_image_surface_create(CAIRO_FORMAT_ARGB32, w, h);
    if (cairo_surface_status(surf) != CAIRO_STATUS_SUCCESS) {
        cairo_surface_destroy(surf);
        return NULL;
    }
    int cstride = cairo_image_surface_get_stride(surf);
    unsigned char *dst = cairo_image_surface_get_data(surf);
    for (int y = 0; y < h; y++) {
        const unsigned char *srow = src + y * pstride;
        guint32 *drow = (guint32 *)(dst + y * cstride);
        for (int x = 0; x < w; x++) {
            const unsigned char *p = srow + x * ch;
            unsigned int r = p[0], g = p[1], b = p[2], a = (ch >= 4) ? p[3] : 255u;
            if (a < 255u) {
                r = (r * a + 127u) / 255u;
                g = (g * a + 127u) / 255u;
                b = (b * a + 127u) / 255u;
            }
            drow[x] = (a << 24) | (r << 16) | (g << 8) | b;
        }
    }
    cairo_surface_mark_dirty(surf);
    return surf;
}

GdkPixbuf *cu_pixbuf_from_cairo_surface(cairo_surface_t *surf) {
    if (!surf) return NULL;
    cairo_surface_flush(surf);
    int w = cairo_image_surface_get_width(surf);
    int h = cairo_image_surface_get_height(surf);
    int cstride = cairo_image_surface_get_stride(surf);
    const unsigned char *src = cairo_image_surface_get_data(surf);
    if (!src || w <= 0 || h <= 0) return NULL;

    GdkPixbuf *pix = gdk_pixbuf_new(GDK_COLORSPACE_RGB, TRUE, 8, w, h);
    if (!pix) return NULL;
    int pstride = gdk_pixbuf_get_rowstride(pix);
    unsigned char *dst = gdk_pixbuf_get_pixels(pix);
    for (int y = 0; y < h; y++) {
        const guint32 *srow = (const guint32 *)(src + y * cstride);
        unsigned char *drow = dst + y * pstride;
        for (int x = 0; x < w; x++) {
            guint32 px = srow[x];
            unsigned int a = (px >> 24) & 0xFFu;
            unsigned int r = (px >> 16) & 0xFFu;
            unsigned int g = (px >> 8) & 0xFFu;
            unsigned int b = px & 0xFFu;
            if (a > 0u && a < 255u) {
                r = (r * 255u + a / 2u) / a; if (r > 255u) r = 255u;
                g = (g * 255u + a / 2u) / a; if (g > 255u) g = 255u;
                b = (b * 255u + a / 2u) / a; if (b > 255u) b = 255u;
            }
            drow[x * 4 + 0] = (unsigned char)r;
            drow[x * 4 + 1] = (unsigned char)g;
            drow[x * 4 + 2] = (unsigned char)b;
            drow[x * 4 + 3] = (unsigned char)a;
        }
    }
    return pix;
}

GdkPixbuf *cu_render_annotated(GdkPixbuf *base, CuRect crop, AnnotationItem **anns, int count) {
    GdkPixbuf *blurred = cu_apply_blurs_to_crop(base, crop, anns, count);
    if (!blurred) return NULL;
    CuRect c = cu_clamp_rect(crop, gdk_pixbuf_get_width(base), gdk_pixbuf_get_height(base));
    cairo_surface_t *surf = cu_cairo_surface_from_pixbuf(blurred);
    g_object_unref(blurred);
    if (!surf) return NULL;

    cairo_t *cr = cairo_create(surf);
    for (int i = 0; i < count; i++) {
        cu_draw_vector_annotation(cr, anns[i], (double)c.x, (double)c.y);
    }
    cairo_destroy(cr);

    GdkPixbuf *out = cu_pixbuf_from_cairo_surface(surf);
    cairo_surface_destroy(surf);
    return out;
}

bool cu_export_png(GdkPixbuf *base, CuRect crop, AnnotationItem **anns, int count, const char *path) {
    if (!path) return false;
    char *dir = g_path_get_dirname(path);
    g_mkdir_with_parents(dir, 0755);
    g_free(dir);
    GdkPixbuf *rendered = cu_render_annotated(base, crop, anns, count);
    if (!rendered) return false;
    gboolean ok = gdk_pixbuf_save(rendered, path, "png", NULL, NULL);
    g_object_unref(rendered);
    return ok == TRUE;
}
