#define _POSIX_C_SOURCE 200809L
#include "overlay.h"
#include "renderer.h"
#include "ocr.h"
#include "transcription.h"
#include "i18n.h"
#include <gdk/gdkkeysyms.h>
#include <math.h>
#include <stdlib.h>
#include <string.h>
#include <stdio.h>
#include <time.h>

#ifndef M_PI
#define M_PI 3.14159265358979323846
#endif

static const char *PALETTE_HEX[6] = {"#F25C05", "#EF4444", "#F59E0B", "#10B981", "#2563EB", "#18181B"};

typedef struct {
    AppConfig *cfg;
    GdkPixbuf *desktop;
    GdkPixbuf *blur_preview;
    char blur_cache_key[128];

    GtkWidget *win;
    GtkWidget *fixed;
    GtkWidget *area;
    GtkWidget *entry;
    int screen_w;
    int screen_h;

    bool keep_alive;
    bool auto_transcribe;
    bool ocr_sub_mode;
    CuRect ocr_sub_rect;

    bool has_selection;
    CuRect selection;
    CuRect orig_selection;

    char drag_mode[32];
    CuPoint drag_origin;

    AnnotationItem **anns;
    int ann_count;
    int ann_cap;
    AnnotationItem **redo;
    int redo_count;
    int redo_cap;

    AnnotationItem *active;
    AnnotationItem *selected;
    AnnotationItem *orig_snap;
    AnnotationItem *editing_text;
    CuPoint text_anchor;

    ToolKind current_tool;
    char current_color[16];
    int current_size;
    int stroke_px;
    int blur_rad_px;
    BlurKind blur_mode;

    bool show_popover;
    bool show_width_preview;
    CuPoint last_mouse;
    guint width_timer_id;

    CuRect tools_bar;
    CuRect actions_bar;
    CuRect popover_bar;
} OverlayState;

static void overlay_position_bars(OverlayState *st);
static void overlay_close(OverlayState *st, bool quit_if_standalone);
static void overlay_relaunch_ocr(void);

static AppConfig *g_last_cfg = NULL;
static bool g_last_keep = false;

static void overlay_relaunch_ocr(void) {
    if (g_last_cfg) cu_start_capture_session(g_last_cfg, true, g_last_keep);
}

static void add_ann(OverlayState *st, AnnotationItem *item) {
    if (st->ann_count >= st->ann_cap) {
        st->ann_cap = st->ann_cap == 0 ? 16 : st->ann_cap * 2;
        st->anns = (AnnotationItem **)realloc(st->anns, (size_t)st->ann_cap * sizeof(AnnotationItem *));
    }
    st->anns[st->ann_count++] = item;
}

static void push_redo(OverlayState *st, AnnotationItem *item) {
    if (st->redo_count >= st->redo_cap) {
        st->redo_cap = st->redo_cap == 0 ? 16 : st->redo_cap * 2;
        st->redo = (AnnotationItem **)realloc(st->redo, (size_t)st->redo_cap * sizeof(AnnotationItem *));
    }
    st->redo[st->redo_count++] = item;
}

static void clear_redo(OverlayState *st) {
    for (int i = 0; i < st->redo_count; i++) ann_free(st->redo[i]);
    st->redo_count = 0;
}

static void invalidate_blur(OverlayState *st) {
    if (st->blur_preview) { g_object_unref(st->blur_preview); st->blur_preview = NULL; }
    st->blur_cache_key[0] = '\0';
}

static GdkPixbuf *get_blur_preview(OverlayState *st) {
    if (!st->desktop || !st->has_selection || st->selection.width < 2 || st->selection.height < 2) return NULL;
    int blur_n = 0;
    AnnotationItem *tmp[64];
    for (int i = 0; i < st->ann_count && blur_n < 63; i++) {
        if (st->anns[i]->kind == TOOL_BLUR) tmp[blur_n++] = st->anns[i];
    }
    if (st->active && st->active->kind == TOOL_BLUR && st->active->bounds.width >= 2 && st->active->bounds.height >= 2 && blur_n < 64) {
        tmp[blur_n++] = st->active;
    }
    if (blur_n == 0) return NULL;
    /* La clave cubre todo lo que cambia el resultado: antes solo usaba la
       esquina del último rectángulo, así que al arrastrar (o al cambiar de
       modo) la vista previa no se rehacía hasta soltar el ratón. */
    guint32 h = 2166136261u;
    for (int i = 0; i < blur_n; i++) {
        const AnnotationItem *b = tmp[i];
        int vals[7] = {b->bounds.x, b->bounds.y, b->bounds.width, b->bounds.height,
                       (int)b->blur_mode, b->strength, b->blur_radius_px};
        for (int k = 0; k < 7; k++) { h ^= (guint32)vals[k]; h *= 16777619u; }
        for (const char *c = b->redact_color_hex; *c; c++) { h ^= (guint32)(unsigned char)*c; h *= 16777619u; }
    }
    char key[128];
    snprintf(key, sizeof(key), "%d,%d,%d,%d:%d:%08x",
        st->selection.x, st->selection.y, st->selection.width, st->selection.height,
        blur_n, (unsigned int)h);
    if (strcmp(key, st->blur_cache_key) == 0 && st->blur_preview) return st->blur_preview;
    invalidate_blur(st);
    st->blur_preview = cu_apply_blurs_to_crop(st->desktop, st->selection, tmp, blur_n);
    snprintf(st->blur_cache_key, sizeof(st->blur_cache_key), "%s", key);
    return st->blur_preview;
}

static CuPoint clamp_sel(const OverlayState *st, int x, int y) {
    CuPoint p = {x, y};
    if (!st->has_selection) return p;
    if (p.x < st->selection.x) p.x = st->selection.x;
    if (p.x > st->selection.x + st->selection.width) p.x = st->selection.x + st->selection.width;
    if (p.y < st->selection.y) p.y = st->selection.y;
    if (p.y > st->selection.y + st->selection.height) p.y = st->selection.y + st->selection.height;
    return p;
}

static CuPoint snap45(CuPoint orig, CuPoint target) {
    double dx = target.x - orig.x, dy = target.y - orig.y;
    double len = hypot(dx, dy);
    if (len < 2.0) return target;
    double snapped = round(atan2(dy, dx) / (M_PI / 4.0)) * (M_PI / 4.0);
    CuPoint out = {orig.x + (int)lround(cos(snapped) * len), orig.y + (int)lround(sin(snapped) * len)};
    return out;
}

static double dist_pt_seg(int px, int py, CuPoint a, CuPoint b) {
    double dx = b.x - a.x, dy = b.y - a.y;
    double lsq = dx * dx + dy * dy;
    if (lsq < 1.0) return hypot(px - a.x, py - a.y);
    double t = ((px - a.x) * dx + (py - a.y) * dy) / lsq;
    if (t < 0) t = 0; else if (t > 1) t = 1;
    return hypot(px - (a.x + t * dx), py - (a.y + t * dy));
}

static AnnotationItem *hit_test_top_ann(const OverlayState *st, int x, int y) {
    for (int i = st->ann_count - 1; i >= 0; i--) {
        AnnotationItem *a = st->anns[i];
        double tol = fmax(10.0, a->stroke_width_px / 2.0 + 6.0);
        if (a->kind == TOOL_BLUR) {
            CuRect inf = {a->bounds.x - 4, a->bounds.y - 4, a->bounds.width + 8, a->bounds.height + 8};
            if (cu_rect_contains(inf, x, y)) return a;
        } else if (a->kind == TOOL_RECT) {
            int t = (int)tol;
            CuRect outer = {a->bounds.x - t, a->bounds.y - t, a->bounds.width + 2 * t, a->bounds.height + 2 * t};
            if (!cu_rect_contains(outer, x, y)) continue;
            if (st->current_tool == TOOL_SELECT) return a;
            CuRect inner = {a->bounds.x + t, a->bounds.y + t, a->bounds.width - 2 * t, a->bounds.height - 2 * t};
            if (inner.width > 4 && inner.height > 4 && cu_rect_contains(inner, x, y)) continue;
            return a;
        } else if (a->kind == TOOL_ARROW || a->kind == TOOL_LINE) {
            if (dist_pt_seg(x, y, a->start, a->end) <= tol) return a;
        } else if (a->kind == TOOL_FREEHAND) {
            for (int j = 1; j < a->point_count; j++) {
                if (dist_pt_seg(x, y, a->points[j - 1], a->points[j]) <= tol) return a;
            }
        } else if (a->kind == TOOL_TEXT) {
            CuRect vb = ann_visual_bounds(a);
            CuRect inf = {vb.x - 6, vb.y - 6, vb.width + 12, vb.height + 12};
            if (cu_rect_contains(inf, x, y)) return a;
        }
    }
    return NULL;
}

