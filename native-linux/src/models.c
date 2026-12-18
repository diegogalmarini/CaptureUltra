#define _POSIX_C_SOURCE 200809L
#include "models.h"
#include <stdlib.h>
#include <string.h>
#include <stdio.h>
#include <sys/stat.h>

CuRect cu_normalize_rect(int x1, int y1, int x2, int y2) {
    CuRect r;
    r.x = x1 < x2 ? x1 : x2;
    r.y = y1 < y2 ? y1 : y2;
    r.width = x1 < x2 ? (x2 - x1) : (x1 - x2);
    r.height = y1 < y2 ? (y2 - y1) : (y1 - y2);
    return r;
}

CuRect cu_clamp_rect(CuRect r, int max_w, int max_h) {
    int x1 = r.x < 0 ? 0 : (r.x > max_w ? max_w : r.x);
    int y1 = r.y < 0 ? 0 : (r.y > max_h ? max_h : r.y);
    int r_right = r.x + r.width;
    int r_bottom = r.y + r.height;
    int x2 = r_right < 0 ? 0 : (r_right > max_w ? max_w : r_right);
    int y2 = r_bottom < 0 ? 0 : (r_bottom > max_h ? max_h : r_bottom);
    CuRect out;
    out.x = x1;
    out.y = y1;
    out.width = x2 > x1 ? (x2 - x1) : 0;
    out.height = y2 > y1 ? (y2 - y1) : 0;
    return out;
}

bool cu_rect_contains(CuRect r, int x, int y) {
    return x >= r.x && x <= (r.x + r.width) && y >= r.y && y <= (r.y + r.height);
}

AnnotationItem *ann_new(ToolKind kind) {
    AnnotationItem *a = (AnnotationItem *)calloc(1, sizeof(AnnotationItem));
    a->kind = kind;
    a->blur_mode = BLUR_PIXELATE;
    snprintf(a->redact_color_hex, sizeof(a->redact_color_hex), "%s", CU_REDACT_BLACK_HEX);
    a->strength = 2;
    a->stroke_width_px = 5;
    a->blur_radius_px = 18;
    snprintf(a->color_hex, sizeof(a->color_hex), "#F25C05");
    return a;
}

AnnotationItem *ann_clone(const AnnotationItem *src) {
    if (!src) return NULL;
    AnnotationItem *c = (AnnotationItem *)calloc(1, sizeof(AnnotationItem));
    *c = *src;
    c->points = NULL;
    c->point_cap = 0;
    c->text_value = NULL;
    if (src->point_count > 0 && src->points) {
        c->points = (CuPoint *)malloc((size_t)src->point_count * sizeof(CuPoint));
        memcpy(c->points, src->points, (size_t)src->point_count * sizeof(CuPoint));
        c->point_cap = src->point_count;
    }
    if (src->text_value) {
        c->text_value = strdup(src->text_value);
    }
    return c;
}

void ann_free(AnnotationItem *ann) {
    if (!ann) return;
    free(ann->points);
    free(ann->text_value);
    free(ann);
}

void ann_add_point(AnnotationItem *ann, int x, int y) {
    if (!ann) return;
    if (ann->point_count >= ann->point_cap) {
        int new_cap = ann->point_cap == 0 ? 32 : ann->point_cap * 2;
        ann->points = (CuPoint *)realloc(ann->points, (size_t)new_cap * sizeof(CuPoint));
        ann->point_cap = new_cap;
    }
    ann->points[ann->point_count].x = x;
    ann->points[ann->point_count].y = y;
    ann->point_count++;
}

bool ann_is_meaningful(const AnnotationItem *ann) {
    if (!ann) return false;
    if (ann->kind == TOOL_ARROW || ann->kind == TOOL_LINE) {
        int dx = ann->end.x - ann->start.x;
        int dy = ann->end.y - ann->start.y;
        return (dx * dx + dy * dy) >= 16;
    }
    if (ann->kind == TOOL_RECT || ann->kind == TOOL_BLUR) {
        return ann->bounds.width >= 6 && ann->bounds.height >= 6;
    }
    if (ann->kind == TOOL_FREEHAND) {
        return ann->point_count >= 2;
    }
    if (ann->kind == TOOL_TEXT) {
        return ann->text_value && strlen(ann->text_value) > 0;
    }
    return false;
}

