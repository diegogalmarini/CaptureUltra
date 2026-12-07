#ifndef CAPTUREULTRA_TRANSCRIPTION_H
#define CAPTUREULTRA_TRANSCRIPTION_H

#include "models.h"
#include "ocr.h"

void cu_show_transcription_window(AppConfig *cfg, GdkPixbuf *source_pix, OcrOutcome initial, bool auto_copied, GCallback on_new_zone);

#endif