static const char *hit_test_sel_handle(const OverlayState *st, int x, int y) {
    if (!st->has_selection) return NULL;
    static const char *names[8] = {"tl", "t", "tr", "r", "br", "b", "bl", "l"};
    CuRect r = st->selection;
    int cx = r.x + r.width / 2, cy = r.y + r.height / 2;
    int hx[8] = {r.x, cx, r.x + r.width, r.x + r.width, r.x + r.width, cx, r.x, r.x};
    int hy[8] = {r.y, r.y, r.y, cy, r.y + r.height, r.y + r.height, r.y + r.height, cy};
    for (int i = 0; i < 8; i++) {
        if (abs(x - hx[i]) <= 8 && abs(y - hy[i]) <= 8) return names[i];
    }
    return NULL;
}

static const char *hit_test_ann_handle(const OverlayState *st, int x, int y) {
    AnnotationItem *a = st->selected;
    if (!a) return NULL;
    if (a->kind == TOOL_RECT || a->kind == TOOL_BLUR) {
        static const char *names[4] = {"tl", "tr", "bl", "br"};
        int hx[4] = {a->bounds.x, a->bounds.x + a->bounds.width, a->bounds.x, a->bounds.x + a->bounds.width};
        int hy[4] = {a->bounds.y, a->bounds.y, a->bounds.y + a->bounds.height, a->bounds.y + a->bounds.height};
        for (int i = 0; i < 4; i++) {
            if (abs(x - hx[i]) <= 8 && abs(y - hy[i]) <= 8) return names[i];
        }
    } else if (a->kind == TOOL_ARROW || a->kind == TOOL_LINE) {
        if (abs(x - a->start.x) <= 9 && abs(y - a->start.y) <= 9) return "start";
        if (abs(x - a->end.x) <= 9 && abs(y - a->end.y) <= 9) return "end";
    }
    return NULL;
}

/* Barra vertical: una casilla por herramienta y una por cada modo de
   privacidad (pixelado, tapado, gaussiano); las tres activan TOOL_BLUR. */
typedef struct { ToolKind tool; int blur_mode; const char *glyph; } ToolSlot;
#define N_TOOL_SLOTS 9
static const ToolSlot TOOL_SLOTS[N_TOOL_SLOTS] = {
    {TOOL_SELECT, -1, "select"}, {TOOL_FREEHAND, -1, "freehand"}, {TOOL_LINE, -1, "line"},
    {TOOL_ARROW, -1, "arrow"}, {TOOL_RECT, -1, "rect"},
    {TOOL_BLUR, BLUR_PIXELATE, "pixelate"}, {TOOL_BLUR, BLUR_REDACT, "redact"}, {TOOL_BLUR, BLUR_GAUSSIAN, "gauss"},
    {TOOL_TEXT, -1, "text"}
};
/* Desplazamientos dentro de la barra, contados desde tools_bar.y + 6 */
#define TOOLS_SWATCH_Y (N_TOOL_SLOTS * 37 + 8)
#define TOOLS_UNDO_Y   (TOOLS_SWATCH_Y + 29)

static void overlay_position_bars(OverlayState *st) {
    if (!st->has_selection || st->selection.width < 8 || st->selection.height < 8) {
        st->tools_bar = (CuRect){0, 0, 0, 0};
        st->actions_bar = (CuRect){0, 0, 0, 0};
        st->show_popover = false;
        return;
    }
    int gap = 6;
    int tw = 44, th = TOOLS_UNDO_Y + 40;
    int aw = 158, ah = 44;

    int ax = st->selection.x + st->selection.width - aw;
    if (ax < 6) ax = 6;
    if (ax + aw > st->screen_w - 6) ax = st->screen_w - aw - 6;

    int ay;
    if (st->selection.y + st->selection.height + gap + ah <= st->screen_h - 6)
        ay = st->selection.y + st->selection.height + gap;
    else if (st->selection.y - gap - ah >= 6)
        ay = st->selection.y - gap - ah;
    else
        ay = st->selection.y + st->selection.height - ah - 6;

    int tx;
    if (st->selection.x + st->selection.width + gap + tw <= st->screen_w - 6)
        tx = st->selection.x + st->selection.width + gap;
    else if (st->selection.x - gap - tw >= 6)
        tx = st->selection.x - gap - tw;
    else
        tx = st->selection.x + st->selection.width - gap - tw;

    int ty = st->selection.y + st->selection.height - th;
    if (ty < 6) ty = 6;
    if (ty + th > st->screen_h - 6) ty = st->screen_h - th - 6;
    if (!(tx + tw < ax || tx > ax + aw || ty + th < ay || ty > ay + ah)) {
        ty = ay - th - gap;
        if (ty < 6) ty = 6;
    }

    st->tools_bar = (CuRect){tx, ty, tw, th};
    st->actions_bar = (CuRect){ax, ay, aw, ah};
}

static void draw_glass_capsule(cairo_t *cr, CuRect r) {
    cairo_set_source_rgba(cr, 0.06, 0.09, 0.16, 0.16);
    cu_cairo_rounded_rect(cr, r.x - 1, r.y + 2, r.width + 2, r.height + 2, 13.0);
    cairo_fill(cr);

    cairo_set_source_rgba(cr, 0.98, 0.97, 0.96, 0.90);
    cu_cairo_rounded_rect(cr, r.x, r.y, r.width, r.height, 12.0);
    cairo_fill(cr);

    cairo_set_source_rgba(cr, 0.11, 0.10, 0.09, 0.28);
    cairo_set_line_width(cr, 1.1);
    cu_cairo_rounded_rect(cr, r.x + 0.5, r.y + 0.5, r.width - 1.0, r.height - 1.0, 12.0);
    cairo_stroke(cr);
}