void ann_translate(AnnotationItem *ann, int dx, int dy) {
    if (!ann) return;
    if (ann->kind == TOOL_ARROW || ann->kind == TOOL_LINE) {
        ann->start.x += dx;
        ann->start.y += dy;
        ann->end.x += dx;
        ann->end.y += dy;
    } else if (ann->kind == TOOL_RECT || ann->kind == TOOL_BLUR) {
        ann->bounds.x += dx;
        ann->bounds.y += dy;
    } else if (ann->kind == TOOL_FREEHAND) {
        for (int i = 0; i < ann->point_count; i++) {
            ann->points[i].x += dx;
            ann->points[i].y += dy;
        }
    } else if (ann->kind == TOOL_TEXT) {
        ann->start.x += dx;
        ann->start.y += dy;
    }
}

void ann_restore_geometry(AnnotationItem *dst, const AnnotationItem *snap) {
    if (!dst || !snap) return;
    dst->bounds = snap->bounds;
    dst->start = snap->start;
    dst->end = snap->end;
    dst->point_count = 0;
    for (int i = 0; i < snap->point_count; i++) {
        ann_add_point(dst, snap->points[i].x, snap->points[i].y);
    }
}

CuRect ann_visual_bounds(const AnnotationItem *ann) {
    CuRect r = {0, 0, 0, 0};
    if (!ann) return r;
    if (ann->kind == TOOL_RECT || ann->kind == TOOL_BLUR) {
        return ann->bounds;
    }
    if (ann->kind == TOOL_ARROW || ann->kind == TOOL_LINE) {
        return cu_normalize_rect(ann->start.x, ann->start.y, ann->end.x, ann->end.y);
    }
    if (ann->kind == TOOL_FREEHAND && ann->point_count > 0) {
        int minx = ann->points[0].x, miny = ann->points[0].y;
        int maxx = minx, maxy = miny;
        for (int i = 1; i < ann->point_count; i++) {
            if (ann->points[i].x < minx) minx = ann->points[i].x;
            if (ann->points[i].y < miny) miny = ann->points[i].y;
            if (ann->points[i].x > maxx) maxx = ann->points[i].x;
            if (ann->points[i].y > maxy) maxy = ann->points[i].y;
        }
        r.x = minx; r.y = miny;
        r.width = maxx - minx < 4 ? 4 : maxx - minx;
        r.height = maxy - miny < 4 ? 4 : maxy - miny;
        return r;
    }
    if (ann->kind == TOOL_TEXT) {
        int fsize = ann->stroke_width_px >= 2 ? (12 + ann->stroke_width_px * 2) : 20;
        int w = ann->text_value ? (int)strlen(ann->text_value) * (fsize * 3 / 5) + 12 : 40;
        r.x = ann->start.x - 2;
        r.y = ann->start.y - fsize - 2;
        r.width = w < 24 ? 24 : w;
        r.height = fsize + 8;
        return r;
    }
    return r;
}

static void config_path(char *buf, size_t len) {
    const char *cfg_home = g_get_user_config_dir();
    snprintf(buf, len, "%s/captureultra/config.ini", cfg_home ? cfg_home : "/tmp");
}

void config_init_defaults(AppConfig *cfg) {
    memset(cfg, 0, sizeof(*cfg));
    const char *pics = g_get_user_special_dir(G_USER_DIRECTORY_PICTURES);
    if (!pics) pics = g_get_home_dir();
    snprintf(cfg->save_dir, sizeof(cfg->save_dir), "%s/CaptureUltra", pics ? pics : "/tmp");
    cfg->quick_save = false;
    snprintf(cfg->default_color, sizeof(cfg->default_color), "#F25C05");
    snprintf(cfg->default_blur_mode, sizeof(cfg->default_blur_mode), "pixelate");
    cfg->blur_mode_user_set = false;
    snprintf(cfg->redact_color, sizeof(cfg->redact_color), "black");
    cfg->default_blur_strength = 2;
    cfg->default_stroke_size = 2;
    snprintf(cfg->ocr_language, sizeof(cfg->ocr_language), "auto");
    cfg->ocr_auto_copy = true;
    snprintf(cfg->ui_language, sizeof(cfg->ui_language), "auto");
}

void config_load(AppConfig *cfg) {
    char path[1024];
    config_path(path, sizeof(path));
    config_load_from_file(cfg, path);
}

