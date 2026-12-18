#ifndef CAPTUREULTRA_RENDERER_H
#define CAPTUREULTRA_RENDERER_H

#include "models.h"
#include <cairo.h>
#include <gdk/gdk.h>

void cu_parse_color(const char *hex, double *r, double *g, double *b);
GdkPixbuf *cu_capture_desktop(void);
char *cu_make_private_dir(void);
GdkPixbuf *cu_pixbuf_from_png_bytes(const guchar *data, gsize len);
void cu_apply_blur_region(GdkPixbuf *pix, CuRect region, BlurKind mode, int strength, int blur_radius_px, const char *redact_hex);
void cu_parse_redact_color(const char *hex, unsigned char *r, unsigned char *g, unsigned char *b);
int cu_effective_pixel_block(int chosen_block, int rect_height);
int cu_chosen_pixel_block(int strength, int blur_radius_px);
GdkPixbuf *cu_apply_blurs_to_crop(GdkPixbuf *base, CuRect crop, AnnotationItem **anns, int count);
void cu_draw_vector_annotation(cairo_t *cr, const AnnotationItem *ann, double offset_x, double offset_y);
cairo_surface_t *cu_cairo_surface_from_pixbuf(GdkPixbuf *pix);
GdkPixbuf *cu_pixbuf_from_cairo_surface(cairo_surface_t *surf);
GdkPixbuf *cu_render_annotated(GdkPixbuf *base, CuRect crop, AnnotationItem **anns, int count);
bool cu_export_png(GdkPixbuf *base, CuRect crop, AnnotationItem **anns, int count, const char *path);
void cu_cairo_rounded_rect(cairo_t *cr, double x, double y, double w, double h, double r);

#endif