static void draw_glyph(cairo_t *cr, const char *name, double bx, double by, double sz, double r, double g, double b, bool active_pill) {
    if (active_pill) {
        cairo_set_source_rgba(cr, 242/255.0, 92/255.0, 5/255.0, 0.96);
        cu_cairo_rounded_rect(cr, bx + 2, by + 2, sz - 4, sz - 4, 8.0);
        cairo_fill(cr);
        cairo_set_source_rgb(cr, 1, 1, 1);
    } else {
        cairo_set_source_rgb(cr, r, g, b);
    }
    cairo_set_line_width(cr, 1.8);
    cairo_set_line_cap(cr, CAIRO_LINE_CAP_ROUND);
    cairo_set_line_join(cr, CAIRO_LINE_JOIN_ROUND);

    if (strcmp(name, "select") == 0) {
        cairo_move_to(cr, bx + sz * 0.28, by + sz * 0.18);
        cairo_line_to(cr, bx + sz * 0.28, by + sz * 0.78);
        cairo_line_to(cr, bx + sz * 0.44, by + sz * 0.62);
        cairo_line_to(cr, bx + sz * 0.57, by + sz * 0.83);
        cairo_line_to(cr, bx + sz * 0.67, by + sz * 0.78);
        cairo_line_to(cr, bx + sz * 0.54, by + sz * 0.57);
        cairo_line_to(cr, bx + sz * 0.74, by + sz * 0.57);
        cairo_close_path(cr);
        cairo_stroke(cr);
    } else if (strcmp(name, "freehand") == 0) {
        cairo_move_to(cr, bx + sz * 0.68, by + sz * 0.20);
        cairo_line_to(cr, bx + sz * 0.80, by + sz * 0.32);
        cairo_line_to(cr, bx + sz * 0.36, by + sz * 0.76);
        cairo_line_to(cr, bx + sz * 0.20, by + sz * 0.80);
        cairo_line_to(cr, bx + sz * 0.24, by + sz * 0.64);
        cairo_close_path(cr);
        cairo_stroke(cr);
    } else if (strcmp(name, "line") == 0) {
        cairo_move_to(cr, bx + sz * 0.24, by + sz * 0.76);
        cairo_line_to(cr, bx + sz * 0.76, by + sz * 0.24);
        cairo_stroke(cr);
    } else if (strcmp(name, "arrow") == 0) {
        cairo_move_to(cr, bx + sz * 0.24, by + sz * 0.76);
        cairo_line_to(cr, bx + sz * 0.74, by + sz * 0.26);
        cairo_stroke(cr);
        cairo_move_to(cr, bx + sz * 0.42, by + sz * 0.26);
        cairo_line_to(cr, bx + sz * 0.74, by + sz * 0.26);
        cairo_line_to(cr, bx + sz * 0.74, by + sz * 0.58);
        cairo_stroke(cr);
    } else if (strcmp(name, "rect") == 0) {
        cu_cairo_rounded_rect(cr, bx + sz * 0.22, by + sz * 0.26, sz * 0.56, sz * 0.48, 3.0);
        cairo_stroke(cr);
    } else if (strcmp(name, "blur") == 0 || strcmp(name, "gauss") == 0) {
        cairo_arc(cr, bx + sz * 0.50, by + sz * 0.58, sz * 0.22, 0, M_PI);
        cairo_line_to(cr, bx + sz * 0.50, by + sz * 0.20);
        cairo_close_path(cr);
        cairo_stroke(cr);
        cairo_move_to(cr, bx + sz * 0.41, by + sz * 0.60); cairo_line_to(cr, bx + sz * 0.59, by + sz * 0.60);
        cairo_move_to(cr, bx + sz * 0.44, by + sz * 0.70); cairo_line_to(cr, bx + sz * 0.56, by + sz * 0.70);
        cairo_stroke(cr);
    } else if (strcmp(name, "pixelate") == 0) {
        double cell = sz * 0.15, gap = sz * 0.03, x0 = bx + sz * 0.255, y0 = by + sz * 0.255;
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 3; c++) {
                cairo_rectangle(cr, x0 + c * (cell + gap), y0 + r * (cell + gap), cell, cell);
                if ((r + c) % 2 == 0) cairo_fill(cr);
                else { cairo_set_line_width(cr, 1.0); cairo_stroke(cr); cairo_set_line_width(cr, 1.8); }
            }
    } else if (strcmp(name, "redact") == 0) {
        cairo_move_to(cr, bx + sz * 0.24, by + sz * 0.27); cairo_line_to(cr, bx + sz * 0.60, by + sz * 0.27);
        cairo_move_to(cr, bx + sz * 0.24, by + sz * 0.73); cairo_line_to(cr, bx + sz * 0.68, by + sz * 0.73);
        cairo_stroke(cr);
        cu_cairo_rounded_rect(cr, bx + sz * 0.20, by + sz * 0.39, sz * 0.60, sz * 0.22, 2.0);
        cairo_fill(cr);
    } else if (strcmp(name, "text") == 0) {
        cairo_move_to(cr, bx + sz * 0.24, by + sz * 0.25); cairo_line_to(cr, bx + sz * 0.76, by + sz * 0.25);
        cairo_move_to(cr, bx + sz * 0.50, by + sz * 0.25); cairo_line_to(cr, bx + sz * 0.50, by + sz * 0.76);
        cairo_move_to(cr, bx + sz * 0.38, by + sz * 0.76); cairo_line_to(cr, bx + sz * 0.62, by + sz * 0.76);
        cairo_stroke(cr);
    } else if (strcmp(name, "undo") == 0) {
        cairo_arc(cr, bx + sz * 0.54, by + sz * 0.57, sz * 0.19, -M_PI / 2.0, M_PI / 2.0);
        cairo_stroke(cr);
        cairo_move_to(cr, bx + sz * 0.24, by + sz * 0.38); cairo_line_to(cr, bx + sz * 0.54, by + sz * 0.38);
        cairo_move_to(cr, bx + sz * 0.24, by + sz * 0.38); cairo_line_to(cr, bx + sz * 0.36, by + sz * 0.26);
        cairo_move_to(cr, bx + sz * 0.24, by + sz * 0.38); cairo_line_to(cr, bx + sz * 0.36, by + sz * 0.50);
        cairo_stroke(cr);
    } else if (strcmp(name, "ocr") == 0) {
        double m = sz * 0.20, seg = sz * 0.16;
        cairo_move_to(cr, bx + m, by + m + seg); cairo_line_to(cr, bx + m, by + m); cairo_line_to(cr, bx + m + seg, by + m);
        cairo_move_to(cr, bx + sz - m - seg, by + m); cairo_line_to(cr, bx + sz - m, by + m); cairo_line_to(cr, bx + sz - m, by + m + seg);
        cairo_move_to(cr, bx + m, by + sz - m - seg); cairo_line_to(cr, bx + m, by + sz - m); cairo_line_to(cr, bx + m + seg, by + sz - m);
        cairo_move_to(cr, bx + sz - m - seg, by + sz - m); cairo_line_to(cr, bx + sz - m, by + sz - m); cairo_line_to(cr, bx + sz - m, by + sz - m - seg);
        cairo_move_to(cr, bx + sz * 0.33, by + sz * 0.40); cairo_line_to(cr, bx + sz * 0.67, by + sz * 0.40);
        cairo_move_to(cr, bx + sz * 0.33, by + sz * 0.52); cairo_line_to(cr, bx + sz * 0.67, by + sz * 0.52);
        cairo_move_to(cr, bx + sz * 0.33, by + sz * 0.64); cairo_line_to(cr, bx + sz * 0.54, by + sz * 0.64);
        cairo_stroke(cr);
    } else if (strcmp(name, "copy") == 0) {
        cu_cairo_rounded_rect(cr, bx + sz * 0.34, by + sz * 0.34, sz * 0.44, sz * 0.44, 2.5);
        cairo_stroke(cr);
        cairo_move_to(cr, bx + sz * 0.22, by + sz * 0.62); cairo_line_to(cr, bx + sz * 0.22, by + sz * 0.22); cairo_line_to(cr, bx + sz * 0.62, by + sz * 0.22);
        cairo_stroke(cr);
    } else if (strcmp(name, "save") == 0) {
        cairo_move_to(cr, bx + sz * 0.50, by + sz * 0.20); cairo_line_to(cr, bx + sz * 0.50, by + sz * 0.62);
        cairo_move_to(cr, bx + sz * 0.35, by + sz * 0.47); cairo_line_to(cr, bx + sz * 0.50, by + sz * 0.62); cairo_line_to(cr, bx + sz * 0.65, by + sz * 0.47);
        cairo_move_to(cr, bx + sz * 0.22, by + sz * 0.70); cairo_line_to(cr, bx + sz * 0.22, by + sz * 0.78); cairo_line_to(cr, bx + sz * 0.78, by + sz * 0.78); cairo_line_to(cr, bx + sz * 0.78, by + sz * 0.70);
        cairo_stroke(cr);
    } else if (strcmp(name, "close") == 0) {
        cairo_move_to(cr, bx + sz * 0.28, by + sz * 0.28); cairo_line_to(cr, bx + sz * 0.72, by + sz * 0.72);
        cairo_move_to(cr, bx + sz * 0.72, by + sz * 0.28); cairo_line_to(cr, bx + sz * 0.28, by + sz * 0.72);
        cairo_stroke(cr);
    }
}

