using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;

namespace CapturUltra
{
    public static class Icons
    {
        private const uint IMAGE_ICON = 1;
        private const int SM_CXSMICON = 49;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandleW(string lpModuleName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadImageW(IntPtr hInst, IntPtr lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public static Icon LoadAppIcon()
        {
            return LoadAppIcon(32);
        }

        public static Icon LoadTrayIcon()
        {
            int sz = 20;
            try
            {
                int metric = GetSystemMetrics(SM_CXSMICON);
                if (metric > 0)
                {
                    sz = Math.Max(16, Math.Min(64, metric));
                }
            }
            catch { }
            return LoadAppIcon(sz);
        }

        public static Icon LoadAppIcon(int size)
        {
            try
            {
                IntPtr hMod = GetModuleHandleW(null);
                if (hMod != IntPtr.Zero)
                {
                    IntPtr hIcon = LoadImageW(hMod, (IntPtr)32512, IMAGE_ICON, size, size, 0);
                    if (hIcon == IntPtr.Zero)
                    {
                        hIcon = LoadImageW(hMod, (IntPtr)1, IMAGE_ICON, size, size, 0);
                    }
                    if (hIcon != IntPtr.Zero)
                    {
                        try
                        {
                            using (Icon raw = Icon.FromHandle(hIcon))
                            {
                                return (Icon)raw.Clone();
                            }
                        }
                        finally
                        {
                            DestroyIcon(hIcon);
                        }
                    }
                }
            }
            catch { }

            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(exePath))
                {
                    Icon ico = Icon.ExtractAssociatedIcon(exePath);
                    if (ico != null) return ico;
                }
            }
            catch { }

            using (Bitmap bmp = CreateAppBitmap(size))
            {
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        public static Bitmap LoadAppBitmap(int size)
        {
            using (Icon ico = LoadAppIcon(size))
            using (Bitmap raw = ico.ToBitmap())
            {
                Bitmap outBmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(outBmp))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(raw, 0, 0, size, size);
                }
                return outBmp;
            }
        }

