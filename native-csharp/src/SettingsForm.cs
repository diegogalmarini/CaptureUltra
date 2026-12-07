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
                    Text = "Pulsa tu atajo ahora… (Esc para cancelar)";
                    BackColor = Color.FromArgb(255, 237, 213);
                    ForeColor = Color.FromArgb(154, 52, 18);
                    FlatAppearance.BorderColor = Color.FromArgb(242, 92, 5);
                }
                else
                {
                    Text = string.IsNullOrEmpty(_spec) ? "Sin asignar (clic para grabar)" : HotkeyParser.FormatDisplay(_spec);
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
        private ComboBox _ocrLangCombo;
        private CheckBox _ocrAutoCopyCb;
        private CheckBox _startupCb;
        private CheckBox _notifCb;

        public event Action SettingsApplied;

        public SettingsForm(AppConfig config, GlobalHotkeyHook hook)
        {
            _config = config;
            _hook = hook;

            Text = "Configuración — CaptureUltra";
            Icon = Icons.LoadAppIcon();
            BackColor = Color.FromArgb(250, 248, 246);
            ForeColor = Color.FromArgb(24, 24, 27);
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(650, 520);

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

            GroupBox hkGroup = CreateGroup("Atajos de teclado globales", new Rectangle(16, 66, 618, 146));
            Controls.Add(hkGroup);

            hkGroup.Controls.Add(MakeLabel("Atajo principal:", new Point(14, 28)));
            _primaryRec = new HotkeyRecorderButton(false);
            _primaryRec.Bounds = new Rectangle(150, 22, 452, 32);
            _primaryRec.RecordingChanged += OnRecordingChanged;
            hkGroup.Controls.Add(_primaryRec);

            hkGroup.Controls.Add(MakeLabel("Atajo alternativo:", new Point(14, 66)));
            _secondaryRec = new HotkeyRecorderButton(true);
            _secondaryRec.Bounds = new Rectangle(150, 60, 360, 32);
            _secondaryRec.RecordingChanged += OnRecordingChanged;
            hkGroup.Controls.Add(_secondaryRec);

            Button btnClearSec = CreateButton("Limpiar", new Rectangle(518, 60, 84, 32));
            btnClearSec.Click += delegate { _secondaryRec.Spec = ""; };
            hkGroup.Controls.Add(btnClearSec);

            hkGroup.Controls.Add(MakeLabel("Opciones rápidas:", new Point(14, 104)));
            string[,] presets = new string[,] {
                {"PrintScreen", "Imp Pant"},
                {"Ctrl+Shift+S", "Ctrl+Shift+S"},
                {"Ctrl+Shift+4", "Ctrl+Shift+4"},
                {"Alt+PrintScreen", "Alt+Imp Pant"},
                {"Ctrl+Alt+A", "Ctrl+Alt+A"}
            };
            int px = 150;
            for (int i = 0; i < presets.GetLength(0); i++)
            {
                string spec = presets[i, 0];
                string lbl = presets[i, 1];
                Button pb = CreateButton(lbl, new Rectangle(px, 99, 86, 28));
                pb.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                pb.Click += delegate { _primaryRec.Spec = spec; };
                hkGroup.Controls.Add(pb);
                px += 90;
            }

            GroupBox saveGroup = CreateGroup("Guardado, OCR y sistema (100% local)", new Rectangle(16, 224, 618, 226));
            Controls.Add(saveGroup);

            saveGroup.Controls.Add(MakeLabel("Carpeta por defecto:", new Point(14, 28)));
            _saveDirBox = new TextBox();
            _saveDirBox.Bounds = new Rectangle(190, 25, 320, 26);
            _saveDirBox.BackColor = Color.White;
            _saveDirBox.ForeColor = Color.FromArgb(24, 24, 27);
            _saveDirBox.BorderStyle = BorderStyle.FixedSingle;
            saveGroup.Controls.Add(_saveDirBox);

            Button btnBrowse = CreateButton("Elegir…", new Rectangle(518, 23, 84, 29));
            btnBrowse.Click += delegate { BrowseFolder(); };
            saveGroup.Controls.Add(btnBrowse);

            _quickSaveCb = MakeCheck("Guardado rápido sin diálogo de archivo (en la carpeta elegida)", new Point(190, 56));
            saveGroup.Controls.Add(_quickSaveCb);

            saveGroup.Controls.Add(MakeLabel("Modo de privacidad:", new Point(14, 88)));
            _blurCombo = MakeCombo(new Rectangle(190, 84, 412, 26));
            _blurCombo.Items.Add(new ComboPair { Value = "gaussian", Label = "Difuminado gaussiano" });
            _blurCombo.Items.Add(new ComboPair { Value = "pixelate", Label = "Pixelado por bloques" });
            saveGroup.Controls.Add(_blurCombo);

            saveGroup.Controls.Add(MakeLabel("Idioma OCR:", new Point(14, 120)));
            _ocrLangCombo = MakeCombo(new Rectangle(190, 116, 412, 26));
            _ocrLangCombo.Items.Add(new ComboPair { Value = "auto", Label = "Automático (detectar idioma)" });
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

            _ocrAutoCopyCb = MakeCheck("Copiar automáticamente el texto al transcribir", new Point(190, 148));
            _startupCb = MakeCheck("Ejecutar CaptureUltra automáticamente al iniciar Windows", new Point(190, 172));
            _notifCb = MakeCheck("Mostrar aviso en bandeja al copiar o guardar PNG", new Point(190, 196));
            saveGroup.Controls.Add(_ocrAutoCopyCb);
            saveGroup.Controls.Add(_startupCb);
            saveGroup.Controls.Add(_notifCb);

            Button btnCancel = CreateButton("Cancelar", new Rectangle(386, 468, 100, 34));
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnCancel);

            Button btnSave = CreateButton("Guardar configuración", new Rectangle(494, 468, 140, 34));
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
            SelectComboValue(_ocrLangCombo, _config.ocr_language);
            _ocrAutoCopyCb.Checked = _config.ocr_auto_copy;
            _startupCb.Checked = StartupManager.IsStartupEnabled();
            _notifCb.Checked = _config.show_notifications;

            bool hookOk = _hook != null && _hook.IsRunning;
            string detail = (_hook != null && !string.IsNullOrEmpty(_hook.StatusSummary)) ? _hook.StatusSummary : "sin atajos";
            _statusLabel.Text = hookOk
                ? string.Format("Teclado global activo: {0}", detail)
                : "Estado del teclado global: Inactivo — usa el icono de bandeja o revisa permisos.";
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
                fbd.Description = "Seleccionar carpeta de capturas";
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
                MessageBox.Show(this, "Debes asignar al menos un atajo principal.", "CaptureUltra", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string secondary = _secondaryRec.Spec;
            if (secondary == primary) secondary = "";

            _config.primary_hotkey = primary;
            _config.secondary_hotkey = secondary;
            _config.save_dir = string.IsNullOrEmpty(_saveDirBox.Text.Trim()) ? _config.ResolvedSaveDir() : _saveDirBox.Text.Trim();
            _config.quick_save = _quickSaveCb.Checked;
            ComboPair bp = _blurCombo.SelectedItem as ComboPair;
            if (bp != null) _config.default_blur_mode = bp.Value;
            ComboPair op = _ocrLangCombo.SelectedItem as ComboPair;
            if (op != null) _config.ocr_language = op.Value;
            _config.ocr_auto_copy = _ocrAutoCopyCb.Checked;
            _config.show_notifications = _notifCb.Checked;
            _config.Save();

            try
            {
                StartupManager.SetStartupEnabled(_startupCb.Checked);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo actualizar el inicio con Windows:\n" + ex.Message, "CaptureUltra", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