static gboolean on_draw(GtkWidget *widget, cairo_t *cr, gpointer data) {
    (void)widget;
    OverlayState *st = (OverlayState *)data;
    if (!st->desktop) return FALSE;

    gdk_cairo_set_source_pixbuf(cr, st->desktop, 0, 0);
    cairo_paint(cr);

    cairo_set_source_rgba(cr, 0, 0, 0, 0.48);
    if (!st->has_selection || st->selection.width < 2 || st->selection.height < 2) {
        cairo_rectangle(cr, 0, 0, st->screen_w, st->screen_h);
        cairo_fill(cr);
        const char *msg = st->auto_transcribe
            ? i18n_t("banner_ocr_start")
            : i18n_t("banner_drag_hint");
        cairo_select_font_face(cr, "Sans", CAIRO_FONT_SLANT_NORMAL, CAIRO_FONT_WEIGHT_BOLD);
        cairo_set_font_size(cr, 13.0);
        cairo_text_extents_t ext;
        cairo_text_extents(cr, msg, &ext);
        double bw = ext.width + 40.0;
        if (bw < 460.0) bw = 460.0;
        double bh = 36, bx = (st->screen_w - bw) / 2.0, by = 20;
        if (st->auto_transcribe) cairo_set_source_rgba(cr, 154/255.0, 52/255.0, 18/255.0, 0.94);
        else cairo_set_source_rgba(cr, 24/255.0, 24/255.0, 27/255.0, 0.90);
        cu_cairo_rounded_rect(cr, bx, by, bw, bh, 8.0);
        cairo_fill(cr);
        cairo_set_source_rgb(cr, 1, 1, 1);
        cairo_move_to(cr, bx + (bw - ext.width) / 2.0 - ext.x_bearing, by + 23);
        cairo_show_text(cr, msg);
        return FALSE;
    }

    CuRect s = st->selection;
    cairo_rectangle(cr, 0, 0, st->screen_w, s.y);
    cairo_rectangle(cr, 0, s.y + s.height, st->screen_w, st->screen_h - (s.y + s.height));
    cairo_rectangle(cr, 0, s.y, s.x, s.height);
    cairo_rectangle(cr, s.x + s.width, s.y, st->screen_w - (s.x + s.width), s.height);
    cairo_fill(cr);

    GdkPixbuf *bprev = get_blur_preview(st);
    if (bprev) {
        gdk_cairo_set_source_pixbuf(cr, bprev, s.x, s.y);
        cairo_rectangle(cr, s.x, s.y, s.width, s.height);
        cairo_fill(cr);
    }

    cairo_save(cr);
    cairo_rectangle(cr, s.x, s.y, s.width, s.height);
    cairo_clip(cr);
    for (int i = 0; i < st->ann_count; i++) cu_draw_vector_annotation(cr, st->anns[i], 0, 0);
    if (st->active) {
        if (st->active->kind == TOOL_BLUR) {
            cairo_set_source_rgba(cr, 56/255.0, 189/255.0, 248/255.0, 1.0);
            cairo_set_line_width(cr, 1.5);
            cairo_rectangle(cr, st->active->bounds.x, st->active->bounds.y, st->active->bounds.width, st->active->bounds.height);
            cairo_stroke(cr);
        } else {
            cu_draw_vector_annotation(cr, st->active, 0, 0);
        }
    }
    cairo_restore(cr);

    cairo_set_source_rgba(cr, 0, 0, 0, 0.72);
    cairo_set_line_width(cr, 1.0);
    cairo_rectangle(cr, s.x + 0.5, s.y + 0.5, s.width, s.height);
    cairo_stroke(cr);

    double dashes[2] = {4.0, 4.0};
    cairo_set_dash(cr, dashes, 2, 0);
    cairo_set_source_rgba(cr, 1, 1, 1, 0.92);
    cairo_rectangle(cr, s.x + 0.5, s.y + 0.5, s.width, s.height);
    cairo_stroke(cr);
    cairo_set_dash(cr, NULL, 0, 0);

    int cx = s.x + s.width / 2, cy = s.y + s.height / 2;
    int hx[8] = {s.x, cx, s.x + s.width, s.x + s.width, s.x + s.width, cx, s.x, s.x};
    int hy[8] = {s.y, s.y, s.y, cy, s.y + s.height, s.y + s.height, s.y + s.height, cy};
    for (int i = 0; i < 8; i++) {
        cairo_set_source_rgb(cr, 1, 1, 1);
        cairo_rectangle(cr, hx[i] - 3, hy[i] - 3, 6, 6);
        cairo_fill_preserve(cr);
        cairo_set_source_rgb(cr, 234/255.0, 88/255.0, 12/255.0);
        cairo_set_line_width(cr, 1.1);
        cairo_stroke(cr);
    }

    if (st->selected) {
        AnnotationItem *sa = st->selected;
        if (sa->kind == TOOL_RECT || sa->kind == TOOL_BLUR) {
            int ax[4] = {sa->bounds.x, sa->bounds.x + sa->bounds.width, sa->bounds.x, sa->bounds.x + sa->bounds.width};
            int ay[4] = {sa->bounds.y, sa->bounds.y, sa->bounds.y + sa->bounds.height, sa->bounds.y + sa->bounds.height};
            for (int i = 0; i < 4; i++) {
                cairo_set_source_rgb(cr, 1, 1, 1);
                cairo_rectangle(cr, ax[i] - 4, ay[i] - 4, 8, 8);
                cairo_fill_preserve(cr);
                cairo_set_source_rgb(cr, 234/255.0, 88/255.0, 12/255.0);
                cairo_stroke(cr);
            }
        } else if (sa->kind == TOOL_ARROW || sa->kind == TOOL_LINE) {
            CuPoint pts[2] = {sa->start, sa->end};
            for (int i = 0; i < 2; i++) {
                cairo_set_source_rgb(cr, 1, 1, 1);
                cairo_arc(cr, pts[i].x, pts[i].y, 4.5, 0, 2 * M_PI);
                cairo_fill_preserve(cr);
                cairo_set_source_rgb(cr, 234/255.0, 88/255.0, 12/255.0);
                cairo_stroke(cr);
            }
        }
    }

    if (st->tools_bar.width > 0) {
        draw_glass_capsule(cr, st->tools_bar);
        int ty = st->tools_bar.y + 6;
        for (int i = 0; i < N_TOOL_SLOTS; i++) {
            const ToolSlot *sl = &TOOL_SLOTS[i];
            bool on = st->current_tool == sl->tool && (sl->blur_mode < 0 || (int)st->blur_mode == sl->blur_mode);
            draw_glyph(cr, sl->glyph, st->tools_bar.x + 5, ty, 34, 24/255.0, 24/255.0, 27/255.0, on);
            ty += 37;
        }
        ty += 8;
        double cr_r, cr_g, cr_b;
        cu_parse_color(st->current_color, &cr_r, &cr_g, &cr_b);
        cairo_set_source_rgb(cr, cr_r, cr_g, cr_b);
        cu_cairo_rounded_rect(cr, st->tools_bar.x + 10, ty, 24, 24, 6.0);
        cairo_fill(cr);
        ty += 29;
        draw_glyph(cr, "undo", st->tools_bar.x + 5, ty, 34, st->ann_count > 0 ? 0.1 : 0.65, 0.1, 0.1, false);
    }

    if (st->actions_bar.width > 0) {
        draw_glass_capsule(cr, st->actions_bar);
        double or_r = 234/255.0, or_g = 88/255.0, or_b = 12/255.0;
        draw_glyph(cr, "ocr",   st->actions_bar.x + 6,  st->actions_bar.y + 5, 34, or_r, or_g, or_b, false);
        draw_glyph(cr, "copy",  st->actions_bar.x + 43, st->actions_bar.y + 5, 34, or_r, or_g, or_b, false);
        draw_glyph(cr, "save",  st->actions_bar.x + 80, st->actions_bar.y + 5, 34, or_r, or_g, or_b, false);
        draw_glyph(cr, "close", st->actions_bar.x + 120, st->actions_bar.y + 5, 34, 220/255.0, 38/255.0, 38/255.0, false);
    }

    if (st->show_popover && st->popover_bar.width > 0) {
        draw_glass_capsule(cr, st->popover_bar);
        for (int i = 0; i < 6; i++) {
            double r, g, b;
            cu_parse_color(PALETTE_HEX[i], &r, &g, &b);
            cairo_set_source_rgb(cr, r, g, b);
            cu_cairo_rounded_rect(cr, st->popover_bar.x + 10 + i * 25, st->popover_bar.y + 10, 20, 20, 4.0);
            cairo_fill(cr);
        }
    }

    if (st->ocr_sub_mode && st->ocr_sub_rect.width >= 2) {
        cairo_set_source_rgba(cr, 242/255.0, 92/255.0, 5/255.0, 0.15);
        cairo_rectangle(cr, st->ocr_sub_rect.x, st->ocr_sub_rect.y, st->ocr_sub_rect.width, st->ocr_sub_rect.height);
        cairo_fill(cr);
        cairo_set_source_rgb(cr, 242/255.0, 92/255.0, 5/255.0);
        cairo_set_line_width(cr, 2.0);
        cairo_rectangle(cr, st->ocr_sub_rect.x, st->ocr_sub_rect.y, st->ocr_sub_rect.width, st->ocr_sub_rect.height);
        cairo_stroke(cr);
    }

    if (st->show_width_preview) {
        double dia = (st->current_tool == TOOL_BLUR) ? st->blur_rad_px : st->stroke_px;
        double rr, gg, bb;
        cu_parse_color(st->current_color, &rr, &gg, &bb);
        cairo_set_source_rgba(cr, rr, gg, bb, st->current_tool == TOOL_BLUR ? 0.5 : 0.9);
        cairo_arc(cr, st->last_mouse.x, st->last_mouse.y, dia / 2.0, 0, 2 * M_PI);
        cairo_fill(cr);
    }

    return FALSE;
}

