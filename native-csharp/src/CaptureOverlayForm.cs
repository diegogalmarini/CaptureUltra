using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CapturUltra
{
    public sealed class CaptureOverlayForm : Form
    {
        private const int HandleSize = 6;

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        private readonly AppConfig _config;
        private readonly ToolsVerticalBar _toolsBar;
        private readonly ActionsHorizontalBar _actionsBar;
        private readonly StylePopover _stylePopover;
        private readonly TextBox _textInput;

        private Bitmap _desktopBitmap;
        private Rectangle _virtualBounds;
        private Rectangle _selection;
        private bool _hasSelection;
        private bool _autoTranscribe;

        private string _dragMode;
        private Point _dragOrigin;
        private Rectangle _origSelection;

        private readonly List<AnnotationItem> _annotations = new List<AnnotationItem>();
        private readonly Stack<AnnotationItem> _redoStack = new Stack<AnnotationItem>();
        private AnnotationItem _activeAnnotation;

        private Bitmap _blurCache;
        private string _blurCacheKey;

        private ToolKind _currentTool = ToolKind.Arrow;
        private string _currentColor;
        private int _currentSize;
        private int _strokeWidthPx = 5;
        private int _blurRadiusPx = 18;
        private bool _showWidthPreview;
        private Point _lastMousePos;
        private readonly Timer _widthPreviewTimer;
        private BlurKind _currentBlurMode;
        private Point _textAnchor;

        public event Action<string> FinishedCopy;
        public event Action<string> FinishedSave;
        public event Action<Bitmap> TranscribeRequested;
        public event Action Cancelled;

        public CaptureOverlayForm(AppConfig config)
        {
            _config = config;
            _currentColor = config.default_color;
            _currentSize = config.default_stroke_size;
            _strokeWidthPx = Renderer.StrengthToStroke(_currentSize);
            _blurRadiusPx = _currentSize == 1 ? 10 : (_currentSize == 3 ? 28 : 18);
            _currentBlurMode = config.ResolvedBlurMode();

            _widthPreviewTimer = new Timer();
            _widthPreviewTimer.Interval = 900;
            _widthPreviewTimer.Tick += delegate
            {
                _widthPreviewTimer.Stop();
                _showWidthPreview = false;
                Invalidate();
            };

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            DoubleBuffered = true;
            StartPosition = FormStartPosition.Manual;
            Cursor = Cursors.Cross;

            _toolsBar = new ToolsVerticalBar(_currentColor);
            _actionsBar = new ActionsHorizontalBar();
            _stylePopover = new StylePopover();
            _stylePopover.SetColor(_currentColor);
            _stylePopover.SetSize(_currentSize);
            _stylePopover.SetBlurMode(_currentBlurMode);

            _toolsBar.Visible = false;
            _actionsBar.Visible = false;
            _stylePopover.Visible = false;

            _toolsBar.ToolChanged += SetTool;
            _toolsBar.ColorPickerToggled += ToggleStylePopover;
            _toolsBar.BlurModeToggleRequested += ToggleBlurMode;
            _toolsBar.UndoRequested += Undo;

            _actionsBar.TranscribeRequested += TranscribeAndClose;
            _actionsBar.CopyRequested += CopyAndClose;
            _actionsBar.SaveRequested += SaveAndClose;
            _actionsBar.CloseRequested += CancelCapture;

            _stylePopover.ColorSelected += SetColor;
            _stylePopover.SizeSelected += SetSize;
            _stylePopover.BlurModeSelected += SetBlurMode;

            _textInput = new TextBox();
            _textInput.Visible = false;
            _textInput.BackColor = Color.FromArgb(15, 23, 42);
            _textInput.ForeColor = Color.White;
            _textInput.BorderStyle = BorderStyle.FixedSingle;
            _textInput.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            _textInput.Width = 220;
            _textInput.KeyDown += OnTextBoxKeyDown;

            Controls.Add(_toolsBar);
            Controls.Add(_actionsBar);
            Controls.Add(_stylePopover);
            Controls.Add(_textInput);
        }

        public void StartCapture(Bitmap desktopBitmap, Rectangle virtualBounds, bool autoTranscribe)
        {
            DisposeImages();
            _desktopBitmap = desktopBitmap;
            _virtualBounds = virtualBounds;
            _autoTranscribe = autoTranscribe;
            _hasSelection = false;
            _selection = Rectangle.Empty;
            _dragMode = null;
            _annotations.Clear();
            _redoStack.Clear();
            _activeAnnotation = null;
            InvalidateBlurCache();

            _textInput.Visible = false;
            HideBars();
            _toolsBar.SetHistoryState(false);
            _toolsBar.SetBlurModeTip(_currentBlurMode);
            SetTool(ToolKind.Arrow);

            Bounds = virtualBounds;
            Cursor = Cursors.Cross;
            Show();
            BringToFront();
            Activate();
            Focus();
            try { SetForegroundWindow(Handle); } catch { }
            Invalidate();
        }

        private void SetTool(ToolKind tool)
        {
            if (_textInput.Visible) CommitTextInput();
            _currentTool = tool;
            _toolsBar.SetActiveTool(tool);
            _stylePopover.SetBlurOptionsVisible(tool == ToolKind.Blur);
        }

        private void SetColor(string hex)
        {
            _currentColor = hex;
            _config.default_color = hex;
            _toolsBar.SetColor(hex);
            _stylePopover.SetColor(hex);
        }

        private void SetSize(int size)
        {
            _currentSize = Math.Max(1, Math.Min(3, size));
            _strokeWidthPx = _currentSize == 1 ? 3 : (_currentSize == 3 ? 12 : 6);
            _blurRadiusPx = _currentSize == 1 ? 10 : (_currentSize == 3 ? 28 : 18);
            _config.default_stroke_size = _currentSize;
            _config.default_blur_strength = _currentSize;
            _stylePopover.SetSize(_currentSize);
        }

        private void SetBlurMode(BlurKind mode)
        {
            _currentBlurMode = mode;
            _config.default_blur_mode = mode == BlurKind.Pixelate ? "pixelate" : "gaussian";
            _toolsBar.SetBlurModeTip(mode);
            _stylePopover.SetBlurMode(mode);
        }

        private void ToggleBlurMode()
        {
            SetBlurMode(_currentBlurMode == BlurKind.Gaussian ? BlurKind.Pixelate : BlurKind.Gaussian);
        }

        private void ToggleStylePopover()
        {
            if (_stylePopover.Visible)
            {
                _stylePopover.Visible = false;
                return;
            }
            _stylePopover.SetBlurOptionsVisible(_currentTool == ToolKind.Blur);
            Point swatchPt = _toolsBar.ColorSwatchTopLeftInParent();
            int px = _toolsBar.Right + 6;
            if (px + _stylePopover.Width > Width - 6)
            {
                px = _toolsBar.Left - _stylePopover.Width - 6;
            }
            int py = Math.Max(6, Math.Min(swatchPt.Y - _stylePopover.Height / 2 + 10, Height - _stylePopover.Height - 6));
            _stylePopover.Location = new Point(px, py);
            UpdateBarBackdrop(_stylePopover);
            _stylePopover.Visible = true;
            _stylePopover.BringToFront();
        }

        private void UpdateBarBackdrop(RoundedGlassBar bar)
        {
            if (_desktopBitmap == null || bar == null) return;
            Rectangle rect = AnnotationItem.ClampRect(bar.Bounds, _desktopBitmap.Width, _desktopBitmap.Height);
            if (rect.Width < 2 || rect.Height < 2) return;

            // Tomamos la región exacta detrás de la barra y la difuminamos fuerte para efecto Apple Liquid Glass real
            Bitmap slice = new Bitmap(rect.Width, rect.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            slice.SetResolution(96f, 96f);
            using (Graphics g = Graphics.FromImage(slice))
            {
                g.DrawImage(_desktopBitmap, new Rectangle(0, 0, rect.Width, rect.Height), rect, GraphicsUnit.Pixel);
            }
            Renderer.ApplyBlurRegion(slice, new Rectangle(0, 0, slice.Width, slice.Height), BlurKind.Gaussian, 3);
            bar.SetBackdrop(slice);
        }

        private static void DrawSoftBarShadow(Graphics g, Rectangle bounds)
        {
            for (int i = 4; i >= 1; i--)
            {
                int alpha = 12 * (5 - i);
                RectangleF sr = new RectangleF(bounds.X - i * 0.8f, bounds.Y + i * 1.4f, bounds.Width + i * 1.6f, bounds.Height + i * 1.6f);
                using (GraphicsPath gp = Renderer.CreateRoundedRect(sr.X, sr.Y, sr.Width, sr.Height, 12f + i))
                using (SolidBrush br = new SolidBrush(Color.FromArgb(alpha, 15, 23, 42)))
                {
                    g.FillPath(br, gp);
                }
            }
        }

        private void HideBars()
        {
            _toolsBar.Visible = false;
            _actionsBar.Visible = false;
            _stylePopover.Visible = false;
        }

        private void PositionBars()
        {
            if (!_hasSelection || _selection.Width < 8 || _selection.Height < 8)
            {
                HideBars();
                return;
            }
            _stylePopover.Visible = false;

            Screen scr = Screen.FromPoint(PointToScreen(new Point(_selection.Left + _selection.Width / 2, _selection.Top + _selection.Height / 2)));
            Rectangle screenLocal = scr != null ? RectangleToClient(scr.WorkingArea) : ClientRectangle;
            if (screenLocal.Width < Width * 0.5) screenLocal = ClientRectangle;

            int gap = 6;
            int actW = _actionsBar.Width;
            int actH = _actionsBar.Height;
            int toolsW = _toolsBar.Width;
            int toolsH = _toolsBar.Height;

            int ax = Math.Max(screenLocal.Left + 6, Math.Min(_selection.Right - actW, screenLocal.Right - actW - 6));
            int ay;
            if (_selection.Bottom + gap + actH <= screenLocal.Bottom - 4)
                ay = _selection.Bottom + gap;
            else if (_selection.Top - gap - actH >= screenLocal.Top + 4)
                ay = _selection.Top - gap - actH;
            else
                ay = Math.Max(screenLocal.Top + 6, Math.Min(screenLocal.Bottom - actH - 6, _selection.Bottom - actH - 6));

            int tx;
            if (_selection.Right + gap + toolsW <= screenLocal.Right - 4)
                tx = _selection.Right + gap;
            else if (_selection.Left - gap - toolsW >= screenLocal.Left + 4)
                tx = _selection.Left - gap - toolsW;
            else
                tx = Math.Max(screenLocal.Left + 6, _selection.Right - gap - toolsW);

            int ty = Math.Max(screenLocal.Top + 6, Math.Min(_selection.Bottom - toolsH, screenLocal.Bottom - toolsH - 6));

            Rectangle tRect = new Rectangle(tx, ty, toolsW, toolsH);
            Rectangle aRect = new Rectangle(ax, ay, actW, actH);
            if (tRect.IntersectsWith(aRect))
            {
                ty = Math.Max(screenLocal.Top + 6, ay - toolsH - gap);
            }

            _toolsBar.Location = new Point(tx, ty);
            _actionsBar.Location = new Point(ax, ay);
            UpdateBarBackdrop(_toolsBar);
            UpdateBarBackdrop(_actionsBar);
            _toolsBar.Visible = true;
            _actionsBar.Visible = true;
            _toolsBar.BringToFront();
            _actionsBar.BringToFront();
        }

        public static void RenderLiquidGlassPreview(Bitmap desktopSource, Rectangle selection, IList<AnnotationItem> anns, string outPath, Point? widthPreviewPoint = null, int previewWidthPx = 0)
        {
            AppConfig tmpCfg = new AppConfig();
            using (CaptureOverlayForm form = new CaptureOverlayForm(tmpCfg))
            using (Bitmap bgCopy = new Bitmap(desktopSource))
            {
                bgCopy.SetResolution(96f, 96f);
                form.Size = bgCopy.Size;
                form._desktopBitmap = bgCopy;
                form._hasSelection = true;
                form._selection = selection;
                if (anns != null) form._annotations.AddRange(anns);
                form._toolsBar.SetHistoryState(form._annotations.Count > 0);
                if (widthPreviewPoint.HasValue && previewWidthPx >= 2)
                {
                    form._strokeWidthPx = previewWidthPx;
                    form._lastMousePos = widthPreviewPoint.Value;
                    form._showWidthPreview = true;
                }
                form.PositionBars();
                form.CreateControl();

                using (Bitmap canvas = new Bitmap(bgCopy.Width, bgCopy.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    canvas.SetResolution(96f, 96f);
                    using (Graphics g = Graphics.FromImage(canvas))
                    {
                        form.OnPaint(new PaintEventArgs(g, new Rectangle(0, 0, canvas.Width, canvas.Height)));

                        RoundedGlassBar[] bars = new RoundedGlassBar[] { form._toolsBar, form._actionsBar };
                        for (int i = 0; i < bars.Length; i++)
                        {
                            DrawSoftBarShadow(g, bars[i].Bounds);
                            bars[i].RenderComposite(g);
                        }
                    }
                    canvas.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
                }
                form._desktopBitmap = null;
            }
        }

        private void InvalidateBlurCache()
        {
            if (_blurCache != null)
            {
                _blurCache.Dispose();
                _blurCache = null;
            }
            _blurCacheKey = null;
        }

        private Bitmap GetBlurredCrop()
        {
            if (_desktopBitmap == null || !_hasSelection || _selection.Width < 2 || _selection.Height < 2)
                return null;

            List<AnnotationItem> blurs = new List<AnnotationItem>();
            for (int i = 0; i < _annotations.Count; i++)
            {
                if (_annotations[i].Kind == ToolKind.Blur) blurs.Add(_annotations[i]);
            }
            if (_activeAnnotation != null && _activeAnnotation.Kind == ToolKind.Blur && _activeAnnotation.Bounds.Width >= 2 && _activeAnnotation.Bounds.Height >= 2)
            {
                blurs.Add(_activeAnnotation);
            }
            if (blurs.Count == 0) return null;

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append(_selection.ToString());
            for (int i = 0; i < blurs.Count; i++)
            {
                sb.Append('|').Append(blurs[i].Bounds.ToString()).Append((int)blurs[i].BlurMode).Append(blurs[i].Strength);
            }
            string key = sb.ToString();
            if (key == _blurCacheKey && _blurCache != null)
            {
                return _blurCache;
            }
            if (_blurCache != null) _blurCache.Dispose();
            _blurCache = Renderer.ApplyBlursToCrop(_desktopBitmap, _selection, blurs);
            _blurCacheKey = key;
            return _blurCache;
        }

        private Dictionary<string, Rectangle> GetHandleRects()
        {
            Dictionary<string, Rectangle> map = new Dictionary<string, Rectangle>();
            if (!_hasSelection) return map;
            int cx = _selection.Left + _selection.Width / 2;
            int cy = _selection.Top + _selection.Height / 2;
            int half = HandleSize / 2;
            map["tl"] = new Rectangle(_selection.Left - half, _selection.Top - half, HandleSize, HandleSize);
            map["t"] = new Rectangle(cx - half, _selection.Top - half, HandleSize, HandleSize);
            map["tr"] = new Rectangle(_selection.Right - half, _selection.Top - half, HandleSize, HandleSize);
            map["r"] = new Rectangle(_selection.Right - half, cy - half, HandleSize, HandleSize);
            map["br"] = new Rectangle(_selection.Right - half, _selection.Bottom - half, HandleSize, HandleSize);
            map["b"] = new Rectangle(cx - half, _selection.Bottom - half, HandleSize, HandleSize);
            map["bl"] = new Rectangle(_selection.Left - half, _selection.Bottom - half, HandleSize, HandleSize);
            map["l"] = new Rectangle(_selection.Left - half, cy - half, HandleSize, HandleSize);
            return map;
        }

        private string HitTestHandle(Point p)
        {
            foreach (KeyValuePair<string, Rectangle> kv in GetHandleRects())
            {
                Rectangle hit = Rectangle.Inflate(kv.Value, 5, 5);
                if (hit.Contains(p)) return kv.Key;
            }
            return null;
        }

        private static Cursor CursorForHandle(string h)
        {
            if (h == "tl" || h == "br") return Cursors.SizeNWSE;
            if (h == "tr" || h == "bl") return Cursors.SizeNESW;
            if (h == "t" || h == "b") return Cursors.SizeNS;
            if (h == "l" || h == "r") return Cursors.SizeWE;
            return Cursors.Cross;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (_desktopBitmap == null) return;
            Graphics g = e.Graphics;
            g.DrawImage(_desktopBitmap, 0, 0, _desktopBitmap.Width, _desktopBitmap.Height);

            using (SolidBrush dimBrush = new SolidBrush(Color.FromArgb(125, 0, 0, 0)))
            {
                if (!_hasSelection || _selection.Width < 2 || _selection.Height < 2)
                {
                    g.FillRectangle(dimBrush, ClientRectangle);
                    DrawHintBanner(g);
                    return;
                }

                // 4 bandas oscuras alrededor del recorte
                g.FillRectangle(dimBrush, 0, 0, Width, _selection.Top);
                g.FillRectangle(dimBrush, 0, _selection.Bottom, Width, Height - _selection.Bottom);
                g.FillRectangle(dimBrush, 0, _selection.Top, _selection.Left, _selection.Height);
                g.FillRectangle(dimBrush, _selection.Right, _selection.Top, Width - _selection.Right, _selection.Height);
            }

            Bitmap blurredCrop = GetBlurredCrop();
            if (blurredCrop != null)
            {
                g.DrawImage(blurredCrop, _selection.Left, _selection.Top, blurredCrop.Width, blurredCrop.Height);
            }

            GraphicsState st = g.Save();
            g.SetClip(_selection);
            for (int i = 0; i < _annotations.Count; i++)
            {
                Renderer.DrawVectorAnnotation(g, _annotations[i], 0, 0);
            }
            if (_activeAnnotation != null)
            {
                if (_activeAnnotation.Kind == ToolKind.Blur)
                {
                    using (Pen bp = new Pen(Color.FromArgb(56, 189, 248), 1.5f))
                    {
                        bp.DashStyle = DashStyle.Dash;
                        g.DrawRectangle(bp, _activeAnnotation.Bounds);
                    }
                }
                else
                {
                    Renderer.DrawVectorAnnotation(g, _activeAnnotation, 0, 0);
                }
            }
            g.Restore(st);

            // Marco minimalista punteado de alto contraste (1 px oscuro + 1 px discontinuo blanco)
            using (Pen darkPen = new Pen(Color.FromArgb(175, 0, 0, 0), 1f))
            {
                g.DrawRectangle(darkPen, _selection);
            }
            using (Pen dashPen = new Pen(Color.FromArgb(235, 255, 255, 255), 1f))
            {
                dashPen.DashPattern = new float[] { 4f, 4f };
                g.DrawRectangle(dashPen, _selection);
            }

            // Tiradores 6x6 con contorno naranja pulpo cálido
            using (Pen hp = new Pen(Color.FromArgb(234, 88, 12), 1.1f))
            using (SolidBrush hb = new SolidBrush(Color.White))
            {
                foreach (Rectangle hr in GetHandleRects().Values)
                {
                    g.FillRectangle(hb, hr);
                    g.DrawRectangle(hp, hr);
                }
            }

            // Pastilla compacta de dimensiones
            string dimText = string.Format("{0}×{1}", _selection.Width, _selection.Height);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (Font f = new Font("Segoe UI", 9f, FontStyle.Bold))
            {
                SizeF sz = g.MeasureString(dimText, f);
                int tw = (int)Math.Ceiling(sz.Width) + 10;
                int th = (int)Math.Ceiling(sz.Height) + 4;
                int by = _selection.Top - th - 5 >= 4 ? _selection.Top - th - 5 : _selection.Top + 5;
                RectangleF badge = new RectangleF(_selection.Left, by, tw, th);
                using (GraphicsPath gp = Renderer.CreateRoundedRect(badge.X, badge.Y, badge.Width, badge.Height, 4f))
                using (SolidBrush bb = new SolidBrush(Color.FromArgb(220, 17, 19, 24)))
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(248, 250, 252)))
                {
                    g.FillPath(bb, gp);
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(dimText, f, tb, badge, sf);
                }
            }

            if (_toolsBar.Visible) DrawSoftBarShadow(g, _toolsBar.Bounds);
            if (_actionsBar.Visible) DrawSoftBarShadow(g, _actionsBar.Bounds);

            if (_showWidthPreview)
            {
                DrawWidthPreviewCircle(g, _lastMousePos);
            }
        }

        private void DrawWidthPreviewCircle(Graphics g, Point center)
        {
            bool isBlur = (_currentTool == ToolKind.Blur);
            int dia = isBlur ? _blurRadiusPx : _strokeWidthPx;
            float r = dia / 2.0f;
            float x = center.X - r;
            float y = center.Y - r;

            g.SmoothingMode = SmoothingMode.HighQuality;
            Color fillCol = isBlur ? Color.FromArgb(150, 255, 237, 213) : Renderer.ParseColor(_currentColor);

            using (SolidBrush br = new SolidBrush(fillCol))
            {
                g.FillEllipse(br, x, y, dia, dia);
            }
            using (Pen outerDark = new Pen(Color.FromArgb(180, 15, 23, 42), 1.4f))
            using (Pen innerLight = new Pen(Color.FromArgb(240, 255, 255, 255), 1.2f))
            {
                g.DrawEllipse(outerDark, x - 1.5f, y - 1.5f, dia + 3f, dia + 3f);
                g.DrawEllipse(innerLight, x - 0.5f, y - 0.5f, dia + 1f, dia + 1f);
            }

            string label = isBlur ? string.Format("Blur {0} px", dia) : string.Format("{0} px", dia);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (Font f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            {
                SizeF sz = g.MeasureString(label, f);
                float pw = sz.Width + 12f;
                float ph = sz.Height + 4f;
                float px = Math.Min(Width - pw - 6f, center.X + r + 10f);
                float py = Math.Max(6f, Math.Min(Height - ph - 6f, center.Y - ph / 2f));
                RectangleF pill = new RectangleF(px, py, pw, ph);
                using (GraphicsPath gp = Renderer.CreateRoundedRect(pill.X, pill.Y, pill.Width, pill.Height, 6f))
                using (SolidBrush pbg = new SolidBrush(Color.FromArgb(236, 255, 255, 255)))
                using (Pen pbd = new Pen(Color.FromArgb(120, 234, 88, 12), 1f))
                using (SolidBrush pfg = new SolidBrush(Color.FromArgb(24, 24, 27)))
                {
                    g.FillPath(pbg, gp);
                    g.DrawPath(pbd, gp);
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(label, f, pfg, pill, sf);
                }
            }
        }

        private void DrawHintBanner(Graphics g)
        {
            string msg = "Arrastra para seleccionar · Doble clic: pantalla completa · Esc: cancelar";
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (Font f = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            {
                SizeF sz = g.MeasureString(msg, f);
                float bw = sz.Width + 26f;
                float bh = sz.Height + 14f;
                Rectangle area = RectangleToClient(Screen.PrimaryScreen.WorkingArea);
                float cx = area.Left + area.Width / 2f;
                float ty = area.Top + 18f;
                RectangleF rect = new RectangleF(cx - bw / 2f, ty, bw, bh);
                using (GraphicsPath gp = Renderer.CreateRoundedRect(rect.X, rect.Y, rect.Width, rect.Height, 8f))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(224, 24, 24, 27)))
                using (Pen bd = new Pen(Color.FromArgb(110, 255, 138, 51), 1f))
                using (SolidBrush fg = new SolidBrush(Color.White))
                {
                    g.FillPath(bg, gp);
                    g.DrawPath(bd, gp);
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(msg, f, fg, rect, sf);
                }
            }
        }

        private Point ClampToSelection(Point p)
        {
            if (!_hasSelection) return p;
            return new Point(
                Math.Max(_selection.Left, Math.Min(p.X, _selection.Right)),
                Math.Max(_selection.Top, Math.Min(p.Y, _selection.Bottom)));
        }

        private void SelectFullMonitorAt(Point clientPoint)
        {
            if (_desktopBitmap == null) return;
            Screen scr = Screen.FromPoint(PointToScreen(clientPoint));
            Rectangle fullRect = AnnotationItem.ClampRect(
                scr != null ? RectangleToClient(scr.Bounds) : new Rectangle(0, 0, _desktopBitmap.Width, _desktopBitmap.Height),
                _desktopBitmap.Width,
                _desktopBitmap.Height);
            if (fullRect.Width < 16 || fullRect.Height < 16)
            {
                fullRect = new Rectangle(0, 0, _desktopBitmap.Width, _desktopBitmap.Height);
            }
            _dragMode = null;
            _activeAnnotation = null;
            _selection = fullRect;
            _hasSelection = true;
            InvalidateBlurCache();
            PositionBars();
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right)
            {
                if (_hasSelection)
                {
                    _hasSelection = false;
                    _selection = Rectangle.Empty;
                    _annotations.Clear();
                    _redoStack.Clear();
                    _activeAnnotation = null;
                    InvalidateBlurCache();
                    HideBars();
                    _textInput.Visible = false;
                    Cursor = Cursors.Cross;
                    Invalidate();
                }
                else
                {
                    CancelCapture();
                }
                return;
            }

            if (e.Button != MouseButtons.Left || _desktopBitmap == null) return;
            if (_textInput.Visible) CommitTextInput();
            if (_stylePopover.Visible) _stylePopover.Visible = false;

            if (e.Clicks == 2)
            {
                SelectFullMonitorAt(e.Location);
                return;
            }

            Point p = e.Location;
            if (!_hasSelection)
            {
                _dragMode = "select";
                _dragOrigin = p;
                _selection = new Rectangle(p.X, p.Y, 0, 0);
                _hasSelection = true;
                HideBars();
                Invalidate();
                return;
            }

            string handle = HitTestHandle(p);
            if (handle != null)
            {
                _dragMode = "resize:" + handle;
                _dragOrigin = p;
                _origSelection = _selection;
                HideBars();
                return;
            }

            if (!_selection.Contains(p))
            {
                if (_annotations.Count == 0)
                {
                    _dragMode = "select";
                    _dragOrigin = p;
                    _selection = new Rectangle(p.X, p.Y, 0, 0);
                    HideBars();
                    Invalidate();
                }
                return;
            }

            if ((ModifierKeys & Keys.Alt) == Keys.Alt)
            {
                _dragMode = "move";
                _dragOrigin = p;
                _origSelection = _selection;
                HideBars();
                return;
            }

            if (_currentTool == ToolKind.Text)
            {
                OpenTextInput(p);
                return;
            }

            _dragMode = "draw";
            Point cp = ClampToSelection(p);
            _dragOrigin = cp;
            AnnotationItem item = new AnnotationItem();
            item.Kind = _currentTool;
            item.ColorHex = _currentColor;
            item.Strength = _currentSize;
            item.StrokeWidthPx = _strokeWidthPx;
            item.BlurRadiusPx = _blurRadiusPx;
            item.BlurMode = _currentBlurMode;
            item.StartPoint = cp;
            item.EndPoint = cp;
            item.Bounds = new Rectangle(cp.X, cp.Y, 0, 0);
            item.Points = new List<Point> { cp };
            _activeAnnotation = item;
            Invalidate();
        }

        private static Point SnapPoint45(Point origin, Point target)
        {
            int dx = target.X - origin.X;
            int dy = target.Y - origin.Y;
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 2.0) return target;
            double angle = Math.Atan2(dy, dx);
            double snapped = Math.Round(angle / (Math.PI / 4.0)) * (Math.PI / 4.0);
            return new Point(
                origin.X + (int)Math.Round(Math.Cos(snapped) * len),
                origin.Y + (int)Math.Round(Math.Sin(snapped) * len));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_desktopBitmap == null) return;
            Point p = e.Location;
            _lastMousePos = p;

            if (_dragMode == null)
            {
                if (_hasSelection)
                {
                    string h = HitTestHandle(p);
                    if (h != null) Cursor = CursorForHandle(h);
                    else if (_selection.Contains(p)) Cursor = Cursors.Cross;
                    else Cursor = Cursors.Default;
                }
                else
                {
                    Cursor = Cursors.Cross;
                }
                if (_showWidthPreview) Invalidate();
                return;
            }

            if (_dragMode == "select")
            {
                _selection = AnnotationItem.ClampRect(
                    AnnotationItem.NormalizeRect(_dragOrigin.X, _dragOrigin.Y, p.X, p.Y),
                    Width, Height);
                Invalidate();
            }
            else if (_dragMode == "move")
            {
                int dx = p.X - _dragOrigin.X;
                int dy = p.Y - _dragOrigin.Y;
                int nx = Math.Max(0, Math.Min(_origSelection.X + dx, Width - _origSelection.Width));
                int ny = Math.Max(0, Math.Min(_origSelection.Y + dy, Height - _origSelection.Height));
                _selection = new Rectangle(nx, ny, _origSelection.Width, _origSelection.Height);
                InvalidateBlurCache();
                Invalidate();
            }
            else if (_dragMode.StartsWith("resize:"))
            {
                string handle = _dragMode.Substring(7);
                ResizeSelection(handle, p);
                InvalidateBlurCache();
                Invalidate();
            }
            else if (_dragMode == "draw" && _activeAnnotation != null)
            {
                Point cp = ClampToSelection(p);
                if (_activeAnnotation.Kind == ToolKind.Arrow || _activeAnnotation.Kind == ToolKind.Line)
                {
                    if ((ModifierKeys & Keys.Shift) == Keys.Shift)
                    {
                        cp = ClampToSelection(SnapPoint45(_dragOrigin, cp));
                    }
                    _activeAnnotation.EndPoint = cp;
                }
                else if (_activeAnnotation.Kind == ToolKind.Blur || _activeAnnotation.Kind == ToolKind.Rect)
                {
                    _activeAnnotation.Bounds = AnnotationItem.NormalizeRect(_dragOrigin.X, _dragOrigin.Y, cp.X, cp.Y);
                }
                else if (_activeAnnotation.Kind == ToolKind.Freehand)
                {
                    List<Point> pts = _activeAnnotation.Points;
                    Point last = pts[pts.Count - 1];
                    if (Math.Abs(last.X - cp.X) >= 2 || Math.Abs(last.Y - cp.Y) >= 2)
                    {
                        pts.Add(cp);
                    }
                }
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || _dragMode == null) return;
            string mode = _dragMode;
            _dragMode = null;

            if (mode == "select")
            {
                if (_selection.Width < 8 || _selection.Height < 8)
                {
                    _hasSelection = false;
                    _selection = Rectangle.Empty;
                    HideBars();
                }
                else
                {
                    if (_autoTranscribe)
                    {
                        TranscribeAndClose();
                        return;
                    }
                    PositionBars();
                }
                Invalidate();
            }
            else if (mode == "move" || mode.StartsWith("resize:"))
            {
                if (_selection.Width >= 8 && _selection.Height >= 8)
                {
                    PositionBars();
                }
                Invalidate();
            }
            else if (mode == "draw" && _activeAnnotation != null)
            {
                AnnotationItem item = _activeAnnotation;
                _activeAnnotation = null;
                if (item.IsMeaningful())
                {
                    _annotations.Add(item);
                    _redoStack.Clear();
                    _toolsBar.SetHistoryState(_annotations.Count > 0);
                    if (item.Kind == ToolKind.Blur) InvalidateBlurCache();
                }
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!_hasSelection) return;

            int dir = e.Delta > 0 ? 1 : (e.Delta < 0 ? -1 : 0);
            if (dir == 0) return;

            if (_currentTool == ToolKind.Blur)
            {
                _blurRadiusPx = Math.Max(8, Math.Min(36, _blurRadiusPx + dir * 3));
                _currentSize = _blurRadiusPx <= 13 ? 1 : (_blurRadiusPx >= 24 ? 3 : 2);
                _config.default_blur_strength = _currentSize;
                _stylePopover.SetSize(_currentSize);
            }
            else
            {
                int step = (_strokeWidthPx >= 8) ? 2 : 1;
                _strokeWidthPx = Math.Max(2, Math.Min(24, _strokeWidthPx + dir * step));
                _currentSize = _strokeWidthPx <= 4 ? 1 : (_strokeWidthPx >= 10 ? 3 : 2);
                _config.default_stroke_size = _currentSize;
                _stylePopover.SetSize(_currentSize);
            }

            _lastMousePos = e.Location;
            _showWidthPreview = true;
            _widthPreviewTimer.Stop();
            _widthPreviewTimer.Start();
            Invalidate();
        }

        private void ResizeSelection(string handle, Point p)
        {
            int left = _origSelection.Left;
            int top = _origSelection.Top;
            int right = _origSelection.Right;
            int bottom = _origSelection.Bottom;

            int px = Math.Max(0, Math.Min(p.X, Width));
            int py = Math.Max(0, Math.Min(p.Y, Height));

            if (handle.IndexOf('l') >= 0) left = Math.Min(px, right - 10);
            if (handle.IndexOf('r') >= 0) right = Math.Max(px, left + 10);
            if (handle.IndexOf('t') >= 0) top = Math.Min(py, bottom - 10);
            if (handle.IndexOf('b') >= 0) bottom = Math.Max(py, top + 10);

            _selection = new Rectangle(left, top, right - left, bottom - top);
        }

        private void OpenTextInput(Point p)
        {
            _textAnchor = ClampToSelection(p);
            _textInput.Text = "";
            int x = Math.Max(4, Math.Min(p.X, Width - _textInput.Width - 4));
            int y = Math.Max(4, Math.Min(p.Y - 14, Height - _textInput.Height - 4));
            _textInput.Location = new Point(x, y);
            _textInput.Visible = true;
            _textInput.BringToFront();
            _textInput.Focus();
        }

        private void OnTextBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                CommitTextInput();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                _textInput.Visible = false;
                Focus();
            }
        }

        private void CommitTextInput()
        {
            if (!_textInput.Visible) return;
            string txt = _textInput.Text.Trim();
            _textInput.Visible = false;
            if (txt.Length > 0)
            {
                AnnotationItem item = new AnnotationItem();
                item.Kind = ToolKind.Text;
                item.StartPoint = _textAnchor;
                item.TextValue = txt;
                item.ColorHex = _currentColor;
                item.Strength = _currentSize;
                item.StrokeWidthPx = _strokeWidthPx;
                _annotations.Add(item);
                _redoStack.Clear();
                _toolsBar.SetHistoryState(true);
                Invalidate();
            }
            Focus();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                if (_textInput.Visible)
                {
                    _textInput.Visible = false;
                    Focus();
                    return;
                }
                CancelCapture();
                return;
            }
            if (_textInput.Visible)
            {
                base.OnKeyDown(e);
                return;
            }

            if (e.Control && e.KeyCode == Keys.A) { SelectFullMonitorAt(PointToClient(Cursor.Position)); e.Handled = true; return; }
            if (e.Control && e.KeyCode == Keys.Z) { Undo(); e.Handled = true; return; }
            if (e.Control && e.KeyCode == Keys.Y) { Redo(); e.Handled = true; return; }
            if (e.Control && e.KeyCode == Keys.C) { CopyAndClose(); e.Handled = true; return; }
            if (e.Control && e.KeyCode == Keys.S) { SaveAndClose(); e.Handled = true; return; }
            if (e.Control && e.Shift && e.KeyCode == Keys.T) { TranscribeAndClose(); e.Handled = true; return; }

            if (!e.Control && !e.Alt)
            {
                if (e.KeyCode == Keys.A) SetTool(ToolKind.Arrow);
                else if (e.KeyCode == Keys.L) SetTool(ToolKind.Line);
                else if (e.KeyCode == Keys.B) SetTool(ToolKind.Blur);
                else if (e.KeyCode == Keys.R) SetTool(ToolKind.Rect);
                else if (e.KeyCode == Keys.P) SetTool(ToolKind.Freehand);
                else if (e.KeyCode == Keys.T) SetTool(ToolKind.Text);
                else if (e.KeyCode == Keys.O) TranscribeAndClose();
                else if (e.KeyCode == Keys.Enter) CopyAndClose();
            }
            base.OnKeyDown(e);
        }

        public void Undo()
        {
            if (_annotations.Count == 0) return;
            AnnotationItem item = _annotations[_annotations.Count - 1];
            _annotations.RemoveAt(_annotations.Count - 1);
            _redoStack.Push(item);
            if (item.Kind == ToolKind.Blur) InvalidateBlurCache();
            _toolsBar.SetHistoryState(_annotations.Count > 0);
            Invalidate();
        }

        public void Redo()
        {
            if (_redoStack.Count == 0) return;
            AnnotationItem item = _redoStack.Pop();
            _annotations.Add(item);
            if (item.Kind == ToolKind.Blur) InvalidateBlurCache();
            _toolsBar.SetHistoryState(_annotations.Count > 0);
            Invalidate();
        }

        private Rectangle EffectiveCrop()
        {
            if (_desktopBitmap == null) return Rectangle.Empty;
            if (_hasSelection && _selection.Width >= 2 && _selection.Height >= 2)
            {
                return AnnotationItem.ClampRect(_selection, _desktopBitmap.Width, _desktopBitmap.Height);
            }
            return new Rectangle(0, 0, _desktopBitmap.Width, _desktopBitmap.Height);
        }

        private void TranscribeAndClose()
        {
            if (_textInput.Visible) CommitTextInput();
            if (_desktopBitmap == null) return;
            Rectangle crop = EffectiveCrop();
            Bitmap cropped = Renderer.ApplyBlursToCrop(_desktopBitmap, crop, _annotations);
            CleanupAndHide();
            if (TranscribeRequested != null) TranscribeRequested(cropped);
            else cropped.Dispose();
        }

        private void CopyAndClose()
        {
            if (_textInput.Visible) CommitTextInput();
            if (_desktopBitmap == null) return;
            Rectangle crop = EffectiveCrop();
            string dims;
            using (Bitmap rendered = Renderer.RenderAnnotated(_desktopBitmap, crop, _annotations))
            {
                Renderer.CopyToClipboard(rendered);
                dims = string.Format("{0} × {1} px", rendered.Width, rendered.Height);
            }
            CleanupAndHide();
            if (FinishedCopy != null) FinishedCopy(dims);
        }

        private void SaveAndClose()
        {
            if (_textInput.Visible) CommitTextInput();
            if (_desktopBitmap == null) return;
            Rectangle crop = EffectiveCrop();
            string dir = _config.ResolvedSaveDir();
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string defaultName = string.Format("Captura_{0}.png", DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
            string target = Path.Combine(dir, defaultName);

            if (!_config.quick_save)
            {
                HideBars();
                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Title = "Guardar captura PNG";
                    sfd.InitialDirectory = dir;
                    sfd.FileName = defaultName;
                    sfd.Filter = "Imágenes PNG (*.png)|*.png";
                    if (sfd.ShowDialog(this) != DialogResult.OK)
                    {
                        PositionBars();
                        Activate();
                        Focus();
                        return;
                    }
                    target = sfd.FileName;
                    _config.save_dir = Path.GetDirectoryName(target);
                    _config.Save();
                }
            }

            Renderer.ExportPng(_desktopBitmap, crop, _annotations, target);
            CleanupAndHide();
            if (FinishedSave != null) FinishedSave(target);
        }

        private void CancelCapture()
        {
            CleanupAndHide();
            if (Cancelled != null) Cancelled();
        }

        private void CleanupAndHide()
        {
            _widthPreviewTimer.Stop();
            _showWidthPreview = false;
            _textInput.Visible = false;
            HideBars();
            Hide();
            DisposeImages();
        }

        private void DisposeImages()
        {
            InvalidateBlurCache();
            if (_desktopBitmap != null)
            {
                _desktopBitmap.Dispose();
                _desktopBitmap = null;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                CancelCapture();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _widthPreviewTimer.Dispose();
                DisposeImages();
            }
            base.Dispose(disposing);
        }
    }
}
