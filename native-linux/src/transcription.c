#define _POSIX_C_SOURCE 200809L
#include "transcription.h"
#include "i18n.h"
#include <stdlib.h>
#include <string.h>

typedef struct {
    AppConfig *cfg;
    GdkPixbuf *source;
    GtkWidget *win;
    GtkWidget *status_lbl;
    GtkWidget *combo;
    GtkWidget *text_view;
    GtkWidget *lang_lbl;
    GtkWidget *count_lbl;
    GtkWidget *btn_copy;
    GCallback on_new_zone;
} TransCtx;

static const char *LANG_TAGS[] = {"auto", "es-ES", "en-US", "fr-FR", "pt-BR", "de-DE", "it-IT"};
static const char *LANG_LABELS[] = {
    "Automático (detectar)", "Español (España)", "English (US)",
    "Français", "Português", "Deutsch", "Italiano"
};

static char *get_editor_text(GtkTextBuffer *buf, bool selected_only) {
    GtkTextIter start, end;
    if (selected_only && gtk_text_buffer_get_selection_bounds(buf, &start, &end)) {
        return gtk_text_buffer_get_text(buf, &start, &end, FALSE);
    }
    gtk_text_buffer_get_bounds(buf, &start, &end);
    return gtk_text_buffer_get_text(buf, &start, &end, FALSE);
}

static void update_counts_and_copy(TransCtx *ctx) {
    GtkTextBuffer *buf = gtk_text_view_get_buffer(GTK_TEXT_VIEW(ctx->text_view));
    GtkTextIter s, e;
    bool has_sel = gtk_text_buffer_get_selection_bounds(buf, &s, &e);
    gtk_button_set_label(GTK_BUTTON(ctx->btn_copy), has_sel ? i18n_t("btn_copy_sel") : i18n_t("btn_copy_text"));

    char *full = get_editor_text(buf, false);
    g_strstrip(full);
    int chars = (int)strlen(full);
    int words = 0;
    bool in_word = false;
    for (int i = 0; full[i]; i++) {
        if (g_ascii_isspace(full[i])) in_word = false;
        else if (!in_word) { in_word = true; words++; }
    }
    g_free(full);
    char msg[128];
    snprintf(msg, sizeof(msg), "%d %s \xc2\xb7 %d %s", words, i18n_t("unit_words"), chars, i18n_t("unit_chars"));
    gtk_label_set_text(GTK_LABEL(ctx->count_lbl), msg);
}

static void on_buf_changed(GtkTextBuffer *b, gpointer data) {
    (void)b;
    update_counts_and_copy((TransCtx *)data);
}

static void on_mark_set(GtkTextBuffer *b, const GtkTextIter *loc, GtkTextMark *mark, gpointer data) {
    (void)b; (void)loc; (void)mark;
    update_counts_and_copy((TransCtx *)data);
}

static void on_copy_clicked(GtkButton *b, gpointer data) {
    (void)b;
    TransCtx *ctx = (TransCtx *)data;
    GtkTextBuffer *buf = gtk_text_view_get_buffer(GTK_TEXT_VIEW(ctx->text_view));
    char *txt = get_editor_text(buf, true);
    if (txt && *txt) {
        GtkClipboard *cb = gtk_clipboard_get(GDK_SELECTION_CLIPBOARD);
        gtk_clipboard_set_text(cb, txt, -1);
    }
    g_free(txt);
    gtk_button_set_label(GTK_BUTTON(ctx->btn_copy), i18n_t("btn_copied"));
}

static void on_save_clicked(GtkButton *b, gpointer data) {
    (void)b;
    TransCtx *ctx = (TransCtx *)data;
    GtkWidget *dlg = gtk_file_chooser_dialog_new(i18n_t("dlg_save_txt_title"), GTK_WINDOW(ctx->win),
        GTK_FILE_CHOOSER_ACTION_SAVE, i18n_t("gtk_cancel"), GTK_RESPONSE_CANCEL, i18n_t("gtk_save"), GTK_RESPONSE_ACCEPT, NULL);
    gtk_file_chooser_set_current_name(GTK_FILE_CHOOSER(dlg), i18n_t("txt_default_filename"));
    if (gtk_dialog_run(GTK_DIALOG(dlg)) == GTK_RESPONSE_ACCEPT) {
        char *path = gtk_file_chooser_get_filename(GTK_FILE_CHOOSER(dlg));
        GtkTextBuffer *buf = gtk_text_view_get_buffer(GTK_TEXT_VIEW(ctx->text_view));
        char *txt = get_editor_text(buf, false);
        g_file_set_contents(path, txt, -1, NULL);
        g_free(txt);
        g_free(path);
    }
    gtk_widget_destroy(dlg);
}