static CuRect effective_crop(const OverlayState *st) {
    if (st->has_selection && st->selection.width >= 2 && st->selection.height >= 2) {
        return cu_clamp_rect(st->selection, st->screen_w, st->screen_h);
    }
    return (CuRect){0, 0, st->screen_w, st->screen_h};
}

static void commit_text(OverlayState *st) {
    if (!gtk_widget_get_visible(st->entry)) return;
    const char *raw = gtk_entry_get_text(GTK_ENTRY(st->entry));
    char *txt = g_strdup(raw ? raw : "");
    g_strstrip(txt);
    gtk_widget_hide(st->entry);
    if (st->editing_text) {
        if (*txt) {
            free(st->editing_text->text_value);
            st->editing_text->text_value = strdup(txt);
            st->selected = st->editing_text;
        }
        st->editing_text = NULL;
    } else if (*txt) {
        AnnotationItem *item = ann_new(TOOL_TEXT);
        item->start = st->text_anchor;
        item->text_value = strdup(txt);
        snprintf(item->color_hex, sizeof(item->color_hex), "%s", st->current_color);
        item->strength = st->current_size;
        item->stroke_width_px = st->stroke_px;
        add_ann(st, item);
        st->selected = item;
        clear_redo(st);
    }
    g_free(txt);
    gtk_widget_queue_draw(st->area);
}

static void do_ocr_rect(OverlayState *st, CuRect rect) {
    commit_text(st);
    AppConfig *cfg = st->cfg;
    GdkPixbuf *cropped = cu_apply_blurs_to_crop(st->desktop, cu_clamp_rect(rect, st->screen_w, st->screen_h), st->anns, st->ann_count);
    overlay_close(st, false);
    if (!cropped) return;
    OcrOutcome out = ocr_transcribe(cropped, cfg->ocr_language);
    bool copied = false;
    if (out.text && *out.text && cfg->ocr_auto_copy) {
        gtk_clipboard_set_text(gtk_clipboard_get(GDK_SELECTION_CLIPBOARD), out.text, -1);
        copied = true;
    }
    cu_show_transcription_window(cfg, cropped, out, copied, G_CALLBACK(overlay_relaunch_ocr));
    ocr_outcome_free(&out);
    g_object_unref(cropped);
}

static void do_copy(OverlayState *st) {
    commit_text(st);
    GdkPixbuf *rendered = cu_render_annotated(st->desktop, effective_crop(st), st->anns, st->ann_count);
    if (rendered) {
        gtk_clipboard_set_image(gtk_clipboard_get(GDK_SELECTION_CLIPBOARD), rendered);
        gtk_clipboard_store(gtk_clipboard_get(GDK_SELECTION_CLIPBOARD));
        g_object_unref(rendered);
    }
    overlay_close(st, true);
}

static void do_save(OverlayState *st) {
    commit_text(st);
    CuRect crop = effective_crop(st);
    char target[1280];
    time_t now = time(NULL);
    struct tm *tmv = localtime(&now);
    char tbuf[64];
    strftime(tbuf, sizeof(tbuf), "%Y-%m-%d_%H-%M-%S", tmv);
    snprintf(target, sizeof(target), "%s/%s_%s.png", st->cfg->save_dir, i18n_t("file_prefix_capture"), tbuf);

    if (!st->cfg->quick_save) {
        GtkWidget *dlg = gtk_file_chooser_dialog_new(i18n_t("dlg_save_png_title"), GTK_WINDOW(st->win),
            GTK_FILE_CHOOSER_ACTION_SAVE, i18n_t("gtk_cancel"), GTK_RESPONSE_CANCEL, i18n_t("gtk_save"), GTK_RESPONSE_ACCEPT, NULL);
        char fname[96];
        snprintf(fname, sizeof(fname), "%s_%s.png", i18n_t("file_prefix_capture"), tbuf);
        gtk_file_chooser_set_current_name(GTK_FILE_CHOOSER(dlg), fname);
        if (gtk_dialog_run(GTK_DIALOG(dlg)) != GTK_RESPONSE_ACCEPT) {
            gtk_widget_destroy(dlg);
            return;
        }
        char *chosen = gtk_file_chooser_get_filename(GTK_FILE_CHOOSER(dlg));
        snprintf(target, sizeof(target), "%s", chosen);
        g_free(chosen);
        gtk_widget_destroy(dlg);
    }
    cu_export_png(st->desktop, crop, st->anns, st->ann_count, target);
    overlay_close(st, true);
}

static void overlay_close(OverlayState *st, bool quit_if_standalone) {
    bool keep = st->keep_alive;
    if (st->width_timer_id > 0) { g_source_remove(st->width_timer_id); st->width_timer_id = 0; }
    gtk_widget_destroy(st->win);
    if (quit_if_standalone && !keep) {
        gtk_main_quit();
    }
}

static void undo_action(OverlayState *st) {
    if (st->ann_count <= 0) return;
    AnnotationItem *item = st->anns[--st->ann_count];
    if (st->selected == item) st->selected = NULL;
    push_redo(st, item);
    if (item->kind == TOOL_BLUR) invalidate_blur(st);
    gtk_widget_queue_draw(st->area);
}

