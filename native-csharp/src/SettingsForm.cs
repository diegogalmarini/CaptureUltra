using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace CapturUltra
{
    public sealed class SettingsForm : Form
    {
        private sealed class HotkeyRecorderButton : Button
        {
            private string _spec = "";
            private readonly bool _allowEmpty;
            private bool _recording;

            public event Action<bool> RecordingChanged;

            public HotkeyRecorderButton(bool allowEmpty)
            {
                _allowEmpty = allowEmpty;
                FlatStyle = FlatStyle.Flat;
                BackColor = Color.White;
                ForeColor = Color.FromArgb(24, 24, 27);
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                FlatAppearance.BorderSize = 1;
                FlatAppearance.BorderColor = Color.FromArgb(226, 219, 212);
                Cursor = Cursors.Hand;
                Height = 32;
                Click += delegate { StartRecording(); };
                RefreshText();
            }

            public string Spec
            {
                get { return _spec; }
                set
                {
                    HotkeySpec parsed = HotkeyParser.Parse(value);
                    _spec = parsed != null ? parsed.Canonical : "";
                    _recording = false;
                    RefreshText();
                }
            }

            private void StartRecording()
            {
                _recording = true;
                RefreshText();
                Focus();
                if (RecordingChanged != null) RecordingChanged(true);
            }

            private void StopRecording()
            {
                if (_recording)
                {
                    _recording = false;
                    RefreshText();
                    if (RecordingChanged != null) RecordingChanged(false);
                }
            }

            private void RefreshText()
            {
                if (_recording)
                {
                    Text = I18n.T("rec_press_now");
                    BackColor = Color.FromArgb(255, 237, 213);
                    ForeColor = Color.FromArgb(154, 52, 18);
                    FlatAppearance.BorderColor = Color.FromArgb(242, 92, 5);
                }
                else
                {
                    Text = string.IsNullOrEmpty(_spec) ? I18n.T("rec_unassigned") : HotkeyParser.FormatDisplay(_spec);
                    BackColor = Color.White;
                    ForeColor = Color.FromArgb(24, 24, 27);
                    FlatAppearance.BorderColor = Color.FromArgb(226, 219, 212);
                }
            }

            protected override bool IsInputKey(Keys keyData)
            {
                return _recording || base.IsInputKey(keyData);
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (HandleKey(e)) { e.Handled = true; e.SuppressKeyPress = true; return; }
                base.OnKeyDown(e);
            }

            protected override void OnKeyUp(KeyEventArgs e)
            {
                if (HandleKey(e)) { e.Handled = true; return; }
                base.OnKeyUp(e);
            }

            protected override void OnLostFocus(EventArgs e)
            {
                StopRecording();
                base.OnLostFocus(e);
            }

            private bool HandleKey(KeyEventArgs e)
            {
                if (!_recording) return false;
                if (e.KeyCode == Keys.Escape)
                {
                    StopRecording();
                    return true;
                }
                if (_allowEmpty && (e.KeyCode == Keys.Back || e.KeyCode == Keys.Delete) && !e.Control && !e.Alt && !e.Shift)
                {
                    _spec = "";
                    StopRecording();
                    return true;
                }
                string spec = HotkeyParser.FromKeyEventArgs(e);
                if (!string.IsNullOrEmpty(spec))
                {
                    _spec = spec;
                    StopRecording();
                    return true;
                }
                return false;
            }
        }

        private sealed class ComboPair
        {
            public string Value;
            public string Label;
            public override string ToString() { return Label; }
        }

        private readonly AppConfig _config;
        private readonly GlobalHotkeyHook _hook;

        private Bitmap _mascotBitmap;
        private Label _statusLabel;
        private HotkeyRecorderButton _primaryRec;
        private HotkeyRecorderButton _secondaryRec;
        private TextBox _saveDirBox;
        private CheckBox _quickSaveCb;
        private ComboBox _blurCombo;
        private ComboBox _redactColorCombo;
        private ComboBox _ocrLangCombo;
        private ComboBox _uiLangCombo;
        private CheckBox _ocrAutoCopyCb;
        private CheckBox _startupCb;
        private CheckBox _notifCb;

        public event Action SettingsApplied;

        public SettingsForm(AppConfig config, GlobalHotkeyHook hook)
        {
            _config = config;
            _hook = hook;

            Text = I18n.T("settings_title");
            Icon = Icons.LoadAppIcon();
            BackColor = Color.FromArgb(250, 248, 246);
            ForeColor = Color.FromArgb(24, 24, 27);
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(650, 560);

            BuildUi();
            LoadValues();
        }

        private void BuildUi()
        {
            PictureBox mascotBox = new PictureBox();
            _mascotBitmap = Icons.LoadAppBitmap(48);
            mascotBox.Image = _mascotBitmap;
            mascotBox.SizeMode = PictureBoxSizeMode.Zoom;
            mascotBox.BackColor = Color.Transparent;
            mascotBox.Bounds = new Rectangle(18, 12, 40, 40);
            Controls.Add(mascotBox);

            Label titleLbl = new Label();
            titleLbl.Text = "CaptureUltra";
            titleLbl.AutoSize = true;
            titleLbl.Location = new Point(66, 10);
            titleLbl.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            titleLbl.ForeColor = Color.FromArgb(24, 24, 27);
            Controls.Add(titleLbl);

            _statusLabel = new Label();
            _statusLabel.Location = new Point(66, 33);
            _statusLabel.Size = new Size(566, 20);
            _statusLabel.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            Controls.Add(_statusLabel);

            GroupBox hkGroup = CreateGroup(I18n.T("grp_hotkeys"), new Rectangle(16, 66, 618, 146));
            Controls.Add(hkGroup);

            hkGroup.Controls.Add(MakeLabel(I18n.T("lbl_primary_hk"), new Point(14, 28)));
            _primaryRec = new HotkeyRecorderButton(false);
            _primaryRec.Bounds = new Rectangle(150, 22, 452, 32);
            _primaryRec.RecordingChanged += OnRecordingChanged;
            hkGroup.Controls.Add(_primaryRec);

            hkGroup.Controls.Add(MakeLabel(I18n.T("lbl_secondary_hk"), new Point(14, 66)));
            _secondaryRec = new HotkeyRecorderButton(true);
            _secondaryRec.Bounds = new Rectangle(150, 60, 360, 32);
            _secondaryRec.RecordingChanged += OnRecordingChanged;
            hkGroup.Controls.Add(_secondaryRec);

            Button btnClearSec = CreateButton(I18n.T("btn_clear"), new Rectangle(518, 60, 84, 32));
            btnClearSec.Click += delegate { _secondaryRec.Spec = ""; };
            hkGroup.Controls.Add(btnClearSec);

            hkGroup.Controls.Add(MakeLabel(I18n.T("lbl_quick_presets"), new Point(14, 104)));
            string prtShort = I18n.T("key_printscreen_short");
            string[,] presets = new string[,] {
                {"PrintScreen", prtShort},
                {"Ctrl+Shift+S", "Ctrl+Shift+S"},
                {"Ctrl+Shift+4", "Ctrl+Shift+4"},
                {"Alt+PrintScreen", "Alt+" + prtShort},
                {"Ctrl+Alt+A", "Ctrl+Alt+A"}
            };
            int px = 150;
            for (int i = 0; i < presets.GetLength(0); i++)
            {
                string spec = presets[i, 0];
                string lbl = presets[i, 1];
                Button pb = CreateButton(lbl, new Rectangle(px, 99, 86, 28));
                pb.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                pb.Tag = spec;
                pb.Click += delegate(object s, EventArgs ev)
                {
                    _primaryRec.Spec = (string)((Button)s).Tag;
                };
                hkGroup.Controls.Add(pb);
                px += 90;
            }

            GroupBox saveGroup = CreateGroup(I18n.T("grp_general"), new Rectangle(16, 224, 618, 264));
            Controls.Add(saveGroup);

            saveGroup.Controls.Add(MakeLabel(I18n.T("lbl_save_dir"), new Point(14, 28)));
            _saveDirBox = new TextBox();
            _saveDirBox.Bounds = new Rectangle(190, 25, 320, 26);
            _saveDirBox.BackColor = Color.White;
            _saveDirBox.ForeColor = Color.FromArgb(24, 24, 27);
            _saveDirBox.BorderStyle = BorderStyle.FixedSingle;
            saveGroup.Controls.Add(_saveDirBox);

            Button btnBrowse = CreateButton(I18n.T("btn_browse"), new Rectangle(518, 23, 84, 29));
            btnBrowse.Click += delegate { BrowseFolder(); };
            saveGroup.Controls.Add(btnBrowse);

            _quickSaveCb = MakeCheck(I18n.T("cb_quick_save"), new Point(190, 56));
            saveGroup.Controls.Add(_quickSaveCb);

            saveGroup.Controls.Add(MakeLabel(I18n.T("lbl_blur_mode"), new Point(14, 88)));
            _blurCombo = MakeCombo(new Rectangle(190, 84, 250, 26));
            _blurCombo.Items.Add(new ComboPair { Value = "pixelate", Label = I18n.T("blur_pixelate") });
            _blurCombo.Items.Add(new ComboPair { Value = "redact", Label = I18n.T("blur_redact") });
            _blurCombo.Items.Add(new ComboPair { Value = "gaussian", Label = I18n.T("blur_gaussian") });
            saveGroup.Controls.Add(_blurCombo);

            // Color del tapado sólido (Redact): negro por defecto, gris oscuro opcional.
            _redactColorCombo = MakeCombo(new Rectangle(448, 84, 154, 26));
            _redactColorCombo.Items.Add(new ComboPair { Value = "black", Label = I18n.T("redact_black") });
            _redactColorCombo.Items.Add(new ComboPair { Value = "dark_gray", Label = I18n.T("redact_dark_gray") });
            saveGroup.Controls.Add(_redactColorCombo);
            ToolTip redactTip = new ToolTip();
            redactTip.SetToolTip(_redactColorCombo, I18n.T("lbl_redact_color"));

            saveGroup.Controls.Add(MakeLabel(I18n.T("lbl_ocr_lang"), new Point(14, 120)));
            _ocrLangCombo = MakeCombo(new Rectangle(190, 116, 412, 26));
            _ocrLangCombo.Items.Add(new ComboPair { Value = "auto", Label = I18n.T("ocr_auto_detect") });
            List<OcrLanguageInfo> langs = OcrEngineLocal.GetAvailableLanguages();
            for (int i = 0; i < langs.Count; i++)
            {
                _ocrLangCombo.Items.Add(new ComboPair
                {
                    Value = langs[i].Tag,
                    Label = string.Format("{0} ({1})", langs[i].Name, langs[i].Tag)
                });
            }
            saveGroup.Controls.Add(_ocrLangCombo);

            saveGroup.Controls.Add(MakeLabel(I18n.T("lbl_app_lang"), new Point(14, 152)));
            _uiLangCombo = MakeCombo(new Rectangle(190, 148, 412, 26));
            _uiLangCombo.Items.Add(new ComboPair { Value = "auto", Label = I18n.T("lang_auto_system") });
            _uiLangCombo.Items.Add(new ComboPair { Value = "en", Label = "English" });
            _uiLangCombo.Items.Add(new ComboPair { Value = "es", Label = "Español" });
            _uiLangCombo.Items.Add(new ComboPair { Value = "it", Label = "Italiano" });
            _uiLangCombo.Items.Add(new ComboPair { Value = "fr", Label = "Français" });
            _uiLangCombo.Items.Add(new ComboPair { Value = "de", Label = "Deutsch" });
            _uiLangCombo.Items.Add(new ComboPair { Value = "pt", Label = "Português" });
            saveGroup.Controls.Add(_uiLangCombo);

            _ocrAutoCopyCb = MakeCheck(I18n.T("cb_ocr_auto_copy"), new Point(190, 182));
            _startupCb = MakeCheck(I18n.T("cb_startup"), new Point(190, 206));
            _notifCb = MakeCheck(I18n.T("cb_notifications"), new Point(190, 230));
            saveGroup.Controls.Add(_ocrAutoCopyCb);
            saveGroup.Controls.Add(_startupCb);
            saveGroup.Controls.Add(_notifCb);

            Button btnCancel = CreateButton(I18n.T("btn_cancel"), new Rectangle(340, 504, 110, 34));
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnCancel);

            Button btnSave = CreateButton(I18n.T("btn_save"), new Rectangle(458, 504, 176, 34));
            btnSave.BackColor = Color.FromArgb(242, 92, 5);
            btnSave.ForeColor = Color.White;
            btnSave.FlatAppearance.BorderColor = Color.FromArgb(194, 65, 12);
            btnSave.Click += delegate { SaveAndClose(); };
            Controls.Add(btnSave);
        }

        private static GroupBox CreateGroup(string title, Rectangle bounds)
        {
            GroupBox gb = new GroupBox();
            gb.Text = title;
            gb.Bounds = bounds;
            gb.ForeColor = Color.FromArgb(234, 88, 12);
            gb.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            return gb;
        }

        private static Label MakeLabel(string text, Point loc)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = loc;
            l.AutoSize = true;
            l.ForeColor = Color.FromArgb(63, 63, 70);
            l.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            return l;
        }

        private static CheckBox MakeCheck(string text, Point loc)
        {
            CheckBox cb = new CheckBox();
            cb.Text = text;
            cb.Location = loc;
            cb.AutoSize = true;
            cb.ForeColor = Color.FromArgb(39, 39, 42);
            cb.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            return cb;
        }

        private static ComboBox MakeCombo(Rectangle bounds)
        {
            ComboBox cb = new ComboBox();
            cb.Bounds = bounds;
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
            cb.BackColor = Color.White;
            cb.ForeColor = Color.FromArgb(24, 24, 27);
            cb.FlatStyle = FlatStyle.Flat;
            cb.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            return cb;
        }

        private static Button CreateButton(string text, Rectangle bounds)
        {
            Button b = new Button();
            b.Text = text;
            b.Bounds = bounds;
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = Color.White;
            b.ForeColor = Color.FromArgb(24, 24, 27);
            b.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Color.FromArgb(226, 219, 212);
            b.Cursor = Cursors.Hand;
            return b;
        }

        private void OnRecordingChanged(bool recording)
        {
            if (_hook != null) _hook.SetPaused(recording);
        }

        public void LoadValues()
        {
            _primaryRec.Spec = _config.primary_hotkey;
            _secondaryRec.Spec = _config.secondary_hotkey;
            _saveDirBox.Text = _config.ResolvedSaveDir();
            _quickSaveCb.Checked = _config.quick_save;
            SelectComboValue(_blurCombo, _config.default_blur_mode);
            SelectComboValue(_redactColorCombo, _config.redact_color);
            SelectComboValue(_ocrLangCombo, _config.ocr_language);
            SelectComboValue(_uiLangCombo, _config.ui_language);
            _ocrAutoCopyCb.Checked = _config.ocr_auto_copy;
            _startupCb.Checked = StartupManager.IsStartupEnabled();
            _notifCb.Checked = _config.show_notifications;

            bool hookOk = _hook != null && _hook.IsRunning;
            string detail = (_hook != null && !string.IsNullOrEmpty(_hook.StatusSummary)) ? _hook.StatusSummary : I18n.T("hk_none");
            _statusLabel.Text = hookOk
                ? I18n.Tf("hk_status_active", detail)
                : I18n.T("hk_status_inactive");
            _statusLabel.ForeColor = hookOk ? Color.FromArgb(5, 150, 105) : Color.FromArgb(220, 38, 38);
        }

        private static void SelectComboValue(ComboBox cb, string val)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                ComboPair p = cb.Items[i] as ComboPair;
                if (p != null && string.Equals(p.Value, val, StringComparison.OrdinalIgnoreCase))
                {
                    cb.SelectedIndex = i;
                    return;
                }
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }

        private void BrowseFolder()
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = I18n.T("dlg_select_folder");
                if (Directory.Exists(_saveDirBox.Text)) fbd.SelectedPath = _saveDirBox.Text;
                if (fbd.ShowDialog(this) == DialogResult.OK)
                {
                    _saveDirBox.Text = fbd.SelectedPath;
                }
            }
        }

        private void SaveAndClose()
        {
            string primary = _primaryRec.Spec;
            if (string.IsNullOrEmpty(primary))
            {
                MessageBox.Show(this, I18n.T("err_primary_required"), "CaptureUltra", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string secondary = _secondaryRec.Spec;
            if (secondary == primary) secondary = "";

            _config.primary_hotkey = primary;
            _config.secondary_hotkey = secondary;
            _config.save_dir = string.IsNullOrEmpty(_saveDirBox.Text.Trim()) ? _config.ResolvedSaveDir() : _saveDirBox.Text.Trim();
            _config.quick_save = _quickSaveCb.Checked;
            ComboPair bp = _blurCombo.SelectedItem as ComboPair;
            if (bp != null)
            {
                if (!string.Equals(bp.Value, _config.default_blur_mode, StringComparison.OrdinalIgnoreCase))
                {
                    _config.blur_mode_user_set = true;
                }
                _config.default_blur_mode = bp.Value;
            }
            ComboPair rcp = _redactColorCombo.SelectedItem as ComboPair;
            if (rcp != null) _config.redact_color = rcp.Value;
            ComboPair op = _ocrLangCombo.SelectedItem as ComboPair;
            if (op != null) _config.ocr_language = op.Value;
            ComboPair lp = _uiLangCombo.SelectedItem as ComboPair;
            if (lp != null) _config.ui_language = lp.Value;
            _config.ocr_auto_copy = _ocrAutoCopyCb.Checked;
            _config.show_notifications = _notifCb.Checked;
            _config.Save();
            I18n.SetLanguage(_config.ui_language);

            try
            {
                StartupManager.SetStartupEnabled(_startupCb.Checked);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, I18n.Tf("err_startup_failed", ex.Message), "CaptureUltra", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            if (_hook != null)
            {
                _hook.SetPaused(false);
                _hook.SetHotkeys(_config.ActiveHotkeys());
            }
            if (SettingsApplied != null) SettingsApplied();
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_hook != null) _hook.SetPaused(false);
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _mascotBitmap != null)
            {
                _mascotBitmap.Dispose();
                _mascotBitmap = null;
            }
            base.Dispose(disposing);
        }
    }
}
