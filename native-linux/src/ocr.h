#ifndef CAPTUREULTRA_OCR_H
#define CAPTUREULTRA_OCR_H

#include <gdk/gdk.h>
#include <stdbool.h>

typedef struct {
    char *text;
    char language_tag[32];
    char language_name[64];
    bool auto_detected;
} OcrOutcome;

void ocr_outcome_free(OcrOutcome *out);
OcrOutcome ocr_transcribe(GdkPixbuf *pix, const char *language_tag);
const char *ocr_tag_to_tess(const char *tag);

#endif