static gboolean on_button_press(GtkWidget *w, GdkEventButton *ev, gpointer data) {
    (void)w;
    OverlayState *st = (OverlayState *)data;
    int x = (int)ev->x, y = (int)ev->y;

    if (ev->button == 3) {
        if (st->actions_bar.width > 0 && cu_rect_contains(st->actions_bar, x, y) && x < st->actions_bar.x + 42) {
            st->ocr_sub_mode = true;
            st->ocr_sub_rect = (CuRect){0, 0, 0, 0};
            st->tools_bar = (CuRect){0, 0, 0, 0};
            st->actions_bar = (CuRect){0, 0, 0, 0};
            gtk_widget_queue_draw(st->area);
            return TRUE;
        }
        if (st->tools_bar.width > 0 && cu_rect_contains(st->tools_bar, x, y)) {
            int idx = (y - (st->tools_bar.y + 6)) / 37;
            if (idx >= 0 && idx < N_TOOL_SLOTS && TOOL_SLOTS[idx].tool == TOOL_BLUR) {
                /* Clic derecho: Gauss -> Pixel -> Redact -> Gauss */
                st->blur_mode = (st->blur_mode == BLUR_GAUSSIAN) ? BLUR_PIXELATE
                              : (st->blur_mode == BLUR_PIXELATE ? BLUR_REDACT : BLUR_GAUSSIAN);
                snprintf(st->cfg->default_blur_mode, sizeof(st->cfg->default_blur_mode), "%s",
                         config_blur_mode_string(st->blur_mode));
                st->cfg->blur_mode_user_set = true;
                st->current_tool = TOOL_BLUR;
                gtk_widget_queue_draw(st->area);
                return TRUE;
            }
        }
        if (st->ocr_sub_mode) {
            st->ocr_sub_mode = false;
            overlay_position_bars(st);
            gtk_widget_queue_draw(st->area);
            return TRUE;
        }
        if (st->has_selection) {
            st->has_selection = false;
            for (int i = 0; i < st->ann_count; i++) ann_free(st->anns[i]);
            st->ann_count = 0;
            st->selected = NULL;
            invalidate_blur(st);
            overlay_position_bars(st);
            gtk_widget_queue_draw(st->area);
            return TRUE;
        }
        overlay_close(st, true);
        return TRUE;
    }

    if (ev->button != 1) return FALSE;
    commit_text(st);

    if (st->show_popover && cu_rect_contains(st->popover_bar, x, y)) {
        int idx = (x - (st->popover_bar.x + 10)) / 25;
        if (idx >= 0 && idx < 6) {
            snprintf(st->current_color, sizeof(st->current_color), "%s", PALETTE_HEX[idx]);
            if (st->selected && st->selected->kind != TOOL_BLUR) {
                snprintf(st->selected->color_hex, sizeof(st->selected->color_hex), "%s", st->current_color);
            }
        }
        st->show_popover = false;
        gtk_widget_queue_draw(st->area);
        return TRUE;
    }
    st->show_popover = false;

    if (st->actions_bar.width > 0 && cu_rect_contains(st->actions_bar, x, y)) {
        int rel = x - st->actions_bar.x;
        if (rel < 42) do_ocr_rect(st, effective_crop(st));
        else if (rel < 79) do_copy(st);
        else if (rel < 118) do_save(st);
        else overlay_close(st, true);
        return TRUE;
    }

    if (st->tools_bar.width > 0 && cu_rect_contains(st->tools_bar, x, y)) {
        int ry = y - (st->tools_bar.y + 6);
        int idx = ry / 37;
        if (idx >= 0 && idx < N_TOOL_SLOTS) {
            st->current_tool = TOOL_SLOTS[idx].tool;
            if (TOOL_SLOTS[idx].blur_mode >= 0) {
                st->blur_mode = TOOL_SLOTS[idx].blur_mode;
                snprintf(st->cfg->default_blur_mode, sizeof(st->cfg->default_blur_mode), "%s",
                         config_blur_mode_string(st->blur_mode));
                st->cfg->blur_mode_user_set = true;
            }
        } else if (ry >= TOOLS_SWATCH_Y - 2 && ry <= TOOLS_SWATCH_Y + 28) {
            st->show_popover = true;
            st->popover_bar = (CuRect){st->tools_bar.x - 172, st->tools_bar.y + TOOLS_SWATCH_Y - 15, 165, 42};
        } else if (ry > TOOLS_SWATCH_Y + 28) {
            undo_action(st);
        }
        gtk_widget_queue_draw(st->area);
        return TRUE;
    }

    if (st->ocr_sub_mode) {
        snprintf(st->drag_mode, sizeof(st->drag_mode), "ocr_sub");
        st->drag_origin = (CuPoint){x, y};
        st->ocr_sub_rect = (CuRect){x, y, 0, 0};
        return TRUE;
    }

    if (ev->type == GDK_2BUTTON_PRESS) {
        AnnotationItem *dbl = st->has_selection ? hit_test_top_ann(st, x, y) : NULL;
        if (dbl && dbl->kind == TOOL_TEXT) {
            st->editing_text = dbl;
            gtk_entry_set_text(GTK_ENTRY(st->entry), dbl->text_value ? dbl->text_value : "");
            gtk_fixed_move(GTK_FIXED(st->fixed), st->entry, dbl->start.x, dbl->start.y - 20);
            gtk_widget_show(st->entry);
            gtk_widget_grab_focus(st->entry);
            return TRUE;
        }
        if (!st->auto_transcribe) {
            st->has_selection = true;
            st->selection = (CuRect){0, 0, st->screen_w, st->screen_h};
            overlay_position_bars(st);
            gtk_widget_queue_draw(st->area);
        }
        return TRUE;
    }

    if (!st->has_selection) {
        snprintf(st->drag_mode, sizeof(st->drag_mode), "select");
        st->drag_origin = (CuPoint){x, y};
        st->selection = (CuRect){x, y, 0, 0};
        st->has_selection = true;
        st->tools_bar.width = 0; st->actions_bar.width = 0;
        gtk_widget_queue_draw(st->area);
        return TRUE;
    }

    const char *ah = hit_test_ann_handle(st, x, y);
    if (ah) {
        snprintf(st->drag_mode, sizeof(st->drag_mode), "ah:%s", ah);
        st->drag_origin = (CuPoint){x, y};
        if (st->orig_snap) ann_free(st->orig_snap);
        st->orig_snap = ann_clone(st->selected);
        return TRUE;
    }

    const char *sh = hit_test_sel_handle(st, x, y);
    if (sh) {
        snprintf(st->drag_mode, sizeof(st->drag_mode), "sh:%s", sh);
        st->drag_origin = (CuPoint){x, y};
        st->orig_selection = st->selection;
        return TRUE;
    }

    AnnotationItem *hit = hit_test_top_ann(st, x, y);
    if (hit) {
        st->selected = hit;
        if (st->orig_snap) ann_free(st->orig_snap);
        st->orig_snap = ann_clone(hit);
        st->drag_origin = (CuPoint){x, y};
        snprintf(st->drag_mode, sizeof(st->drag_mode), "ann_move");
        gtk_widget_queue_draw(st->area);
        return TRUE;
    }

    bool on_border = (abs(x - st->selection.x) <= 6 || abs(x - (st->selection.x + st->selection.width)) <= 6 ||
                      abs(y - st->selection.y) <= 6 || abs(y - (st->selection.y + st->selection.height)) <= 6);
    if (on_border || (ev->state & GDK_MOD1_MASK) || (st->current_tool == TOOL_SELECT && cu_rect_contains(st->selection, x, y))) {
        st->selected = NULL;
        snprintf(st->drag_mode, sizeof(st->drag_mode), "move");
        st->drag_origin = (CuPoint){x, y};
        st->orig_selection = st->selection;
        return TRUE;
    }

    if (!cu_rect_contains(st->selection, x, y) || st->current_tool == TOOL_SELECT) {
        st->selected = NULL;
        gtk_widget_queue_draw(st->area);
        return TRUE;
    }

    if (st->current_tool == TOOL_TEXT) {
        st->editing_text = NULL;
        st->text_anchor = clamp_sel(st, x, y);
        gtk_entry_set_text(GTK_ENTRY(st->entry), "");
        gtk_fixed_move(GTK_FIXED(st->fixed), st->entry, st->text_anchor.x, st->text_anchor.y - 14);
        gtk_widget_show(st->entry);
        gtk_widget_grab_focus(st->entry);
        return TRUE;
    }

    st->selected = NULL;
    snprintf(st->drag_mode, sizeof(st->drag_mode), "draw");
    CuPoint cp = clamp_sel(st, x, y);
    st->drag_origin = cp;
    AnnotationItem *item = ann_new(st->current_tool);
    snprintf(item->color_hex, sizeof(item->color_hex), "%s", st->current_color);
    item->strength = st->current_size;
    item->stroke_width_px = st->stroke_px;
    item->blur_radius_px = st->blur_rad_px;
    item->blur_mode = st->blur_mode;
    snprintf(item->redact_color_hex, sizeof(item->redact_color_hex), "%s", config_resolved_redact_hex(st->cfg));
    item->start = cp;
    item->end = cp;
    item->bounds = (CuRect){cp.x, cp.y, 0, 0};
    ann_add_point(item, cp.x, cp.y);
    st->active = item;
    gtk_widget_queue_draw(st->area);
    return TRUE;
}

