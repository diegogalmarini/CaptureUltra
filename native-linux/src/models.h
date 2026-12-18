#ifndef CAPTUREULTRA_MODELS_H
#define CAPTUREULTRA_MODELS_H

#include <gtk/gtk.h>
#include <stdbool.h>

typedef enum {
    TOOL_FREEHAND = 0,
    TOOL_LINE     = 1,
    TOOL_ARROW    = 2,
    TOOL_RECT     = 3,
    TOOL_BLUR     = 4,
    TOOL_TEXT     = 5,
    TOOL_SELECT   = 6
} ToolKind;

typedef enum {
    BLUR_GAUSSIAN = 0,
    BLUR_PIXELATE = 1,
    /* Tapado sólido opaco: no conserva ningún píxel original del área. */
    BLUR_REDACT   = 2
} BlurKind;

#define CU_REDACT_BLACK_HEX     "#000000"
#define CU_REDACT_DARK_GRAY_HEX "#2B2B2B"

typedef struct {
    int x;
    int y;
} CuPoint;

typedef struct {
    int x;
    int y;
    int width;
    int height;
} CuRect;

typedef struct {
    ToolKind kind;
    BlurKind blur_mode;
    int strength;
    int stroke_width_px;
    int blur_radius_px;
    char color_hex[16];
    char redact_color_hex[16];
    CuRect bounds;
    CuPoint start;
    CuPoint end;
    CuPoint *points;
    int point_count;
    int point_cap;
    char *text_value;
} AnnotationItem;

typedef struct {
    char save_dir[1024];
    bool quick_save;
    char default_color[16];
    char default_blur_mode[16];
    /* true cuando el usuario eligió el modo a mano; en la 1.2.0 "gaussian"
       era el valor por defecto y no prueba una elección. */
    bool blur_mode_user_set;
    char redact_color[16]; /* "black" o "dark_gray" */
    int default_blur_strength;
    int default_stroke_size;
    char ocr_language[32];
    bool ocr_auto_copy;
    char ui_language[16];
} AppConfig;

CuRect cu_normalize_rect(int x1, int y1, int x2, int y2);
CuRect cu_clamp_rect(CuRect r, int max_w, int max_h);
bool cu_rect_contains(CuRect r, int x, int y);

AnnotationItem *ann_new(ToolKind kind);
AnnotationItem *ann_clone(const AnnotationItem *src);
void ann_free(AnnotationItem *ann);
void ann_add_point(AnnotationItem *ann, int x, int y);
bool ann_is_meaningful(const AnnotationItem *ann);
void ann_translate(AnnotationItem *ann, int dx, int dy);
void ann_restore_geometry(AnnotationItem *dst, const AnnotationItem *snap);
CuRect ann_visual_bounds(const AnnotationItem *ann);

void config_init_defaults(AppConfig *cfg);
void config_load(AppConfig *cfg);
void config_save(const AppConfig *cfg);
BlurKind config_resolved_blur_mode(const AppConfig *cfg);
const char *config_blur_mode_string(BlurKind mode);
const char *config_resolved_redact_hex(const AppConfig *cfg);
void config_migrate_blur_default(AppConfig *cfg);
void config_load_from_file(AppConfig *cfg, const char *path);

#endif
