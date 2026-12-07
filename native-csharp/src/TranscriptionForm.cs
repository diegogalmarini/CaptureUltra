using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace CapturUltra
{
    public sealed class TranscriptionForm : Form
    {
        private sealed class ComboLangItem
        {
            public string Tag;
            public string Label;
            public override string ToString() { return Label; }
        }

        private readonly AppConfig _config;
        private readonly Bitmap _sourceImage;
        private Bitmap _mascotBitmap;
        private readonly Label _statusBadge;
        private readonly Label _langDetectedBadge;
        private readonly ComboBox _langCombo;
        private readonly Button _btnRetry;
        private readonly TextBox _editor;
        private readonly Label _countLabel;
        private readonly Button _btnCopy;

        public TranscriptionForm(AppConfig config, Bitmap sourceImage, OcrOutcome outcome, bool autoCopied)
        {
            _config = config;
            _sourceImage = sourceImage;

            Text = "Texto transcrito (OCR local) — CaptureUltra";
            Icon = Icons.LoadAppIcon();
            BackColor = Color.FromArgb(250, 248, 246);
            ForeColor = Color.FromArgb(24, 24, 27);
            Font = new Font("Segoe UI", 9.5f);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(744, 430);
            MinimumSize = new Size(680, 390);

            PictureBox mascotBox = new PictureBox();
            _mascotBitmap = Icons.LoadAppBitmap(48);
            mascotBox.Image = _mascotBitmap;
            mascotBox.SizeMode = PictureBoxSizeMode.Zoom;
            mascotBox.BackColor = Color.Transparent;
            mascotBox.Bounds = new Rectangle(16, 12, 36, 36);

            _statusBadge = new Label();
            _statusBadge.AutoSize = true;
            _statusBadge.BackColor = Color.FromArgb(255, 237, 213);
            _statusBadge.ForeColor = Color.FromArgb(154, 52, 18);
            _statusBadge.Padding = new Padding(9, 5, 9, 5);
            _statusBadge.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _statusBadge.Location = new Point(60, 16);

            Label ocrLbl = new Label();
            ocrLbl.Text = "OCR:";
            ocrLbl.AutoSize = true;
            ocrLbl.ForeColor = Color.FromArgb(63, 63, 70);
            ocrLbl.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            ocrLbl.Location = new Point(ClientSize.Width - 365, 21);

            _langCombo = new ComboBox();
            _langCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _langCombo.BackColor = Color.White;
            _langCombo.ForeColor = Color.FromArgb(24, 24, 27);
            _langCombo.FlatStyle = FlatStyle.Flat;
            _langCombo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _langCombo.Bounds = new Rectangle(ClientSize.Width - 322, 17, 195, 28);

            _btnRetry = CreateLightButton("Re-transcribir", new Rectangle(ClientSize.Width - 120, 16, 104, 29));
            _btnRetry.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnRetry.Enabled = (_sourceImage != null);
            _btnRetry.Click += delegate { Retranscribe(); };

            _editor = new TextBox();
            _editor.Multiline = true;
            _editor.ScrollBars = ScrollBars.Vertical;
            _editor.BackColor = Color.White;
            _editor.ForeColor = Color.FromArgb(24, 24, 27);
            _editor.BorderStyle = BorderStyle.FixedSingle;
            _editor.Font = new Font("Segoe UI", 10.5f);
            _editor.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _editor.Bounds = new Rectangle(16, 58, ClientSize.Width - 32, ClientSize.Height - 118);
            _editor.TextChanged += delegate { UpdateCounts(); };

            _langDetectedBadge = new Label();
            _langDetectedBadge.AutoSize = true;
            _langDetectedBadge.BackColor = Color.FromArgb(244, 244, 245);
            _langDetectedBadge.ForeColor = Color.FromArgb(63, 63, 70);
            _langDetectedBadge.Padding = new Padding(8, 5, 8, 5);
            _langDetectedBadge.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _langDetectedBadge.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _langDetectedBadge.Location = new Point(16, ClientSize.Height - 44);

            _countLabel = new Label();
            _countLabel.AutoSize = true;
            _countLabel.ForeColor = Color.FromArgb(113, 113, 122);
            _countLabel.Font = new Font("Segoe UI", 8.5f);
            _countLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _countLabel.Location = new Point(220, ClientSize.Height - 39);

            Button btnSaveTxt = CreateLightButton("Guardar .txt", new Rectangle(ClientSize.Width - 344, ClientSize.Height - 46, 106, 32));
            btnSaveTxt.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnSaveTxt.Click += delegate { SaveTxt(); };

            _btnCopy = CreateLightButton("Copiar texto", new Rectangle(ClientSize.Width - 230, ClientSize.Height - 46, 118, 32));
            _btnCopy.BackColor = Color.FromArgb(242, 92, 5);
            _btnCopy.ForeColor = Color.White;
            _btnCopy.FlatAppearance.BorderColor = Color.FromArgb(194, 65, 12);
            _btnCopy.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnCopy.Click += delegate { CopyText(); };

            Button btnClose = CreateLightButton("Cerrar", new Rectangle(ClientSize.Width - 104, ClientSize.Height - 46, 88, 32));
            btnClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnClose.Click += delegate { Close(); };

            Controls.Add(mascotBox);
            Controls.Add(_statusBadge);
            Controls.Add(ocrLbl);
            Controls.Add(_langCombo);
            Controls.Add(_btnRetry);
            Controls.Add(_editor);
            Controls.Add(_langDetectedBadge);
            Controls.Add(_countLabel);
            Controls.Add(btnSaveTxt);
            Controls.Add(_btnCopy);
            Controls.Add(btnClose);

            PopulateLanguages();
            ApplyOutcome(outcome, autoCopied);
        }

        private static Button CreateLightButton(string text, Rectangle bounds)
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

        private void PopulateLanguages()
        {
            _langCombo.Items.Clear();
            _langCombo.Items.Add(new ComboLangItem { Tag = "auto", Label = "Automático (detectar)" });
            List<OcrLanguageInfo> langs = OcrEngineLocal.GetAvailableLanguages();
            int sel = 0;
            for (int i = 0; i < langs.Count; i++)
            {
                ComboLangItem item = new ComboLangItem
                {
                    Tag = langs[i].Tag,
                    Label = string.Format("{0} ({1})", langs[i].Name, langs[i].Tag)
                };
                int idx = _langCombo.Items.Add(item);
                if (string.Equals(langs[i].Tag, _config.ocr_language, StringComparison.OrdinalIgnoreCase))
                {
                    sel = idx;
                }
            }
            _langCombo.SelectedIndex = sel;
        }

        private void ApplyOutcome(OcrOutcome outcome, bool copied)
        {
            string clean = (outcome != null && outcome.Text != null) ? outcome.Text.Trim() : "";
            _editor.Text = clean;
            if (clean.Length == 0)
            {
                _statusBadge.Text = "Sin texto detectado";
                _langDetectedBadge.Visible = false;
            }
            else
            {
                _statusBadge.Text = copied ? "Copiado al portapapeles" : "Texto reconocido";
                string langName = (outcome != null && !string.IsNullOrEmpty(outcome.LanguageName)) ? outcome.LanguageName : "";
                if (langName.Length > 0)
                {
                    string prefix = (outcome != null && outcome.AutoDetected) ? "Detectado" : "Idioma";
                    _langDetectedBadge.Text = string.Format("{0}: {1}", prefix, langName);
                    _langDetectedBadge.Visible = true;
                }
                else
                {
                    _langDetectedBadge.Visible = false;
                }
            }
            UpdateCounts();
            _countLabel.Left = _langDetectedBadge.Visible ? _langDetectedBadge.Right + 12 : 16;
        }

        private void UpdateCounts()
        {
            string txt = _editor.Text.Trim();
            if (txt.Length == 0)
            {
                _countLabel.Text = "0 palabras · 0 car.";
                return;
            }
            string[] words = txt.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            _countLabel.Text = string.Format("{0} palabras · {1} car.", words.Length, txt.Length);
        }

        private void CopyText()
        {
            if (!string.IsNullOrEmpty(_editor.Text))
            {
                Clipboard.SetText(_editor.Text);
            }
            _btnCopy.Text = "¡Copiado!";
            Timer t = new Timer();
            t.Interval = 1300;
            t.Tick += delegate
            {
                _btnCopy.Text = "Copiar texto";
                t.Stop();
                t.Dispose();
            };
            t.Start();
        }

        private void SaveTxt()
        {
            string dir = _config.ResolvedSaveDir();
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "Guardar texto transcrito";
                sfd.InitialDirectory = dir;
                sfd.FileName = string.Format("Transcripcion_{0}.txt", DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
                sfd.Filter = "Texto plano (*.txt)|*.txt";
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    File.WriteAllText(sfd.FileName, _editor.Text, Encoding.UTF8);
                }
            }
        }

        private void Retranscribe()
        {
            if (_sourceImage == null) return;
            ComboLangItem item = _langCombo.SelectedItem as ComboLangItem;
            string tag = item != null ? item.Tag : _config.ocr_language;
            _config.ocr_language = tag;
            _config.Save();

            OcrOutcome res = OcrEngineLocal.TranscribeWithLanguage(_sourceImage, tag);
            bool copied = false;
            if (!string.IsNullOrEmpty(res.Text) && _config.ocr_auto_copy)
            {
                Clipboard.SetText(res.Text);
                copied = true;
            }
            ApplyOutcome(res, copied);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_sourceImage != null)
                {
                    _sourceImage.Dispose();
                }
                if (_mascotBitmap != null)
                {
                    _mascotBitmap.Dispose();
                    _mascotBitmap = null;
                }
            }
            base.Dispose(disposing);
        }
    }
}