static gboolean on_motion(GtkWidget *w, GdkEventMotion *ev, gpointer data) {
    (void)w;
    OverlayState *st = (OverlayState *)data;
    int x = (int)ev->x, y = (int)ev->y;
    st->last_mouse = (CuPoint){x, y};
    if (!st->drag_mode[0]) return FALSE;

    if (strcmp(st->drag_mode, "ocr_sub") == 0) {
        st->ocr_sub_rect = cu_clamp_rect(cu_normalize_rect(st->drag_origin.x, st->drag_origin.y, x, y), st->screen_w, st->screen_h);
    } else if (strcmp(st->drag_mode, "select") == 0) {
        st->selection = cu_clamp_rect(cu_normalize_rect(st->drag_origin.x, st->drag_origin.y, x, y), st->screen_w, st->screen_h);
    } else if (strcmp(st->drag_mode, "move") == 0) {
        int nx = st->orig_selection.x + (x - st->drag_origin.x);
        int ny = st->orig_selection.y + (y - st->drag_origin.y);
        if (nx < 0) nx = 0;
        if (nx > st->screen_w - st->orig_selection.width) nx = st->screen_w - st->orig_selection.width;
        if (ny < 0) ny = 0;
        if (ny > st->screen_h - st->orig_selection.height) ny = st->screen_h - st->orig_selection.height;
        st->selection.x = nx; st->selection.y = ny;
        invalidate_blur(st);
    } else if (strcmp(st->drag_mode, "ann_move") == 0 && st->selected && st->orig_snap) {
        ann_restore_geometry(st->selected, st->orig_snap);
        ann_translate(st->selected, x - st->drag_origin.x, y - st->drag_origin.y);
        if (st->selected->kind == TOOL_BLUR) invalidate_blur(st);
    } else if (strncmp(st->drag_mode, "ah:", 3) == 0 && st->selected && st->orig_snap) {
        const char *h = st->drag_mode + 3;
        ann_restore_geometry(st->selected, st->orig_snap);
        CuPoint cp = clamp_sel(st, x, y);
        if (st->selected->kind == TOOL_RECT || st->selected->kind == TOOL_BLUR) {
            CuRect r = st->orig_snap->bounds;
            int l = r.x, t = r.y, ri = r.x + r.width, b = r.y + r.height;
            if (strchr(h, 'l')) l = cp.x < ri - 6 ? cp.x : ri - 6;
            if (strchr(h, 'r')) ri = cp.x > l + 6 ? cp.x : l + 6;
            if (strchr(h, 't')) t = cp.y < b - 6 ? cp.y : b - 6;
            if (strchr(h, 'b')) b = cp.y > t + 6 ? cp.y : t + 6;
            st->selected->bounds = (CuRect){l, t, ri - l, b - t};
        } else if (strcmp(h, "start") == 0) {
            st->selected->start = (ev->state & GDK_SHIFT_MASK) ? snap45(st->orig_snap->end, cp) : cp;
        } else {
            st->selected->end = (ev->state & GDK_SHIFT_MASK) ? snap45(st->orig_snap->start, cp) : cp;
        }
        if (st->selected->kind == TOOL_BLUR) invalidate_blur(st);
    } else if (strncmp(st->drag_mode, "sh:", 3) == 0) {
        const char *h = st->drag_mode + 3;
        CuRect r = st->orig_selection;
        int l = r.x, t = r.y, ri = r.x + r.width, b = r.y + r.height;
        if (strchr(h, 'l')) l = x < ri - 10 ? x : ri - 10;
        if (strchr(h, 'r')) ri = x > l + 10 ? x : l + 10;
        if (strchr(h, 't')) t = y < b - 10 ? y : b - 10;
        if (strchr(h, 'b')) b = y > t + 10 ? y : t + 10;
        st->selection = (CuRect){l, t, ri - l, b - t};
        invalidate_blur(st);
    } else if (strcmp(st->drag_mode, "draw") == 0 && st->active) {
        CuPoint cp = clamp_sel(st, x, y);
        if (st->active->kind == TOOL_ARROW || st->active->kind == TOOL_LINE) {
            if (ev->state & GDK_SHIFT_MASK) {
                CuPoint sp = snap45(st->drag_origin, cp);
                cp = clamp_sel(st, sp.x, sp.y);
            }
            st->active->end = cp;
        } else if (st->active->kind == TOOL_RECT || st->active->kind == TOOL_BLUR) {
            st->active->bounds = cu_normalize_rect(st->drag_origin.x, st->drag_origin.y, cp.x, cp.y);
        } else if (st->active->kind == TOOL_FREEHAND) {
            ann_add_point(st->active, cp.x, cp.y);
        }
    }
    gtk_widget_queue_draw(st->area);
    return TRUE;
}

static gboolean on_button_release(GtkWidget *w, GdkEventButton *ev, gpointer data) {
    (void)w;
    OverlayState *st = (OverlayState *)data;
    if (ev->button != 1 || !st->drag_mode[0]) return FALSE;
    char mode[32];
    snprintf(mode, sizeof(mode), "%s", st->drag_mode);
    st->drag_mode[0] = '\0';

    if (strcmp(mode, "ocr_sub") == 0) {
        st->ocr_sub_mode = false;
        CuRect sub = st->ocr_sub_rect;
        st->ocr_sub_rect = (CuRect){0, 0, 0, 0};
        if (sub.width >= 8 && sub.height >= 8) {
            do_ocr_rect(st, sub);
            return TRUE;
        }
        overlay_position_bars(st);
    } else if (strcmp(mode, "select") == 0) {
        if (st->selection.width < 8 || st->selection.height < 8) {
            st->has_selection = false;
        } else if (st->auto_transcribe) {
            do_ocr_rect(st, effective_crop(st));
            return TRUE;
        } else {
            overlay_position_bars(st);
        }
    } else if (strcmp(mode, "move") == 0 || strncmp(mode, "sh:", 3) == 0) {
        overlay_position_bars(st);
    } else if (strcmp(mode, "draw") == 0 && st->active) {
        AnnotationItem *item = st->active;
        st->active = NULL;
        if (ann_is_meaningful(item)) {
            add_ann(st, item);
            st->selected = item;
            clear_redo(st);
            if (item->kind == TOOL_BLUR) invalidate_blur(st);
        } else {
            ann_free(item);
        }
    }
    gtk_widget_queue_draw(st->area);
    return TRUE;
}