static void on_retry_clicked(GtkButton *b, gpointer data) {
    (void)b;
    TransCtx *ctx = (TransCtx *)data;
    if (!ctx->source) return;
    int idx = gtk_combo_box_get_active(GTK_COMBO_BOX(ctx->combo));
    const char *tag = (idx >= 0 && idx < 7) ? LANG_TAGS[idx] : "auto";
    snprintf(ctx->cfg->ocr_language, sizeof(ctx->cfg->ocr_language), "%s", tag);
    config_save(ctx->cfg);

    OcrOutcome out = ocr_transcribe(ctx->source, tag);
    GtkTextBuffer *buf = gtk_text_view_get_buffer(GTK_TEXT_VIEW(ctx->text_view));
    gtk_text_buffer_set_text(buf, out.text ? out.text : "", -1);
    if (out.text && *out.text && ctx->cfg->ocr_auto_copy) {
        gtk_clipboard_set_text(gtk_clipboard_get(GDK_SELECTION_CLIPBOARD), out.text, -1);
        gtk_label_set_text(GTK_LABEL(ctx->status_lbl), i18n_t("ocr_copied_badge"));
    }
    char lmsg[128];
    snprintf(lmsg, sizeof(lmsg), "%s: %s", out.auto_detected ? i18n_t("ocr_detected") : i18n_t("ocr_language"), out.language_name);
    gtk_label_set_text(GTK_LABEL(ctx->lang_lbl), lmsg);
    ocr_outcome_free(&out);
    update_counts_and_copy(ctx);
}

static void on_new_zone_clicked(GtkButton *b, gpointer data) {
    (void)b;
    TransCtx *ctx = (TransCtx *)data;
    GCallback cb = ctx->on_new_zone;
    gtk_widget_destroy(ctx->win);
    if (cb) ((void (*)(void))cb)();
}

static void on_win_destroy(GtkWidget *w, gpointer data) {
    (void)w;
    TransCtx *ctx = (TransCtx *)data;
    if (ctx->source) g_object_unref(ctx->source);
    free(ctx);
}

