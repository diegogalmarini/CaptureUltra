#ifndef CAPTUREULTRA_I18N_H
#define CAPTUREULTRA_I18N_H

void i18n_set_language(const char *code);
const char *i18n_current_lang(void);
const char *i18n_t(const char *key);

#endif
