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
        private readonly Button _btnNewZone;
        private readonly TextBox _editor;
        private readonly Label _countLabel;
        private readonly Button _btnCopy;

        public event Action SelectNewRegionRequested;

        public TranscriptionForm(AppConfig config, Bitmap sourceImage, OcrOutcome outcome, bool autoCopied)
        {
            _config = config;
            _sourceImage = sourceImage;

            AutoScaleMode = AutoScaleMode.Dpi;
            Text = I18n.T("ocr_win_title");
            Icon = Icons.LoadAppIcon();
            BackColor = Color.FromArgb(250, 248, 246);
            ForeColor = Color.FromArgb(24, 24, 27);
            Font = new Font("Segoe UI", 9.5f);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(840, 460);
            MinimumSize = new Size(760, 400);

            Panel topBar = new Panel();
            topBar.Dock = DockStyle.Top;
            topBar.Height = 56;
            topBar.Padding = new Padding(14, 10, 14, 8);
            topBar.BackColor = BackColor;

            FlowLayoutPanel topLeft = new FlowLayoutPanel();
            topLeft.Dock = DockStyle.Left;
            topLeft.AutoSize = true;
            topLeft.WrapContents = false;
            topLeft.FlowDirection = FlowDirection.LeftToRight;
            topLeft.Margin = new Padding(0);
            topLeft.Padding = new Padding(0);

            PictureBox mascotBox = new PictureBox();
            _mascotBitmap = Icons.LoadAppBitmap(48);
            mascotBox.Image = _mascotBitmap;
            mascotBox.SizeMode = PictureBoxSizeMode.Zoom;
            mascotBox.BackColor = Color.Transparent;
            mascotBox.Size = new Size(34, 34);
            mascotBox.Margin = new Padding(0, 1, 8, 0);

            _statusBadge = new Label();
            _statusBadge.AutoSize = true;
            _statusBadge.BackColor = Color.FromArgb(255, 237, 213);
            _statusBadge.ForeColor = Color.FromArgb(154, 52, 18);
            _statusBadge.Padding = new Padding(9, 5, 9, 5);
            _statusBadge.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            _statusBadge.Margin = new Padding(0, 4, 0, 0);

            topLeft.Controls.Add(mascotBox);
            topLeft.Controls.Add(_statusBadge);

            FlowLayoutPanel topRight = new FlowLayoutPanel();
            topRight.Dock = DockStyle.Right;
            topRight.AutoSize = true;
            topRight.WrapContents = false;
            topRight.FlowDirection = FlowDirection.LeftToRight;
            topRight.Margin = new Padding(0);
            topRight.Padding = new Padding(0);

            Label ocrLbl = new Label();
            ocrLbl.Text = "OCR:";
            ocrLbl.AutoSize = true;
            ocrLbl.ForeColor = Color.FromArgb(63, 63, 70);
            ocrLbl.Margin = new Padding(0, 8, 6, 0);

            _langCombo = new ComboBox();
            _langCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _langCombo.BackColor = Color.White;
            _langCombo.ForeColor = Color.FromArgb(24, 24, 27);
            _langCombo.FlatStyle = FlatStyle.Flat;
            _langCombo.Width = 178;
            _langCombo.Margin = new Padding(0, 4, 8, 0);

            _btnRetry = CreateLightButton(I18n.T("btn_retranscribe"));
            _btnRetry.Enabled = (_sourceImage != null);
            _btnRetry.Margin = new Padding(0, 2, 6, 0);
            _btnRetry.Click += delegate { Retranscribe(); };

            _btnNewZone = CreateLightButton(I18n.T("btn_new_ocr_zone"));
            _btnNewZone.Margin = new Padding(0, 2, 0, 0);
            _btnNewZone.Click += delegate
            {
                Close();
                if (SelectNewRegionRequested != null) SelectNewRegionRequested();
            };

            topRight.Controls.Add(ocrLbl);
            topRight.Controls.Add(_langCombo);
            topRight.Controls.Add(_btnRetry);
            topRight.Controls.Add(_btnNewZone);

            topBar.Controls.Add(topRight);
            topBar.Controls.Add(topLeft);

            Panel editorWrap = new Panel();
            editorWrap.Dock = DockStyle.Fill;
            editorWrap.Padding = new Padding(14, 4, 14, 8);
            editorWrap.BackColor = BackColor;

            _editor = new TextBox();
            _editor.Multiline = true;
            _editor.ScrollBars = ScrollBars.Vertical;
            _editor.BackColor = Color.White;
            _editor.ForeColor = Color.FromArgb(24, 24, 27);
            _editor.BorderStyle = BorderStyle.FixedSingle;
            _editor.Font = new Font("Segoe UI", 10.5f);
            _editor.HideSelection = false;
            _editor.Dock = DockStyle.Fill;
            _editor.TextChanged += delegate { UpdateCounts(); UpdateCopyButtonLabel(); };
            _editor.MouseUp += delegate { UpdateCopyButtonLabel(); };
            _editor.KeyUp += delegate { UpdateCopyButtonLabel(); };
            editorWrap.Controls.Add(_editor);

            Panel bottomBar = new Panel();
            bottomBar.Dock = DockStyle.Bottom;
            bottomBar.Height = 56;
            bottomBar.Padding = new Padding(14, 8, 14, 12);
            bottomBar.BackColor = BackColor;

            FlowLayoutPanel botLeft = new FlowLayoutPanel();
            botLeft.Dock = DockStyle.Left;
            botLeft.AutoSize = true;
            botLeft.WrapContents = false;
            botLeft.FlowDirection = FlowDirection.LeftToRight;
            botLeft.Margin = new Padding(0);
            botLeft.Padding = new Padding(0);

            _langDetectedBadge = new Label();
            _langDetectedBadge.AutoSize = true;
            _langDetectedBadge.BackColor = Color.FromArgb(244, 244, 245);
            _langDetectedBadge.ForeColor = Color.FromArgb(63, 63, 70);
            _langDetectedBadge.Padding = new Padding(8, 5, 8, 5);
            _langDetectedBadge.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _langDetectedBadge.Margin = new Padding(0, 3, 10, 0);

            _countLabel = new Label();
            _countLabel.AutoSize = true;
            _countLabel.ForeColor = Color.FromArgb(113, 113, 122);
            _countLabel.Font = new Font("Segoe UI", 8.5f);
            _countLabel.Margin = new Padding(0, 9, 0, 0);

            botLeft.Controls.Add(_langDetectedBadge);
            botLeft.Controls.Add(_countLabel);

            FlowLayoutPanel botRight = new FlowLayoutPanel();
            botRight.Dock = DockStyle.Right;
            botRight.AutoSize = true;
            botRight.WrapContents = false;
            botRight.FlowDirection = FlowDirection.LeftToRight;
            botRight.Margin = new Padding(0);
            botRight.Padding = new Padding(0);

            Button btnSaveTxt = CreateLightButton(I18n.T("btn_save_txt"));
            btnSaveTxt.Margin = new Padding(0, 0, 8, 0);
            btnSaveTxt.Click += delegate { SaveTxt(); };

            _btnCopy = CreateLightButton(I18n.T("btn_copy_text"));
            _btnCopy.BackColor = Color.FromArgb(242, 92, 5);
            _btnCopy.ForeColor = Color.White;
            _btnCopy.FlatAppearance.BorderColor = Color.FromArgb(194, 65, 12);
            _btnCopy.Margin = new Padding(0, 0, 8, 0);
            _btnCopy.Click += delegate { CopyText(); };

            Button btnClose = CreateLightButton(I18n.T("btn_close"));
            btnClose.Margin = new Padding(0);
            btnClose.Click += delegate { Close(); };

            botRight.Controls.Add(btnSaveTxt);
            botRight.Controls.Add(_btnCopy);
            botRight.Controls.Add(btnClose);

            bottomBar.Controls.Add(botRight);
            bottomBar.Controls.Add(botLeft);

            Controls.Add(editorWrap);
            Controls.Add(topBar);
            Controls.Add(bottomBar);

            PopulateLanguages();
            ApplyOutcome(outcome, autoCopied);
            UpdateCopyButtonLabel();
        }

        public bool VerifyLayoutNoClip()
        {
            CreateControl();
            PerformLayout();
            bool retryOk = _btnRetry.Width >= _btnRetry.PreferredSize.Width;
            bool newOk = _btnNewZone.Width >= _btnNewZone.PreferredSize.Width;
            bool copyOk = _btnCopy.Width >= _btnCopy.PreferredSize.Width;
            return retryOk && newOk && copyOk;
        }

        private static Button CreateLightButton(string text)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            b.Padding = new Padding(10, 4, 10, 4);
            b.MinimumSize = new Size(84, 31);
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = Color.White;
            b.ForeColor = Color.FromArgb(24, 24, 27);
            b.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Color.FromArgb(226, 219, 212);
            b.Cursor = Cursors.Hand;
            return b;
        }

        private void UpdateCopyButtonLabel()
        {
            if (_btnCopy == null || _editor == null) return;
            _btnCopy.Text = _editor.SelectionLength > 0 ? I18n.T("btn_copy_sel") : I18n.T("btn_copy_text");
        }

        private void PopulateLanguages()
        {
            _langCombo.Items.Clear();
            _langCombo.Items.Add(new ComboLangItem { Tag = "auto", Label = I18n.T("ocr_auto_short") });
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
                _statusBadge.Text = I18n.T("ocr_no_text");
                _langDetectedBadge.Visible = false;
            }
            else
            {
                _statusBadge.Text = copied ? I18n.T("ocr_copied_badge") : I18n.T("ocr_done_badge");
                string langName = (outcome != null && !string.IsNullOrEmpty(outcome.LanguageName)) ? outcome.LanguageName : "";
                if (langName.Length > 0)
                {
                    string prefix = (outcome != null && outcome.AutoDetected) ? I18n.T("ocr_detected") : I18n.T("ocr_language");
                    _langDetectedBadge.Text = string.Format("{0}: {1}", prefix, langName);
                    _langDetectedBadge.Visible = true;
                }
                else
                {
                    _langDetectedBadge.Visible = false;
                }
            }
            UpdateCounts();
            UpdateCopyButtonLabel();
        }

        private void UpdateCounts()
        {
            string txt = _editor.Text.Trim();
            if (txt.Length == 0)
            {
                _countLabel.Text = I18n.Tf("ocr_counts", 0, 0);
                return;
            }
            string[] words = txt.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            _countLabel.Text = I18n.Tf("ocr_counts", words.Length, txt.Length);
        }

        private void CopyText()
        {
            string payload = _editor.SelectionLength > 0 ? _editor.SelectedText : _editor.Text;
            if (!string.IsNullOrEmpty(payload))
            {
                Clipboard.SetText(payload);
            }
            _btnCopy.Text = I18n.T("btn_copied");
            Timer t = new Timer();
            t.Interval = 1300;
            t.Tick += delegate
            {
                UpdateCopyButtonLabel();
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
                sfd.Title = I18n.T("dlg_save_txt_title");
                sfd.InitialDirectory = dir;
                sfd.FileName = string.Format("{0}{1}.txt", I18n.T("file_prefix_transcript"), DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
                sfd.Filter = I18n.T("dlg_save_txt_filter");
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