void config_load_from_file(AppConfig *cfg, const char *path) {
    config_init_defaults(cfg);
    GKeyFile *kf = g_key_file_new();
    if (g_key_file_load_from_file(kf, path, G_KEY_FILE_NONE, NULL)) {
        char *v = g_key_file_get_string(kf, "captureultra", "save_dir", NULL);
        if (v && *v) { snprintf(cfg->save_dir, sizeof(cfg->save_dir), "%s", v); }
        g_free(v);
        v = g_key_file_get_string(kf, "captureultra", "default_color", NULL);
        if (v && *v) { snprintf(cfg->default_color, sizeof(cfg->default_color), "%s", v); }
        g_free(v);
        v = g_key_file_get_string(kf, "captureultra", "default_blur_mode", NULL);
        if (v && *v) { snprintf(cfg->default_blur_mode, sizeof(cfg->default_blur_mode), "%s", v); }
        g_free(v);
        v = g_key_file_get_string(kf, "captureultra", "redact_color", NULL);
        if (v && *v) { snprintf(cfg->redact_color, sizeof(cfg->redact_color), "%s", v); }
        g_free(v);
        if (g_key_file_has_key(kf, "captureultra", "blur_mode_user_set", NULL))
            cfg->blur_mode_user_set = g_key_file_get_boolean(kf, "captureultra", "blur_mode_user_set", NULL);
        config_migrate_blur_default(cfg);
        v = g_key_file_get_string(kf, "captureultra", "ocr_language", NULL);
        if (v && *v) { snprintf(cfg->ocr_language, sizeof(cfg->ocr_language), "%s", v); }
        g_free(v);
        v = g_key_file_get_string(kf, "captureultra", "ui_language", NULL);
        if (v && *v) { snprintf(cfg->ui_language, sizeof(cfg->ui_language), "%s", v); }
        g_free(v);
        if (g_key_file_has_key(kf, "captureultra", "quick_save", NULL))
            cfg->quick_save = g_key_file_get_boolean(kf, "captureultra", "quick_save", NULL);
        if (g_key_file_has_key(kf, "captureultra", "ocr_auto_copy", NULL))
            cfg->ocr_auto_copy = g_key_file_get_boolean(kf, "captureultra", "ocr_auto_copy", NULL);
    }
    g_key_file_free(kf);
}

void config_save(const AppConfig *cfg) {
    char path[1024];
    config_path(path, sizeof(path));
    char *dir = g_path_get_dirname(path);
    g_mkdir_with_parents(dir, 0755);
    g_free(dir);

    GKeyFile *kf = g_key_file_new();
    g_key_file_set_string(kf, "captureultra", "save_dir", cfg->save_dir);
    g_key_file_set_boolean(kf, "captureultra", "quick_save", cfg->quick_save);
    g_key_file_set_string(kf, "captureultra", "default_color", cfg->default_color);
    g_key_file_set_string(kf, "captureultra", "default_blur_mode", cfg->default_blur_mode);
    g_key_file_set_boolean(kf, "captureultra", "blur_mode_user_set", cfg->blur_mode_user_set);
    g_key_file_set_string(kf, "captureultra", "redact_color", cfg->redact_color);
    g_key_file_set_integer(kf, "captureultra", "default_blur_strength", cfg->default_blur_strength);
    g_key_file_set_integer(kf, "captureultra", "default_stroke_size", cfg->default_stroke_size);
    g_key_file_set_string(kf, "captureultra", "ocr_language", cfg->ocr_language);
    g_key_file_set_boolean(kf, "captureultra", "ocr_auto_copy", cfg->ocr_auto_copy);
    g_key_file_set_string(kf, "captureultra", "ui_language", cfg->ui_language);
    g_key_file_save_to_file(kf, path, NULL);
    g_key_file_free(kf);
}

BlurKind config_resolved_blur_mode(const AppConfig *cfg) {
    if (g_ascii_strcasecmp(cfg->default_blur_mode, "gaussian") == 0) return BLUR_GAUSSIAN;
    if (g_ascii_strcasecmp(cfg->default_blur_mode, "redact") == 0) return BLUR_REDACT;
    return BLUR_PIXELATE;
}

const char *config_blur_mode_string(BlurKind mode) {
    if (mode == BLUR_GAUSSIAN) return "gaussian";
    if (mode == BLUR_REDACT) return "redact";
    return "pixelate";
}

const char *config_resolved_redact_hex(const AppConfig *cfg) {
    return (g_ascii_strcasecmp(cfg->redact_color, "dark_gray") == 0) ? CU_REDACT_DARK_GRAY_HEX : CU_REDACT_BLACK_HEX;
}

/* 1.3.0: el modo por defecto pasa de "gaussian" a "pixelate". Solo
   "pixelate" o "redact" prueban una elección; un "gaussian" sin marca era el
   antiguo valor por defecto y pasa a pixelado, la opción más segura. */
void config_migrate_blur_default(AppConfig *cfg) {
    if (cfg->blur_mode_user_set) return;
    if (g_ascii_strcasecmp(cfg->default_blur_mode, "pixelate") == 0 ||
        g_ascii_strcasecmp(cfg->default_blur_mode, "redact") == 0) {
        cfg->blur_mode_user_set = true;
        return;
    }
    snprintf(cfg->default_blur_mode, sizeof(cfg->default_blur_mode), "pixelate");
}