void cu_show_transcription_window(AppConfig *cfg, GdkPixbuf *source_pix, OcrOutcome initial, bool auto_copied, GCallback on_new_zone) {
    TransCtx *ctx = (TransCtx *)calloc(1, sizeof(TransCtx));
    ctx->cfg = cfg;
    ctx->source = source_pix ? (GdkPixbuf *)g_object_ref(source_pix) : NULL;
    ctx->on_new_zone = on_new_zone;

    ctx->win = gtk_window_new(GTK_WINDOW_TOPLEVEL);
    gtk_window_set_title(GTK_WINDOW(ctx->win), i18n_t("ocr_win_title"));
    gtk_window_set_default_size(GTK_WINDOW(ctx->win), 800, 450);
    gtk_window_set_position(GTK_WINDOW(ctx->win), GTK_WIN_POS_CENTER);

    GtkWidget *vbox = gtk_box_new(GTK_ORIENTATION_VERTICAL, 10);
    gtk_container_set_border_width(GTK_CONTAINER(vbox), 14);
    gtk_container_add(GTK_CONTAINER(ctx->win), vbox);

    GtkWidget *top = gtk_box_new(GTK_ORIENTATION_HORIZONTAL, 8);
    ctx->status_lbl = gtk_label_new(auto_copied ? i18n_t("ocr_copied_badge") : i18n_t("ocr_done_badge"));
    ctx->combo = gtk_combo_box_text_new();
    int sel_idx = 0;
    for (int i = 0; i < 7; i++) {
        gtk_combo_box_text_append_text(GTK_COMBO_BOX_TEXT(ctx->combo), i == 0 ? i18n_t("ocr_auto_short") : LANG_LABELS[i]);
        if (g_ascii_strcasecmp(cfg->ocr_language, LANG_TAGS[i]) == 0) sel_idx = i;
    }
    gtk_combo_box_set_active(GTK_COMBO_BOX(ctx->combo), sel_idx);

    GtkWidget *btn_retry = gtk_button_new_with_label(i18n_t("btn_retranscribe"));
    GtkWidget *btn_zone = gtk_button_new_with_label(i18n_t("btn_new_ocr_zone"));
    gtk_box_pack_start(GTK_BOX(top), ctx->status_lbl, FALSE, FALSE, 4);
    gtk_box_pack_end(GTK_BOX(top), btn_zone, FALSE, FALSE, 0);
    gtk_box_pack_end(GTK_BOX(top), btn_retry, FALSE, FALSE, 0);
    gtk_box_pack_end(GTK_BOX(top), ctx->combo, FALSE, FALSE, 0);
    gtk_box_pack_start(GTK_BOX(vbox), top, FALSE, FALSE, 0);

    GtkWidget *scroll = gtk_scrolled_window_new(NULL, NULL);
    gtk_scrolled_window_set_policy(GTK_SCROLLED_WINDOW(scroll), GTK_POLICY_AUTOMATIC, GTK_POLICY_AUTOMATIC);
    ctx->text_view = gtk_text_view_new();
    gtk_text_view_set_wrap_mode(GTK_TEXT_VIEW(ctx->text_view), GTK_WRAP_WORD_CHAR);
    GtkTextBuffer *buf = gtk_text_view_get_buffer(GTK_TEXT_VIEW(ctx->text_view));
    gtk_text_buffer_set_text(buf, initial.text ? initial.text : "", -1);
    gtk_container_add(GTK_CONTAINER(scroll), ctx->text_view);
    gtk_box_pack_start(GTK_BOX(vbox), scroll, TRUE, TRUE, 0);

    GtkWidget *bot = gtk_box_new(GTK_ORIENTATION_HORIZONTAL, 8);
    char lmsg[128];
    snprintf(lmsg, sizeof(lmsg), "%s: %s", initial.auto_detected ? i18n_t("ocr_detected") : i18n_t("ocr_language"), initial.language_name);
    ctx->lang_lbl = gtk_label_new(lmsg);
    ctx->count_lbl = gtk_label_new("");
    GtkWidget *btn_save = gtk_button_new_with_label(i18n_t("btn_save_txt"));
    ctx->btn_copy = gtk_button_new_with_label(i18n_t("btn_copy_text"));
    GtkWidget *btn_close = gtk_button_new_with_label(i18n_t("btn_close"));
    g_signal_connect_swapped(btn_close, "clicked", G_CALLBACK(gtk_widget_destroy), ctx->win);

    gtk_box_pack_start(GTK_BOX(bot), ctx->lang_lbl, FALSE, FALSE, 4);
    gtk_box_pack_start(GTK_BOX(bot), ctx->count_lbl, FALSE, FALSE, 8);
    gtk_box_pack_end(GTK_BOX(bot), btn_close, FALSE, FALSE, 0);
    gtk_box_pack_end(GTK_BOX(bot), ctx->btn_copy, FALSE, FALSE, 0);
    gtk_box_pack_end(GTK_BOX(bot), btn_save, FALSE, FALSE, 0);
    gtk_box_pack_start(GTK_BOX(vbox), bot, FALSE, FALSE, 0);

    g_signal_connect(buf, "changed", G_CALLBACK(on_buf_changed), ctx);
    g_signal_connect(buf, "mark-set", G_CALLBACK(on_mark_set), ctx);
    g_signal_connect(ctx->btn_copy, "clicked", G_CALLBACK(on_copy_clicked), ctx);
    g_signal_connect(btn_save, "clicked", G_CALLBACK(on_save_clicked), ctx);
    g_signal_connect(btn_retry, "clicked", G_CALLBACK(on_retry_clicked), ctx);
    g_signal_connect(btn_zone, "clicked", G_CALLBACK(on_new_zone_clicked), ctx);
    g_signal_connect(ctx->win, "destroy", G_CALLBACK(on_win_destroy), ctx);

    update_counts_and_copy(ctx);
    gtk_widget_show_all(ctx->win);
}
