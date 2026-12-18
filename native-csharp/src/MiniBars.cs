using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CapturUltra
{
    internal sealed class MiniIconButton : Control
    {
        private readonly string _iconName;
        private readonly Color _iconColor;
        private readonly Color _activeIconColor;
        private readonly Color _hoverBg;
        private readonly Color _hoverBorder;
        private bool _hovered;
        private bool _checked;

        public event EventHandler RightClicked;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                }
            }
        }

        public MiniIconButton(string iconName, Color iconColor, Color activeIconColor, Color hoverBg, Color hoverBorder)
        {
            _iconName = iconName;
            _iconColor = iconColor;
            _activeIconColor = activeIconColor;
            _hoverBg = hoverBg;
            _hoverBorder = hoverBorder;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(34, 34);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && Enabled && RightClicked != null)
            {
                RightClicked(this, EventArgs.Empty);
                return;
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            DrawVisual(e.Graphics);
        }

        internal void DrawVisual(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.HighQuality;
            RectangleF r = new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f);

            if (Enabled && _checked)
            {
                // Pastilla naranja pulpo estilo Apple Liquid Glass translúcida con reflejo superior
                using (GraphicsPath gp = Renderer.CreateRoundedRect(r.X, r.Y, r.Width, r.Height, 8.5f))
                using (LinearGradientBrush br = new LinearGradientBrush(r, Color.FromArgb(242, 255, 118, 28), Color.FromArgb(236, 234, 88, 12), 90f))
                using (Pen pen = new Pen(Color.FromArgb(215, 255, 243, 230), 1f))
                {
                    g.FillPath(br, gp);
                    GraphicsState pillSt = g.Save();
                    g.SetClip(gp);
                    RectangleF pillSheen = new RectangleF(r.X, r.Y, r.Width, r.Height * 0.48f);
                    using (LinearGradientBrush sheen = new LinearGradientBrush(
                        pillSheen,
                        Color.FromArgb(90, 255, 255, 255),
                        Color.FromArgb(0, 255, 255, 255),
                        90f))
                    {
                        g.FillRectangle(sheen, pillSheen);
                    }
                    g.Restore(pillSt);
                    g.DrawPath(pen, gp);
                }
            }
            else if (Enabled && _hovered)
            {
                using (GraphicsPath gp = Renderer.CreateRoundedRect(r.X, r.Y, r.Width, r.Height, 8.5f))
                using (SolidBrush br = new SolidBrush(_hoverBg))
                using (Pen pen = new Pen(_hoverBorder, 1f))
                {
                    g.FillPath(br, gp);
                    g.DrawPath(pen, gp);
                }
            }

            Color fg = _checked ? _activeIconColor : (Enabled ? _iconColor : Color.FromArgb(95, _iconColor));
            using (Bitmap bmp = Icons.CreateToolBitmap(_iconName, fg, 20))
            {
                g.DrawImage(bmp, (Width - 20) / 2, (Height - 20) / 2, 20, 20);
            }
        }
    }

    internal class RoundedGlassBar : Panel
    {
        private Bitmap _backdrop;

        public RoundedGlassBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(240, 245, 252);
        }

        public void SetBackdrop(Bitmap blurredBg)
        {
            if (_backdrop != null)
            {
                _backdrop.Dispose();
                _backdrop = null;
            }
            _backdrop = blurredBg;
            Invalidate();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (Width > 2 && Height > 2)
            {
                using (GraphicsPath gp = Renderer.CreateRoundedRect(0, 0, Width, Height, 12f))
                {
                    Region old = Region;
                    Region = new Region(gp);
                    if (old != null) old.Dispose();
                }
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

            using (GraphicsPath gp = Renderer.CreateRoundedRect(r.X, r.Y, r.Width, r.Height, 12f))
            {
                GraphicsState st = g.Save();
                g.SetClip(gp);

                // 1. Fondo real de la pantalla difuminado detrás de la cápsula
                if (_backdrop != null)
                {
                    g.DrawImage(_backdrop, new Rectangle(0, 0, Width, Height), new Rectangle(0, 0, _backdrop.Width, _backdrop.Height), GraphicsUnit.Pixel);
                }
                else
                {
                    g.Clear(Color.FromArgb(238, 243, 250));
                }

                // 2. Velo blanco-cristalino cálido estilo Apple Liquid Glass claro
                using (LinearGradientBrush tint = new LinearGradientBrush(
                    new RectangleF(0, 0, Width, Height),
                    Color.FromArgb(202, 255, 255, 255),
                    Color.FromArgb(168, 252, 245, 238),
                    90f))
                {
                    g.FillRectangle(tint, 0, 0, Width, Height);
                }

                // 3. Reflejo especular luminoso arriba (refracción líquida)
                RectangleF sheenRect = new RectangleF(0, 0, Width, Math.Max(14f, Height * 0.45f));
                using (LinearGradientBrush sheen = new LinearGradientBrush(
                    sheenRect,
                    Color.FromArgb(125, 255, 255, 255),
                    Color.FromArgb(0, 255, 255, 255),
                    90f))
                {
                    g.FillRectangle(sheen, sheenRect);
                }

                g.Restore(st);

                // 4. Doble borde cristalino: brillo interno blanco + contorno exterior sutil para destacarse sobre fondo blanco
                RectangleF innerR = new RectangleF(1.4f, 1.4f, Width - 3.3f, Height - 3.3f);
                using (GraphicsPath innerGp = Renderer.CreateRoundedRect(innerR.X, innerR.Y, innerR.Width, innerR.Height, 11f))
                using (Pen innerGlow = new Pen(Color.FromArgb(230, 255, 255, 255), 1.2f))
                {
                    g.DrawPath(innerGlow, innerGp);
                }

                using (Pen outerRim = new Pen(Color.FromArgb(72, 28, 25, 23), 1.1f))
                {
                    g.DrawPath(outerRim, gp);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
        }

        internal void RenderComposite(Graphics g)
        {
            GraphicsState barSt = g.Save();
            g.TranslateTransform(Left, Top);
            OnPaintBackground(new PaintEventArgs(g, new Rectangle(0, 0, Width, Height)));
            for (int i = 0; i < Controls.Count; i++)
            {
                Control c = Controls[i];
                GraphicsState cs = g.Save();
                g.TranslateTransform(c.Left, c.Top);
                MiniIconButton mb = c as MiniIconButton;
                if (mb != null)
                {
                    mb.DrawVisual(g);
                }
                else
                {
                    RenderChildExtra(g, c);
                }
                g.Restore(cs);
            }
            g.Restore(barSt);
        }

        protected virtual void RenderChildExtra(Graphics g, Control c)
        {
            using (SolidBrush br = new SolidBrush(c.BackColor))
            {
                g.FillRectangle(br, 0, 0, c.Width, c.Height);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _backdrop != null)
            {
                _backdrop.Dispose();
                _backdrop = null;
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class StylePopover : RoundedGlassBar
    {
        private static readonly string[] Palette = new string[]
        {
            "#F25C05", "#EF4444", "#F59E0B", "#10B981", "#2563EB", "#18181B"
        };

        private readonly List<Button> _colorButtons = new List<Button>();
        private readonly List<Button> _sizeButtons = new List<Button>();
        private readonly Button _btnGauss;
        private readonly Button _btnPixel;
        private readonly Button _btnRedact;
        private string _colorHex = "#F25C05";
        private int _size = 2;
        private BlurKind _blurMode = BlurKind.Pixelate;

        public event Action<string> ColorSelected;
        public event Action<int> SizeSelected;
        public event Action<BlurKind> BlurModeSelected;

        public StylePopover()
        {
            int x = 10;
            for (int i = 0; i < Palette.Length; i++)
            {
                string hex = Palette[i];
                Button cbtn = new Button();
                cbtn.FlatStyle = FlatStyle.Flat;
                cbtn.Size = new Size(20, 20);
                cbtn.Location = new Point(x, 10);
                cbtn.BackColor = Renderer.ParseColor(hex);
                cbtn.Tag = hex;
                cbtn.Cursor = Cursors.Hand;
                cbtn.FlatAppearance.BorderSize = 1;
                cbtn.FlatAppearance.BorderColor = Color.FromArgb(110, 15, 23, 42);
                cbtn.Click += delegate
                {
                    SetColor(hex);
                    if (ColorSelected != null) ColorSelected(hex);
                    Hide();
                };
                _colorButtons.Add(cbtn);
                Controls.Add(cbtn);
                x += 25;
            }

            string[] labels = new string[] { "S", "M", "L" };
            int sx = 10;
            for (int i = 0; i < 3; i++)
            {
                int lv = i + 1;
                Button sbtn = CreateOptionButton(labels[i], new Rectangle(sx, 38, 45, 24));
                sbtn.Tag = lv;
                sbtn.Click += delegate
                {
                    SetSize(lv);
                    if (SizeSelected != null) SizeSelected(lv);
                };
                _sizeButtons.Add(sbtn);
                Controls.Add(sbtn);
                sx += 50;
            }

            _btnGauss = CreateOptionButton("Gauss", new Rectangle(10, 68, 46, 24));
            _btnGauss.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _btnGauss.Click += delegate
            {
                SetBlurMode(BlurKind.Gaussian);
                if (BlurModeSelected != null) BlurModeSelected(BlurKind.Gaussian);
            };
            _btnPixel = CreateOptionButton("Pixel", new Rectangle(60, 68, 44, 24));
            _btnPixel.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _btnPixel.Click += delegate
            {
                SetBlurMode(BlurKind.Pixelate);
                if (BlurModeSelected != null) BlurModeSelected(BlurKind.Pixelate);
            };
            _btnRedact = CreateOptionButton("Redact", new Rectangle(108, 68, 47, 24));
            _btnRedact.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _btnRedact.Padding = Padding.Empty;
            _btnRedact.Click += delegate
            {
                SetBlurMode(BlurKind.Redact);
                if (BlurModeSelected != null) BlurModeSelected(BlurKind.Redact);
            };
            Controls.Add(_btnGauss);
            Controls.Add(_btnPixel);
            Controls.Add(_btnRedact);

            SetBlurOptionsVisible(false);
            SetColor("#F25C05");
            SetSize(2);
            SetBlurMode(BlurKind.Pixelate);
        }

        private static Button CreateOptionButton(string text, Rectangle bounds)
        {
            Button b = new Button();
            b.Text = text;
            b.Bounds = bounds;
            b.FlatStyle = FlatStyle.Flat;
            b.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            b.ForeColor = Color.FromArgb(30, 41, 59);
            b.BackColor = Color.FromArgb(245, 248, 252);
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Color.FromArgb(70, 15, 23, 42);
            b.Cursor = Cursors.Hand;
            return b;
        }

        public void SetColor(string hex)
        {
            _colorHex = hex;
            for (int i = 0; i < _colorButtons.Count; i++)
            {
                Button b = _colorButtons[i];
                bool sel = string.Equals((string)b.Tag, hex, StringComparison.OrdinalIgnoreCase);
                b.FlatAppearance.BorderSize = sel ? 2 : 1;
                b.FlatAppearance.BorderColor = sel ? Color.FromArgb(242, 92, 5) : Color.FromArgb(110, 28, 25, 23);
            }
        }

        public void SetSize(int size)
        {
            _size = Math.Max(1, Math.Min(3, size));
            for (int i = 0; i < _sizeButtons.Count; i++)
            {
                Button b = _sizeButtons[i];
                bool sel = ((int)b.Tag) == _size;
                b.BackColor = sel ? Color.FromArgb(242, 92, 5) : Color.FromArgb(250, 248, 246);
                b.ForeColor = sel ? Color.White : Color.FromArgb(30, 41, 59);
                b.FlatAppearance.BorderColor = sel ? Color.FromArgb(194, 65, 12) : Color.FromArgb(70, 28, 25, 23);
            }
        }

        public void SetBlurMode(BlurKind mode)
        {
            _blurMode = mode;
            _btnGauss.BackColor = (mode == BlurKind.Gaussian) ? Color.FromArgb(242, 92, 5) : Color.FromArgb(250, 248, 246);
            _btnGauss.ForeColor = (mode == BlurKind.Gaussian) ? Color.White : Color.FromArgb(30, 41, 59);
            _btnGauss.FlatAppearance.BorderColor = (mode == BlurKind.Gaussian) ? Color.FromArgb(194, 65, 12) : Color.FromArgb(70, 28, 25, 23);
            _btnPixel.BackColor = (mode == BlurKind.Pixelate) ? Color.FromArgb(242, 92, 5) : Color.FromArgb(250, 248, 246);
            _btnPixel.ForeColor = (mode == BlurKind.Pixelate) ? Color.White : Color.FromArgb(30, 41, 59);
            _btnPixel.FlatAppearance.BorderColor = (mode == BlurKind.Pixelate) ? Color.FromArgb(194, 65, 12) : Color.FromArgb(70, 28, 25, 23);
            _btnRedact.BackColor = (mode == BlurKind.Redact) ? Color.FromArgb(242, 92, 5) : Color.FromArgb(250, 248, 246);
            _btnRedact.ForeColor = (mode == BlurKind.Redact) ? Color.White : Color.FromArgb(30, 41, 59);
            _btnRedact.FlatAppearance.BorderColor = (mode == BlurKind.Redact) ? Color.FromArgb(194, 65, 12) : Color.FromArgb(70, 28, 25, 23);
        }

        public void SetBlurOptionsVisible(bool visible)
        {
            _btnGauss.Visible = visible;
            _btnPixel.Visible = visible;
            _btnRedact.Visible = visible;
            Size = new Size(165, visible ? 102 : 72);
            Invalidate();
        }
    }

    internal sealed class ToolsVerticalBar : RoundedGlassBar
    {
        private readonly Dictionary<ToolKind, MiniIconButton> _toolBtns = new Dictionary<ToolKind, MiniIconButton>();
        // Un icono por modo de privacidad: los tres activan la herramienta Blur
        private readonly Dictionary<BlurKind, MiniIconButton> _blurBtns = new Dictionary<BlurKind, MiniIconButton>();
        private ToolKind _activeTool = ToolKind.Arrow;
        private BlurKind _blurMode = BlurKind.Pixelate;
        private readonly Panel _colorSwatch;
        private readonly MiniIconButton _btnUndo;
        private readonly ToolTip _tip = new ToolTip();

        public event Action<ToolKind> ToolChanged;
        public event Action ColorPickerToggled;
        public event Action BlurModeToggleRequested;
        public event Action<BlurKind> BlurModeSelected;
        public event Action UndoRequested;

        public ToolsVerticalBar(string initialColor)
        {
            Width = 44;
            int y = 6;

            ToolKind[] order = new ToolKind[] { ToolKind.Select, ToolKind.Freehand, ToolKind.Line, ToolKind.Arrow, ToolKind.Rect, ToolKind.Blur, ToolKind.Text };
            string[] names = new string[] { "select", "freehand", "line", "arrow", "rect", "blur", "text" };
            string[] tipKeys = new string[]
            {
                "tip_select",
                "tip_freehand",
                "tip_line",
                "tip_arrow",
                "tip_rect",
                "tip_blur_mode",
                "tip_text"
            };

            Color fg = Color.FromArgb(24, 24, 27);
            Color fgActive = Color.White;
            Color hoverBg = Color.FromArgb(28, 242, 92, 5);
            Color hoverBd = Color.FromArgb(80, 242, 92, 5);

            for (int i = 0; i < order.Length; i++)
            {
                ToolKind tk = order[i];
                if (tk == ToolKind.Blur)
                {
                    BlurKind[] modes = new BlurKind[] { BlurKind.Pixelate, BlurKind.Redact, BlurKind.Gaussian };
                    string[] icons = new string[] { "pixelate", "redact", "blur" };
                    for (int m = 0; m < modes.Length; m++)
                    {
                        BlurKind mode = modes[m];
                        MiniIconButton bb = new MiniIconButton(icons[m], fg, fgActive, hoverBg, hoverBd);
                        bb.Location = new Point(5, y);
                        bb.Click += delegate
                        {
                            if (BlurModeSelected != null) BlurModeSelected(mode);
                            SetActiveTool(ToolKind.Blur);
                            if (ToolChanged != null) ToolChanged(ToolKind.Blur);
                        };
                        bb.RightClicked += delegate
                        {
                            SetActiveTool(ToolKind.Blur);
                            if (ToolChanged != null) ToolChanged(ToolKind.Blur);
                            if (BlurModeToggleRequested != null) BlurModeToggleRequested();
                        };
                        _blurBtns[mode] = bb;
                        Controls.Add(bb);
                        y += 37;
                    }
                    continue;
                }
                MiniIconButton btn = new MiniIconButton(names[i], fg, fgActive, hoverBg, hoverBd);
                btn.Location = new Point(5, y);
                btn.Click += delegate
                {
                    SetActiveTool(tk);
                    if (ToolChanged != null) ToolChanged(tk);
                };
                _tip.SetToolTip(btn, I18n.T(tipKeys[i]));
                _toolBtns[tk] = btn;
                Controls.Add(btn);
                y += 37;
            }

            Panel sep = new Panel();
            sep.BackColor = Color.FromArgb(48, 15, 23, 42);
            sep.Bounds = new Rectangle(10, y + 2, 24, 1);
            Controls.Add(sep);
            y += 8;

            _colorSwatch = new Panel();
            _colorSwatch.Size = new Size(24, 24);
            _colorSwatch.Location = new Point(10, y);
            _colorSwatch.BackColor = Color.Transparent;
            _colorSwatch.Cursor = Cursors.Hand;
            _colorSwatch.Paint += OnSwatchPaint;
            _colorSwatch.Click += delegate
            {
                if (ColorPickerToggled != null) ColorPickerToggled();
            };
            _tip.SetToolTip(_colorSwatch, I18n.T("tip_color"));
            Controls.Add(_colorSwatch);
            y += 29;

            _btnUndo = new MiniIconButton("undo", fg, fgActive, hoverBg, hoverBd);
            _btnUndo.Location = new Point(5, y);
            _btnUndo.Click += delegate
            {
                if (UndoRequested != null) UndoRequested();
            };
            _tip.SetToolTip(_btnUndo, I18n.T("tip_undo"));
            Controls.Add(_btnUndo);
            y += 40;

            Height = y;
            SetBlurTips();
            SetColor(initialColor);
            SetActiveTool(ToolKind.Arrow);
            SetHistoryState(false);
        }

        private string _swatchColor = "#F25C05";

        private void OnSwatchPaint(object sender, PaintEventArgs e)
        {
            DrawSwatch(e.Graphics);
        }

        private void DrawSwatch(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.HighQuality;
            RectangleF r = new RectangleF(1f, 1f, _colorSwatch.Width - 2.5f, _colorSwatch.Height - 2.5f);
            using (GraphicsPath gp = Renderer.CreateRoundedRect(r.X, r.Y, r.Width, r.Height, 6f))
            using (SolidBrush br = new SolidBrush(Renderer.ParseColor(_swatchColor)))
            using (Pen outer = new Pen(Color.FromArgb(140, 15, 23, 42), 1.4f))
            using (Pen inner = new Pen(Color.FromArgb(220, 255, 255, 255), 1f))
            {
                g.FillPath(br, gp);
                g.DrawPath(outer, gp);
                RectangleF ir = new RectangleF(2.2f, 2.2f, _colorSwatch.Width - 4.9f, _colorSwatch.Height - 4.9f);
                using (GraphicsPath igp = Renderer.CreateRoundedRect(ir.X, ir.Y, ir.Width, ir.Height, 5f))
                {
                    g.DrawPath(inner, igp);
                }
            }
        }

        protected override void RenderChildExtra(Graphics g, Control c)
        {
            if (c == _colorSwatch) DrawSwatch(g);
            else base.RenderChildExtra(g, c);
        }

        public void SetActiveTool(ToolKind tool)
        {
            _activeTool = tool;
            foreach (KeyValuePair<ToolKind, MiniIconButton> kv in _toolBtns)
            {
                kv.Value.Checked = (kv.Key == tool);
            }
            foreach (KeyValuePair<BlurKind, MiniIconButton> kv in _blurBtns)
            {
                kv.Value.Checked = (tool == ToolKind.Blur && kv.Key == _blurMode);
            }
        }

        private void SetBlurTips()
        {
            MiniIconButton b;
            if (_blurBtns.TryGetValue(BlurKind.Pixelate, out b)) _tip.SetToolTip(b, I18n.T("tip_blur_pixel"));
            if (_blurBtns.TryGetValue(BlurKind.Redact, out b)) _tip.SetToolTip(b, I18n.T("tip_blur_redact"));
            if (_blurBtns.TryGetValue(BlurKind.Gaussian, out b)) _tip.SetToolTip(b, I18n.T("tip_blur_gauss"));
        }

        public void SetColor(string hex)
        {
            _swatchColor = hex;
            _colorSwatch.Invalidate();
        }

        /// Marca el icono del modo activo (si la herramienta Blur está activa).
        public void SetBlurModeTip(BlurKind mode)
        {
            _blurMode = mode;
            SetActiveTool(_activeTool);
        }

        public void RefreshTooltips(BlurKind blurMode)
        {
            MiniIconButton b;
            if (_toolBtns.TryGetValue(ToolKind.Select, out b)) _tip.SetToolTip(b, I18n.T("tip_select"));
            if (_toolBtns.TryGetValue(ToolKind.Freehand, out b)) _tip.SetToolTip(b, I18n.T("tip_freehand"));
            if (_toolBtns.TryGetValue(ToolKind.Line, out b)) _tip.SetToolTip(b, I18n.T("tip_line"));
            if (_toolBtns.TryGetValue(ToolKind.Arrow, out b)) _tip.SetToolTip(b, I18n.T("tip_arrow"));
            if (_toolBtns.TryGetValue(ToolKind.Rect, out b)) _tip.SetToolTip(b, I18n.T("tip_rect"));
            if (_toolBtns.TryGetValue(ToolKind.Text, out b)) _tip.SetToolTip(b, I18n.T("tip_text"));
            SetBlurTips();
            SetBlurModeTip(blurMode);
            _tip.SetToolTip(_colorSwatch, I18n.T("tip_color"));
            _tip.SetToolTip(_btnUndo, I18n.T("tip_undo"));
        }

        public void SetHistoryState(bool canUndo)
        {
            _btnUndo.Enabled = canUndo;
        }

        public Point ColorSwatchTopLeftInParent()
        {
            return new Point(Left + _colorSwatch.Left, Top + _colorSwatch.Top);
        }
    }

    internal sealed class ActionsHorizontalBar : RoundedGlassBar
    {
        private readonly ToolTip _tip = new ToolTip();
        private readonly MiniIconButton _btnOcr;
        private readonly MiniIconButton _btnCopy;
        private readonly MiniIconButton _btnSave;
        private readonly MiniIconButton _btnClose;

        public event Action TranscribeRequested;
        public event Action TranscribeSubRegionRequested;
        public event Action CopyRequested;
        public event Action SaveRequested;
        public event Action CloseRequested;

        public ActionsHorizontalBar()
        {
            Height = 44;
            int x = 6;

            _btnOcr = new MiniIconButton(
                "ocr",
                Color.FromArgb(234, 88, 12),
                Color.White,
                Color.FromArgb(34, 234, 88, 12),
                Color.FromArgb(115, 234, 88, 12));
            _btnOcr.Location = new Point(x, 5);
            _btnOcr.Click += delegate { if (TranscribeRequested != null) TranscribeRequested(); };
            _btnOcr.RightClicked += delegate { if (TranscribeSubRegionRequested != null) TranscribeSubRegionRequested(); };
            Controls.Add(_btnOcr);
            x += 37;

            _btnCopy = new MiniIconButton(
                "copy",
                Color.FromArgb(234, 88, 12),
                Color.White,
                Color.FromArgb(34, 234, 88, 12),
                Color.FromArgb(115, 234, 88, 12));
            _btnCopy.Location = new Point(x, 5);
            _btnCopy.Click += delegate { if (CopyRequested != null) CopyRequested(); };
            Controls.Add(_btnCopy);
            x += 37;

            _btnSave = new MiniIconButton(
                "save",
                Color.FromArgb(234, 88, 12),
                Color.White,
                Color.FromArgb(34, 234, 88, 12),
                Color.FromArgb(115, 234, 88, 12));
            _btnSave.Location = new Point(x, 5);
            _btnSave.Click += delegate { if (SaveRequested != null) SaveRequested(); };
            Controls.Add(_btnSave);
            x += 36;

            Panel sep = new Panel();
            sep.BackColor = Color.FromArgb(48, 15, 23, 42);
            sep.Bounds = new Rectangle(x + 2, 10, 1, 24);
            Controls.Add(sep);
            x += 8;

            _btnClose = new MiniIconButton(
                "close",
                Color.FromArgb(220, 38, 38),
                Color.White,
                Color.FromArgb(34, 220, 38, 38),
                Color.FromArgb(110, 220, 38, 38));
            _btnClose.Location = new Point(x, 5);
            _btnClose.Click += delegate { if (CloseRequested != null) CloseRequested(); };
            Controls.Add(_btnClose);
            x += 40;

            Width = x;
            RefreshTooltips();
        }

        public void RefreshTooltips()
        {
            _tip.SetToolTip(_btnOcr, I18n.T("tip_ocr"));
            _tip.SetToolTip(_btnCopy, I18n.T("tip_copy"));
            _tip.SetToolTip(_btnSave, I18n.T("tip_save"));
            _tip.SetToolTip(_btnClose, I18n.T("tip_close"));
        }
    }
}