        public static Bitmap CreateAppBitmap(int s)
        {
            Bitmap bmp = new Bitmap(s, s);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                float m = s * 0.14f;
                float seg = s * 0.22f;
                using (Pen p = new Pen(Color.FromArgb(242, 92, 5), Math.Max(2f, s * 0.115f)))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawLine(p, m, m + seg, m, m);
                    g.DrawLine(p, m, m, m + seg, m);
                    g.DrawLine(p, s - m - seg, m, s - m, m);
                    g.DrawLine(p, s - m, m, s - m, m + seg);
                    g.DrawLine(p, m, s - m - seg, m, s - m);
                    g.DrawLine(p, m, s - m, m + seg, s - m);
                    g.DrawLine(p, s - m - seg, s - m, s - m, s - m);
                    g.DrawLine(p, s - m, s - m - seg, s - m, s - m);
                }
                float r = s * 0.16f;
                using (SolidBrush br = new SolidBrush(Color.FromArgb(255, 138, 51)))
                {
                    g.FillEllipse(br, s * 0.5f - r, s * 0.5f - r, r * 2f, r * 2f);
                }
            }
            return bmp;
        }

        public static Bitmap CreateToolBitmap(string name, Color fg, int size)
        {
            // Renderizado con supersampling 4x para líneas sedosas tipo SF Symbols
            int hi = size * 4;
            using (Bitmap hiBmp = new Bitmap(hi, hi, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(hiBmp))
                {
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    float s = hi;
                    float stroke = Math.Max(4.5f, s * 0.088f);

                    using (Pen pen = new Pen(fg, stroke))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        pen.LineJoin = LineJoin.Round;

                        if (name == "select")
                        {
                            PointF[] ptr = new PointF[]
                            {
                                new PointF(s * 0.26f, s * 0.16f),
                                new PointF(s * 0.26f, s * 0.78f),
                                new PointF(s * 0.43f, s * 0.62f),
                                new PointF(s * 0.56f, s * 0.84f),
                                new PointF(s * 0.67f, s * 0.79f),
                                new PointF(s * 0.54f, s * 0.57f),
                                new PointF(s * 0.76f, s * 0.57f)
                            };
                            g.DrawPolygon(pen, ptr);
                        }
                        else if (name == "freehand")
                        {
                            // Lápiz diagonal limpio con punta definida
                            PointF[] body = new PointF[]
                            {
                                new PointF(s * 0.68f, s * 0.18f),
                                new PointF(s * 0.82f, s * 0.32f),
                                new PointF(s * 0.36f, s * 0.78f),
                                new PointF(s * 0.18f, s * 0.82f),
                                new PointF(s * 0.22f, s * 0.64f)
                            };
                            g.DrawPolygon(pen, body);
                            g.DrawLine(pen, s * 0.57f, s * 0.29f, s * 0.71f, s * 0.43f);
                        }
                        else if (name == "line")
                        {
                            g.DrawLine(pen, s * 0.22f, s * 0.78f, s * 0.78f, s * 0.22f);
                        }
                        else if (name == "arrow")
                        {
                            // Flecha diagonal limpia con cabeza proporcionada
                            g.DrawLine(pen, s * 0.22f, s * 0.78f, s * 0.76f, s * 0.24f);
                            g.DrawLine(pen, s * 0.42f, s * 0.24f, s * 0.76f, s * 0.24f);
                            g.DrawLine(pen, s * 0.76f, s * 0.24f, s * 0.76f, s * 0.58f);
                        }
                        else if (name == "rect")
                        {
                            using (GraphicsPath gp = Renderer.CreateRoundedRect(s * 0.19f, s * 0.24f, s * 0.62f, s * 0.52f, s * 0.09f))
                            {
                                g.DrawPath(pen, gp);
                            }
                        }
                        else if (name == "blur")
                        {
                            // Gota de difuminado clara + líneas sutiles de desenfoque
                            using (GraphicsPath drop = new GraphicsPath())
                            {
                                drop.AddBezier(s * 0.50f, s * 0.16f, s * 0.50f, s * 0.16f, s * 0.76f, s * 0.44f, s * 0.76f, s * 0.60f);
                                drop.AddArc(s * 0.24f, s * 0.34f, s * 0.52f, s * 0.52f, 0f, 180f);
                                drop.AddBezier(s * 0.24f, s * 0.60f, s * 0.24f, s * 0.44f, s * 0.50f, s * 0.16f, s * 0.50f, s * 0.16f);
                                drop.CloseFigure();
                                g.DrawPath(pen, drop);
                            }
                            using (Pen thin = new Pen(fg, stroke * 0.72f))
                            {
                                thin.StartCap = LineCap.Round;
                                thin.EndCap = LineCap.Round;
                                g.DrawLine(thin, s * 0.38f, s * 0.58f, s * 0.62f, s * 0.58f);
                                g.DrawLine(thin, s * 0.42f, s * 0.70f, s * 0.58f, s * 0.70f);
                            }
                        }
                        else if (name == "pixelate")
                        {
                            // Damero de bloques con hueco: se lee como "pixelado" a 20 px
                            float cell = s * 0.20f, gap = s * 0.04f, x0 = s * 0.18f, y0 = s * 0.18f;
                            using (SolidBrush br = new SolidBrush(fg))
                            {
                                for (int r = 0; r < 3; r++)
                                    for (int c = 0; c < 3; c++)
                                    {
                                        RectangleF rc = new RectangleF(x0 + c * (cell + gap), y0 + r * (cell + gap), cell, cell);
                                        if ((r + c) % 2 == 0) g.FillRectangle(br, rc);
                                        else
                                        {
                                            using (Pen thin = new Pen(fg, stroke * 0.5f))
                                            {
                                                g.DrawRectangle(thin, rc.X + stroke * 0.25f, rc.Y + stroke * 0.25f, rc.Width - stroke * 0.5f, rc.Height - stroke * 0.5f);
                                            }
                                        }
                                    }
                            }
                        }
                        else if (name == "redact")
                        {
                            // Barra de tapado: bloque sólido sobre una línea de texto
                            using (SolidBrush br = new SolidBrush(fg))
                            using (GraphicsPath gp = Renderer.CreateRoundedRect(s * 0.16f, s * 0.36f, s * 0.68f, s * 0.28f, s * 0.06f))
                            {
                                g.FillPath(br, gp);
                            }
                            using (Pen thin = new Pen(fg, stroke * 0.72f))
                            {
                                thin.StartCap = LineCap.Round;
                                thin.EndCap = LineCap.Round;
                                g.DrawLine(thin, s * 0.20f, s * 0.22f, s * 0.62f, s * 0.22f);
                                g.DrawLine(thin, s * 0.20f, s * 0.78f, s * 0.70f, s * 0.78f);
                            }
                        }
                        else if (name == "text")
                        {
                            g.DrawLine(pen, s * 0.22f, s * 0.23f, s * 0.78f, s * 0.23f);
                            g.DrawLine(pen, s * 0.50f, s * 0.23f, s * 0.50f, s * 0.79f);
                            g.DrawLine(pen, s * 0.38f, s * 0.79f, s * 0.62f, s * 0.79f);
                            g.DrawLine(pen, s * 0.22f, s * 0.23f, s * 0.22f, s * 0.31f);
                            g.DrawLine(pen, s * 0.78f, s * 0.23f, s * 0.78f, s * 0.31f);
                        }
                        else if (name == "undo")
                        {
                            g.DrawArc(pen, s * 0.34f, s * 0.40f, s * 0.42f, s * 0.38f, 270f, 180f);
                            g.DrawLine(pen, s * 0.24f, s * 0.40f, s * 0.55f, s * 0.40f);
                            g.DrawLine(pen, s * 0.24f, s * 0.40f, s * 0.38f, s * 0.26f);
                            g.DrawLine(pen, s * 0.24f, s * 0.40f, s * 0.38f, s * 0.54f);
                        }
                        else if (name == "ocr")
                        {
                            // Apple Live Text: 4 esquinas limpias + 3 líneas claras
                            float m = s * 0.18f;
                            float seg = s * 0.16f;
                            g.DrawLine(pen, m, m + seg, m, m);
                            g.DrawLine(pen, m, m, m + seg, m);
                            g.DrawLine(pen, s - m - seg, m, s - m, m);
                            g.DrawLine(pen, s - m, m, s - m, m + seg);
                            g.DrawLine(pen, m, s - m - seg, m, s - m);
                            g.DrawLine(pen, m, s - m, m + seg, s - m);
                            g.DrawLine(pen, s - m - seg, s - m, s - m, s - m);
                            g.DrawLine(pen, s - m, s - m - seg, s - m, s - m);
                            g.DrawLine(pen, s * 0.32f, s * 0.38f, s * 0.68f, s * 0.38f);
                            g.DrawLine(pen, s * 0.32f, s * 0.51f, s * 0.68f, s * 0.51f);
                            g.DrawLine(pen, s * 0.32f, s * 0.64f, s * 0.54f, s * 0.64f);
                        }
                        else if (name == "copy")
                        {
                            using (GraphicsPath gp = Renderer.CreateRoundedRect(s * 0.34f, s * 0.34f, s * 0.46f, s * 0.46f, s * 0.08f))
                            {
                                g.DrawPath(pen, gp);
                            }
                            g.DrawLine(pen, s * 0.22f, s * 0.62f, s * 0.22f, s * 0.24f);
                            g.DrawArc(pen, s * 0.22f, s * 0.20f, s * 0.10f, s * 0.10f, 180f, 90f);
                            g.DrawLine(pen, s * 0.27f, s * 0.20f, s * 0.62f, s * 0.20f);
                        }
                        else if (name == "save")
                        {
                            g.DrawLine(pen, s * 0.50f, s * 0.18f, s * 0.50f, s * 0.61f);
                            g.DrawLine(pen, s * 0.34f, s * 0.45f, s * 0.50f, s * 0.61f);
                            g.DrawLine(pen, s * 0.66f, s * 0.45f, s * 0.50f, s * 0.61f);
                            g.DrawLine(pen, s * 0.21f, s * 0.68f, s * 0.21f, s * 0.79f);
                            g.DrawLine(pen, s * 0.21f, s * 0.79f, s * 0.79f, s * 0.79f);
                            g.DrawLine(pen, s * 0.79f, s * 0.79f, s * 0.79f, s * 0.68f);
                        }
                        else if (name == "close")
                        {
                            g.DrawLine(pen, s * 0.27f, s * 0.27f, s * 0.73f, s * 0.73f);
                            g.DrawLine(pen, s * 0.73f, s * 0.27f, s * 0.27f, s * 0.73f);
                        }
                    }
                }

                Bitmap outBmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (Graphics og = Graphics.FromImage(outBmp))
                {
                    og.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    og.SmoothingMode = SmoothingMode.HighQuality;
                    og.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    og.DrawImage(hiBmp, 0, 0, size, size);
                }
                return outBmp;
            }
        }
    }
}
