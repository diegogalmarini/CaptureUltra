using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

namespace CapturUltra
{
    public static class Renderer
    {
        private static readonly int[] GaussianRadii = new int[] { 10, 18, 28 };
        private static readonly int[] PixelateBlocks = new int[] { 10, 16, 24 };
        private static readonly int[] StrokeWidths = new int[] { 3, 5, 8 };
        private static readonly int[] FontSizes = new int[] { 16, 22, 30 };

        public static int StrengthToStroke(int strength)
        {
            int idx = Math.Max(0, Math.Min(2, strength - 1));
            return StrokeWidths[idx];
        }

        public static int StrengthToFontSize(int strength)
        {
            int idx = Math.Max(0, Math.Min(2, strength - 1));
            return FontSizes[idx];
        }

        public static Color ParseColor(string hex)
        {
            try
            {
                if (!string.IsNullOrEmpty(hex))
                {
                    return ColorTranslator.FromHtml(hex);
                }
            }
            catch { }
            return Color.FromArgb(255, 59, 48);
        }

        public static Bitmap CaptureVirtualDesktop()
        {
            Rectangle vs = System.Windows.Forms.SystemInformation.VirtualScreen;
            Bitmap bmp = new Bitmap(vs.Width, vs.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(vs.Left, vs.Top, 0, 0, vs.Size, CopyPixelOperation.SourceCopy);
            }
            return bmp;
        }

        public static void ApplyBlurRegion(Bitmap img, Rectangle rect, BlurKind mode, int strength)
        {
            ApplyBlurRegion(img, rect, mode, strength, 0, null);
        }

        public static void ApplyBlurRegion(Bitmap img, Rectangle rect, BlurKind mode, int strength, int radiusPx)
        {
            ApplyBlurRegion(img, rect, mode, strength, radiusPx, null);
        }

        public static void ApplyBlurRegion(Bitmap img, Rectangle rect, BlurKind mode, int strength, int radiusPx, string redactColorHex)
        {
            Rectangle clamped = AnnotationItem.ClampRect(rect, img.Width, img.Height);
            if (clamped.Width < 2 || clamped.Height < 2)
            {
                return;
            }
            int idx = Math.Max(0, Math.Min(2, strength - 1));
            if (mode == BlurKind.Redact)
            {
                ApplyRedact(img, clamped, ParseRedactColor(redactColorHex));
            }
            else if (mode == BlurKind.Pixelate)
            {
                int chosen = radiusPx >= 4 ? Math.Max(6, radiusPx) : PixelateBlocks[idx];
                ApplyPixelate(img, clamped, EffectivePixelBlock(chosen, clamped.Height));
            }
            else
            {
                int radius = radiusPx >= 4 ? radiusPx : GaussianRadii[idx];
                ApplyGaussian(img, clamped, radius);
            }
        }

        // Color opaco del tapado. Cualquier valor no válido cae a negro y el
        // canal alfa se fuerza a 255: el tapado nunca deja ver lo que hay debajo.
        public static Color ParseRedactColor(string hex)
        {
            Color c = Color.Black;
            try
            {
                if (!string.IsNullOrEmpty(hex)) c = ColorTranslator.FromHtml(hex);
            }
            catch { c = Color.Black; }
            return Color.FromArgb(255, c.R, c.G, c.B);
        }

        // Tamaño de bloque efectivo: nunca menor que el elegido ni que un tercio
        // del alto del rectángulo, para que una línea de texto quede como mucho
        // en tres filas de bloques y no se pueda leer.
        public static int EffectivePixelBlock(int chosenBlock, int rectHeight)
        {
            int minByHeight = (int)Math.Ceiling(rectHeight / 3.0);
            return Math.Max(Math.Max(2, chosenBlock), minByHeight);
        }

        private static void ApplyRedact(Bitmap img, Rectangle rect, Color color)
        {
            BitmapData bd = img.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int stride = bd.Stride;
                byte[] row = new byte[rect.Width * 4];
                for (int x = 0; x < rect.Width; x++)
                {
                    row[x * 4] = color.B;
                    row[x * 4 + 1] = color.G;
                    row[x * 4 + 2] = color.R;
                    row[x * 4 + 3] = 255;
                }
                for (int y = 0; y < rect.Height; y++)
                {
                    Marshal.Copy(row, 0, IntPtr.Add(bd.Scan0, y * stride), row.Length);
                }
            }
            finally
            {
                img.UnlockBits(bd);
            }
        }

