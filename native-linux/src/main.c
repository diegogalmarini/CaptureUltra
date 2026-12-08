#define _POSIX_C_SOURCE 200809L
#include "models.h"
#include "overlay.h"
#include "i18n.h"
#include <string.h>
#include <stdio.h>

int cu_run_selftest(const char *report_path);

int main(int argc, char **argv) {
    bool run_selftest = false;
    const char *report_path = NULL;
    bool auto_ocr = false;

    for (int i = 1; i < argc; i++) {
        if (strcmp(argv[i], "--self-test") == 0) {
            run_selftest = true;
            if (i + 1 < argc) report_path = argv[++i];
        } else if (strcmp(argv[i], "--ocr") == 0) {
            auto_ocr = true;
        }
    }

    if (run_selftest) {
        return cu_run_selftest(report_path);
    }

    gtk_init(&argc, &argv);
    AppConfig cfg;
    config_load(&cfg);
    i18n_set_language(cfg.ui_language);
    cu_start_capture_session(&cfg, auto_ocr, false);
    if (g_list_length(gtk_window_list_toplevels()) > 0) {
        gtk_main();
    }
    return 0;
}