static gboolean on_key_press(GtkWidget *w, GdkEventKey *ev, gpointer data) {
    (void)w;
    OverlayState *st = (OverlayState *)data;
    if (gtk_widget_get_visible(st->entry)) {
        if (ev->keyval == GDK_KEY_Return || ev->keyval == GDK_KEY_KP_Enter) { commit_text(st); return TRUE; }
        if (ev->keyval == GDK_KEY_Escape) { gtk_widget_hide(st->entry); return TRUE; }
        return FALSE;
    }
    if (ev->keyval == GDK_KEY_Escape) {
        if (st->ocr_sub_mode) { st->ocr_sub_mode = false; overlay_position_bars(st); gtk_widget_queue_draw(st->area); return TRUE; }
        if (st->selected) { st->selected = NULL; gtk_widget_queue_draw(st->area); return TRUE; }
        overlay_close(st, true);
        return TRUE;
    }
    if ((ev->keyval == GDK_KEY_Delete || ev->keyval == GDK_KEY_BackSpace) && st->selected) {
        for (int i = 0; i < st->ann_count; i++) {
            if (st->anns[i] == st->selected) {
                AnnotationItem *rem = st->anns[i];
                for (int j = i; j < st->ann_count - 1; j++) st->anns[j] = st->anns[j + 1];
                st->ann_count--;
                push_redo(st, rem);
                if (rem->kind == TOOL_BLUR) invalidate_blur(st);
                break;
            }
        }
        st->selected = NULL;
        gtk_widget_queue_draw(st->area);
        return TRUE;
    }
    bool ctrl = (ev->state & GDK_CONTROL_MASK) != 0;
    if (ctrl && (ev->keyval == GDK_KEY_z || ev->keyval == GDK_KEY_Z)) { undo_action(st); return TRUE; }
    if (ctrl && (ev->keyval == GDK_KEY_c || ev->keyval == GDK_KEY_C)) { do_copy(st); return TRUE; }
    if (ctrl && (ev->keyval == GDK_KEY_s || ev->keyval == GDK_KEY_S)) { do_save(st); return TRUE; }
    if (!ctrl) {
        switch (ev->keyval) {
            case GDK_KEY_v: case GDK_KEY_V: st->current_tool = TOOL_SELECT; break;
            case GDK_KEY_p: case GDK_KEY_P: st->current_tool = TOOL_FREEHAND; break;
            case GDK_KEY_l: case GDK_KEY_L: st->current_tool = TOOL_LINE; break;
            case GDK_KEY_a: case GDK_KEY_A: st->current_tool = TOOL_ARROW; break;
            case GDK_KEY_r: case GDK_KEY_R: st->current_tool = TOOL_RECT; break;
            case GDK_KEY_b: case GDK_KEY_B: st->current_tool = TOOL_BLUR; break;
            case GDK_KEY_t: case GDK_KEY_T: st->current_tool = TOOL_TEXT; break;
            case GDK_KEY_o: case GDK_KEY_O:
                if (st->has_selection && st->selection.width >= 8) do_ocr_rect(st, effective_crop(st));
                else { st->auto_transcribe = true; }
                return TRUE;
            case GDK_KEY_Return: do_copy(st); return TRUE;
            default: break;
        }
        gtk_widget_queue_draw(st->area);
    }
    return FALSE;
}

static gboolean hide_width_preview(gpointer data) {
    OverlayState *st = (OverlayState *)data;
    st->show_width_preview = false;
    st->width_timer_id = 0;
    gtk_widget_queue_draw(st->area);
    return G_SOURCE_REMOVE;
}

static gboolean on_scroll(GtkWidget *w, GdkEventScroll *ev, gpointer data) {
    (void)w;
    OverlayState *st = (OverlayState *)data;
    if (!st->has_selection) return FALSE;
    int dir = (ev->direction == GDK_SCROLL_UP) ? 1 : (ev->direction == GDK_SCROLL_DOWN ? -1 : 0);
    if (dir == 0) return FALSE;
    if (st->current_tool == TOOL_BLUR) {
        st->blur_rad_px += dir * 3;
        if (st->blur_rad_px < 8) st->blur_rad_px = 8;
        if (st->blur_rad_px > 36) st->blur_rad_px = 36;
    } else {
        int step = st->stroke_px >= 8 ? 2 : 1;
        st->stroke_px += dir * step;
        if (st->stroke_px < 2) st->stroke_px = 2;
        if (st->stroke_px > 24) st->stroke_px = 24;
    }
    st->last_mouse = (CuPoint){(int)ev->x, (int)ev->y};
    st->show_width_preview = true;
    if (st->width_timer_id > 0) g_source_remove(st->width_timer_id);
    st->width_timer_id = g_timeout_add(900, hide_width_preview, st);
    gtk_widget_queue_draw(st->area);
    return TRUE;
}

static void on_win_destroy(GtkWidget *w, gpointer data) {
    (void)w;
    OverlayState *st = (OverlayState *)data;
    for (int i = 0; i < st->ann_count; i++) ann_free(st->anns[i]);
    free(st->anns);
    clear_redo(st);
    free(st->redo);
    if (st->active) ann_free(st->active);
    if (st->orig_snap) ann_free(st->orig_snap);
    invalidate_blur(st);
    if (st->desktop) g_object_unref(st->desktop);
    free(st);
}

void cu_start_capture_session(AppConfig *cfg, bool auto_transcribe, bool keep_alive_on_close) {
    GdkPixbuf *shot = cu_capture_desktop();
    if (!shot) {
        g_printerr("%s", i18n_t("err_capture_failed"));
        return;
    }
    g_last_cfg = cfg;
    g_last_keep = keep_alive_on_close;

    OverlayState *st = (OverlayState *)calloc(1, sizeof(OverlayState));
    st->cfg = cfg;
    st->desktop = shot;
    st->screen_w = gdk_pixbuf_get_width(shot);
    st->screen_h = gdk_pixbuf_get_height(shot);
    st->auto_transcribe = auto_transcribe;
    st->keep_alive = keep_alive_on_close;
    st->current_tool = TOOL_ARROW;
    snprintf(st->current_color, sizeof(st->current_color), "%s", cfg->default_color);
    st->current_size = cfg->default_stroke_size;
    st->stroke_px = st->current_size == 1 ? 3 : (st->current_size == 3 ? 11 : 6);
    st->blur_rad_px = st->current_size == 1 ? 10 : (st->current_size == 3 ? 28 : 18);
    st->blur_mode = config_resolved_blur_mode(cfg);

    st->win = gtk_window_new(GTK_WINDOW_TOPLEVEL);
    gtk_window_set_decorated(GTK_WINDOW(st->win), FALSE);
    gtk_window_set_skip_taskbar_hint(GTK_WINDOW(st->win), TRUE);
    gtk_window_set_keep_above(GTK_WINDOW(st->win), TRUE);
    gtk_window_fullscreen(GTK_WINDOW(st->win));

    st->fixed = gtk_fixed_new();
    st->area = gtk_drawing_area_new();
    gtk_widget_set_size_request(st->area, st->screen_w, st->screen_h);
    gtk_widget_add_events(st->area,
        GDK_BUTTON_PRESS_MASK | GDK_BUTTON_RELEASE_MASK | GDK_POINTER_MOTION_MASK |
        GDK_SCROLL_MASK | GDK_KEY_PRESS_MASK);

    st->entry = gtk_entry_new();
    gtk_entry_set_width_chars(GTK_ENTRY(st->entry), 24);
    gtk_fixed_put(GTK_FIXED(st->fixed), st->area, 0, 0);
    gtk_fixed_put(GTK_FIXED(st->fixed), st->entry, 0, 0);
    gtk_container_add(GTK_CONTAINER(st->win), st->fixed);

    g_signal_connect(st->area, "draw", G_CALLBACK(on_draw), st);
    g_signal_connect(st->area, "button-press-event", G_CALLBACK(on_button_press), st);
    g_signal_connect(st->area, "motion-notify-event", G_CALLBACK(on_motion), st);
    g_signal_connect(st->area, "button-release-event", G_CALLBACK(on_button_release), st);
    g_signal_connect(st->area, "scroll-event", G_CALLBACK(on_scroll), st);
    g_signal_connect(st->win, "key-press-event", G_CALLBACK(on_key_press), st);
    g_signal_connect(st->win, "destroy", G_CALLBACK(on_win_destroy), st);

    gtk_widget_show_all(st->win);
    gtk_widget_hide(st->entry);
    gtk_window_present(GTK_WINDOW(st->win));
}