        // Pixelado por bloques: cada bloque se sustituye por la media exacta de
        // sus propios píxeles. No se usa reescalado bilineal, que muestrea solo
        // unos pocos píxeles y deja gradientes que delatan el contenido.
        private static void ApplyPixelate(Bitmap img, Rectangle rect, int blockSize)
        {
            BitmapData bd = img.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int stride = bd.Stride;
                int byteCount = stride * rect.Height;
                byte[] buf = new byte[byteCount];
                Marshal.Copy(bd.Scan0, buf, 0, byteCount);
                for (int by = 0; by < rect.Height; by += blockSize)
                {
                    int bh = Math.Min(blockSize, rect.Height - by);
                    for (int bx = 0; bx < rect.Width; bx += blockSize)
                    {
                        int bw = Math.Min(blockSize, rect.Width - bx);
                        long sb = 0, sg = 0, sr = 0, sa = 0;
                        for (int y = by; y < by + bh; y++)
                        {
                            int p = y * stride + bx * 4;
                            for (int x = 0; x < bw; x++, p += 4)
                            {
                                sb += buf[p]; sg += buf[p + 1]; sr += buf[p + 2]; sa += buf[p + 3];
                            }
                        }
                        long n = (long)bw * bh;
                        byte mb = (byte)((sb + n / 2) / n);
                        byte mg = (byte)((sg + n / 2) / n);
                        byte mr = (byte)((sr + n / 2) / n);
                        byte ma = (byte)((sa + n / 2) / n);
                        for (int y = by; y < by + bh; y++)
                        {
                            int p = y * stride + bx * 4;
                            for (int x = 0; x < bw; x++, p += 4)
                            {
                                buf[p] = mb; buf[p + 1] = mg; buf[p + 2] = mr; buf[p + 3] = ma;
                            }
                        }
                    }
                }
                Marshal.Copy(buf, 0, bd.Scan0, byteCount);
            }
            finally
            {
                img.UnlockBits(bd);
            }
        }

        private static void ApplyGaussian(Bitmap img, Rectangle rect, int radius)
        {
            int margin = radius * 2;
            int extLeft = Math.Max(0, rect.Left - margin);
            int extTop = Math.Max(0, rect.Top - margin);
            int extRight = Math.Min(img.Width, rect.Right + margin);
            int extBottom = Math.Min(img.Height, rect.Bottom + margin);
            int extW = extRight - extLeft;
            int extH = extBottom - extTop;
            if (extW < 2 || extH < 2) return;

            Rectangle extRect = new Rectangle(extLeft, extTop, extW, extH);
            BitmapData bd = img.LockBits(extRect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int stride = bd.Stride;
                int byteCount = stride * extH;
                byte[] buffer = new byte[byteCount];
                Marshal.Copy(bd.Scan0, buffer, 0, byteCount);

                // Copiamos a un array compacto BGRA de tamaño extW * extH * 4
                int pixelBytes = extW * extH * 4;
                byte[] src = new byte[pixelBytes];
                byte[] tmp = new byte[pixelBytes];
                for (int y = 0; y < extH; y++)
                {
                    Buffer.BlockCopy(buffer, y * stride, src, y * extW * 4, extW * 4);
                }

                // 3 pasadas de box blur separable aproximan un filtro gaussiano limpio
                int boxR = Math.Max(2, (int)Math.Round(radius * 0.65));
                BoxBlurHorizontal(src, tmp, extW, extH, boxR);
                BoxBlurVertical(tmp, src, extW, extH, boxR);
                BoxBlurHorizontal(src, tmp, extW, extH, boxR);
                BoxBlurVertical(tmp, src, extW, extH, boxR);
                BoxBlurHorizontal(src, tmp, extW, extH, boxR);
                BoxBlurVertical(tmp, src, extW, extH, boxR);

                // Escribimos solo el rectángulo interior para evitar fugas fuera de la zona difuminada
                int innerLeft = rect.Left - extLeft;
                int innerTop = rect.Top - extTop;
                for (int y = 0; y < rect.Height; y++)
                {
                    int dstOffset = (innerTop + y) * stride + innerLeft * 4;
                    int srcOffset = (innerTop + y) * extW * 4 + innerLeft * 4;
                    Buffer.BlockCopy(src, srcOffset, buffer, dstOffset, rect.Width * 4);
                }

                Marshal.Copy(buffer, 0, bd.Scan0, byteCount);
            }
            finally
            {
                img.UnlockBits(bd);
            }
        }

        private static void BoxBlurHorizontal(byte[] src, byte[] dst, int w, int h, int r)
        {
            int diam = r * 2 + 1;
            for (int y = 0; y < h; y++)
            {
                int rowOff = y * w * 4;
                int sumB = 0, sumG = 0, sumR = 0, sumA = 0;
                for (int k = -r; k <= r; k++)
                {
                    int sx = Math.Max(0, Math.Min(w - 1, k));
                    int p = rowOff + sx * 4;
                    sumB += src[p];
                    sumG += src[p + 1];
                    sumR += src[p + 2];
                    sumA += src[p + 3];
                }
                for (int x = 0; x < w; x++)
                {
                    int dp = rowOff + x * 4;
                    dst[dp] = (byte)(sumB / diam);
                    dst[dp + 1] = (byte)(sumG / diam);
                    dst[dp + 2] = (byte)(sumR / diam);
                    dst[dp + 3] = (byte)(sumA / diam);

                    int addX = Math.Min(w - 1, x + r + 1);
                    int subX = Math.Max(0, x - r);
                    int ap = rowOff + addX * 4;
                    int sp = rowOff + subX * 4;
                    sumB += src[ap] - src[sp];
                    sumG += src[ap + 1] - src[sp + 1];
                    sumR += src[ap + 2] - src[sp + 2];
                    sumA += src[ap + 3] - src[sp + 3];
                }
            }
        }

        private static void BoxBlurVertical(byte[] src, byte[] dst, int w, int h, int r)
        {
            int diam = r * 2 + 1;
            int rowStride = w * 4;
            for (int x = 0; x < w; x++)
            {
                int colOff = x * 4;
                int sumB = 0, sumG = 0, sumR = 0, sumA = 0;
                for (int k = -r; k <= r; k++)
                {
                    int sy = Math.Max(0, Math.Min(h - 1, k));
                    int p = sy * rowStride + colOff;
                    sumB += src[p];
                    sumG += src[p + 1];
                    sumR += src[p + 2];
                    sumA += src[p + 3];
                }
                for (int y = 0; y < h; y++)
                {
                    int dp = y * rowStride + colOff;
                    dst[dp] = (byte)(sumB / diam);
                    dst[dp + 1] = (byte)(sumG / diam);
                    dst[dp + 2] = (byte)(sumR / diam);
                    dst[dp + 3] = (byte)(sumA / diam);

                    int addY = Math.Min(h - 1, y + r + 1);
                    int subY = Math.Max(0, y - r);
                    int ap = addY * rowStride + colOff;
                    int sp = subY * rowStride + colOff;
                    sumB += src[ap] - src[sp];
                    sumG += src[ap + 1] - src[sp + 1];
                    sumR += src[ap + 2] - src[sp + 2];
                    sumA += src[ap + 3] - src[sp + 3];
                }
            }
        }

        public static Bitmap ApplyBlursToCrop(Bitmap baseImg, Rectangle crop, IList<AnnotationItem> annotations)
        {
            Rectangle clampedCrop = AnnotationItem.ClampRect(crop, baseImg.Width, baseImg.Height);
            if (clampedCrop.Width < 1 || clampedCrop.Height < 1)
            {
                throw new ArgumentException("El área de recorte debe tener tamaño positivo.");
            }
            Bitmap cropped = new Bitmap(clampedCrop.Width, clampedCrop.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(cropped))
            {
                g.DrawImage(baseImg, new Rectangle(0, 0, clampedCrop.Width, clampedCrop.Height), clampedCrop, GraphicsUnit.Pixel);
            }
            if (annotations != null)
            {
                for (int i = 0; i < annotations.Count; i++)
                {
                    AnnotationItem ann = annotations[i];
                    if (ann.Kind == ToolKind.Blur)
                    {
                        Rectangle localRect = new Rectangle(
                            ann.Bounds.X - clampedCrop.X,
                            ann.Bounds.Y - clampedCrop.Y,
                            ann.Bounds.Width,
                            ann.Bounds.Height);
                        ApplyBlurRegion(cropped, localRect, ann.BlurMode, ann.Strength, ann.BlurRadiusPx, ann.RedactColorHex);
                    }
                }
            }
            return cropped;
        }

        public static void DrawVectorAnnotation(Graphics g, AnnotationItem ann, float offsetX, float offsetY)
        {
            if (ann == null || ann.Kind == ToolKind.Blur) return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            Color color = ParseColor(ann.ColorHex);
            float width = ann.StrokeWidthPx >= 2 ? (float)ann.StrokeWidthPx : Math.Max(2f, StrengthToStroke(ann.Strength));

            if (ann.Kind == ToolKind.Line)
            {
                float x1 = ann.StartPoint.X - offsetX;
                float y1 = ann.StartPoint.Y - offsetY;
                float x2 = ann.EndPoint.X - offsetX;
                float y2 = ann.EndPoint.Y - offsetY;
                using (Pen pen = new Pen(color, width))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, x1, y1, x2, y2);
                }
            }
            else if (ann.Kind == ToolKind.Arrow)
            {
                float x1 = ann.StartPoint.X - offsetX;
                float y1 = ann.StartPoint.Y - offsetY;
                float x2 = ann.EndPoint.X - offsetX;
                float y2 = ann.EndPoint.Y - offsetY;
                float dx = x2 - x1;
                float dy = y2 - y1;
                float len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (len < 2f) return;

                float headLen = Math.Min(Math.Max(14f, width * 3.6f), len * 0.55f);
                float headHalfW = headLen * 0.48f;
                float ux = dx / len;
                float uy = dy / len;
                float px = -uy;
                float py = ux;

                float shaftEndX = x2 - ux * (headLen * 0.72f);
                float shaftEndY = y2 - uy * (headLen * 0.72f);

                using (Pen pen = new Pen(color, width))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawLine(pen, x1, y1, shaftEndX, shaftEndY);
                }

                float baseCx = x2 - ux * headLen;
                float baseCy = y2 - uy * headLen;
                PointF[] poly = new PointF[]
                {
                    new PointF(x2, y2),
                    new PointF(baseCx + px * headHalfW, baseCy + py * headHalfW),
                    new PointF(x2 - ux * (headLen * 0.78f), y2 - uy * (headLen * 0.78f)),
                    new PointF(baseCx - px * headHalfW, baseCy - py * headHalfW)
                };
                using (SolidBrush br = new SolidBrush(color))
                {
                    g.FillPolygon(br, poly);
                }
            }
            else if (ann.Kind == ToolKind.Rect)
            {
                Rectangle r = ann.Bounds;
                float rx = r.X - offsetX;
                float ry = r.Y - offsetY;
                float rw = r.Width;
                float rh = r.Height;
                if (rw < 2f || rh < 2f) return;

                float rad = Math.Min(6f, Math.Min(rw * 0.25f, rh * 0.25f));
                using (GraphicsPath path = CreateRoundedRect(rx, ry, rw, rh, rad))
                using (Pen pen = new Pen(color, width))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, path);
                }
            }
            else if (ann.Kind == ToolKind.Freehand)
            {
                if (ann.Points == null || ann.Points.Count < 2) return;
                PointF[] pts = new PointF[ann.Points.Count];
                for (int i = 0; i < ann.Points.Count; i++)
                {
                    pts[i] = new PointF(ann.Points[i].X - offsetX, ann.Points[i].Y - offsetY);
                }
                using (Pen pen = new Pen(color, width))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawLines(pen, pts);
                }
            }
            else if (ann.Kind == ToolKind.Text)
            {
                if (string.IsNullOrEmpty(ann.TextValue) || ann.TextValue.Trim().Length == 0) return;
                float tx = ann.StartPoint.X - offsetX;
                float ty = ann.StartPoint.Y - offsetY;
                int fsize = ann.StrokeWidthPx >= 2
                    ? Math.Max(12, Math.Min(48, 12 + ann.StrokeWidthPx * 2))
                    : StrengthToFontSize(ann.Strength);
                using (Font font = new Font("Segoe UI", fsize, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    Color shadow = color.GetBrightness() > 0.4f ? Color.FromArgb(155, 0, 0, 0) : Color.FromArgb(165, 255, 255, 255);
                    using (SolidBrush sbr = new SolidBrush(shadow))
                    using (SolidBrush br = new SolidBrush(color))
                    {
                        g.DrawString(ann.TextValue, font, sbr, tx + 1.5f, ty - fsize + 1.5f);
                        g.DrawString(ann.TextValue, font, br, tx, ty - fsize);
                    }
                }
            }
        }

        public static GraphicsPath CreateRoundedRect(float x, float y, float w, float h, float r)
        {
            GraphicsPath path = new GraphicsPath();
            if (r <= 0.5f)
            {
                path.AddRectangle(new RectangleF(x, y, w, h));
                return path;
            }
            float d = r * 2f;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Bitmap RenderAnnotated(Bitmap baseImg, Rectangle crop, IList<AnnotationItem> annotations)
        {
            Rectangle clampedCrop = AnnotationItem.ClampRect(crop, baseImg.Width, baseImg.Height);
            Bitmap bmp = ApplyBlursToCrop(baseImg, clampedCrop, annotations);
            if (annotations != null)
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    for (int i = 0; i < annotations.Count; i++)
                    {
                        DrawVectorAnnotation(g, annotations[i], clampedCrop.Left, clampedCrop.Top);
                    }
                }
            }
            return bmp;
        }

        public static void ExportPng(Bitmap baseImg, Rectangle crop, IList<AnnotationItem> annotations, string outputPath)
        {
            string dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            using (Bitmap rendered = RenderAnnotated(baseImg, crop, annotations))
            {
                rendered.Save(outputPath, ImageFormat.Png);
            }
        }

        public static void CopyToClipboard(Bitmap bmp)
        {
            System.Windows.Forms.DataObject data = new System.Windows.Forms.DataObject();
            data.SetImage(bmp);
            MemoryStream pngStream = new MemoryStream();
            bmp.Save(pngStream, ImageFormat.Png);
            pngStream.Position = 0;
            data.SetData("PNG", false, pngStream);
            System.Windows.Forms.Clipboard.SetDataObject(data, true);
        }
    }
}
