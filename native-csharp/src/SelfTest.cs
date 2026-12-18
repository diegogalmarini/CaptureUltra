using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace CapturUltra
{
    public static class SelfTest
    {
        private static double MeanEdgeEnergy(Bitmap bmp, Rectangle roi)
        {
            Rectangle r = AnnotationItem.ClampRect(roi, bmp.Width, bmp.Height);
            BitmapData bd = bmp.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int total = bd.Stride * r.Height;
                byte[] buf = new byte[total];
                Marshal.Copy(bd.Scan0, buf, 0, total);
                double sum = 0.0;
                long count = 0;
                for (int y = 0; y < r.Height - 1; y++)
                {
                    int row = y * bd.Stride;
                    int nextRow = (y + 1) * bd.Stride;
                    for (int x = 0; x < r.Width - 1; x++)
                    {
                        int p = row + x * 4;
                        int px = row + (x + 1) * 4;
                        int py = nextRow + x * 4;
                        int l0 = (buf[p + 2] * 299 + buf[p + 1] * 587 + buf[p] * 114) / 1000;
                        int lx = (buf[px + 2] * 299 + buf[px + 1] * 587 + buf[px] * 114) / 1000;
                        int ly = (buf[py + 2] * 299 + buf[py + 1] * 587 + buf[py] * 114) / 1000;
                        sum += Math.Abs(l0 - lx) + Math.Abs(l0 - ly);
                        count++;
                    }
                }
                return count > 0 ? sum / count : 0.0;
            }
            finally
            {
                bmp.UnlockBits(bd);
            }
        }

        private static int CountRedPixels(Bitmap bmp)
        {
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int total = bd.Stride * bmp.Height;
                byte[] buf = new byte[total];
                Marshal.Copy(bd.Scan0, buf, 0, total);
                int redCount = 0;
                for (int y = 0; y < bmp.Height; y++)
                {
                    int row = y * bd.Stride;
                    for (int x = 0; x < bmp.Width; x++)
                    {
                        int p = row + x * 4;
                        byte b = buf[p];
                        byte g = buf[p + 1];
                        byte r = buf[p + 2];
                        if (r > 210 && g < 95 && b < 85) redCount++;
                    }
                }
                return redCount;
            }
            finally
            {
                bmp.UnlockBits(bd);
            }
        }

        private static Bitmap RenderSyntheticText(string[] lines)
        {
            Bitmap bmp = new Bitmap(1050, 260, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                using (Font f = new Font("Segoe UI", 28f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (SolidBrush br = new SolidBrush(Color.FromArgb(15, 23, 42)))
                {
                    int y = 40;
                    for (int i = 0; i < lines.Length; i++)
                    {
                        g.DrawString(lines[i], f, br, 36, y);
                        y += 64;
                    }
                }
            }
            return bmp;
        }

        private static void RenderLiquidGlassSamples(string rootDir, string cardPath, string lightOut, string darkOut)
        {
            string realLight = Path.Combine(rootDir, "samples", "desktop_light_real.png");
            string realDark = Path.Combine(rootDir, "samples", "desktop_dark_real.png");

            if (File.Exists(realLight))
            {
                using (Bitmap lightBg = new Bitmap(realLight))
                {
                    Rectangle sel = new Rectangle(716, 300, 496, 358);
                    List<AnnotationItem> anns = new List<AnnotationItem>();
                    AnnotationItem blur = new AnnotationItem();
                    blur.Kind = ToolKind.Blur; blur.BlurMode = BlurKind.Gaussian; blur.Strength = 2;
                    blur.Bounds = new Rectangle(746, 392, 444, 134);
                    anns.Add(blur);
                    AnnotationItem arrow = new AnnotationItem();
                    arrow.Kind = ToolKind.Arrow; arrow.ColorHex = "#F25C05"; arrow.StrokeWidthPx = 6;
                    arrow.StartPoint = new Point(1026, 594); arrow.EndPoint = new Point(956, 566);
                    anns.Add(arrow);

                    CaptureOverlayForm.RenderLiquidGlassPreview(lightBg, sel, anns, lightOut, new Point(1105, 594), 14);
                }
            }
            else
            {
                using (Bitmap lightBg = new Bitmap(1000, 620, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(lightBg)) { g.Clear(Color.FromArgb(244, 246, 250)); }
                    CaptureOverlayForm.RenderLiquidGlassPreview(lightBg, new Rectangle(200, 140, 470, 315), new List<AnnotationItem>(), lightOut, new Point(430, 360), 14);
                }
            }

            if (File.Exists(realDark))
            {
                using (Bitmap darkBg = new Bitmap(realDark))
                {
                    Rectangle sel = new Rectangle(716, 300, 496, 358);
                    List<AnnotationItem> anns = new List<AnnotationItem>();
                    AnnotationItem blur = new AnnotationItem();
                    blur.Kind = ToolKind.Blur; blur.BlurMode = BlurKind.Gaussian; blur.Strength = 2;
                    blur.Bounds = new Rectangle(746, 392, 444, 134);
                    anns.Add(blur);
                    AnnotationItem rectAnn = new AnnotationItem();
                    rectAnn.Kind = ToolKind.Rect; rectAnn.ColorHex = "#F25C05"; rectAnn.StrokeWidthPx = 4;
                    rectAnn.Bounds = new Rectangle(750, 546, 204, 44);
                    anns.Add(rectAnn);
                    AnnotationItem arrow = new AnnotationItem();
                    arrow.Kind = ToolKind.Arrow; arrow.ColorHex = "#F25C05"; arrow.StrokeWidthPx = 6;
                    arrow.StartPoint = new Point(1026, 594); arrow.EndPoint = new Point(960, 570);
                    anns.Add(arrow);

                    CaptureOverlayForm.RenderLiquidGlassPreview(darkBg, sel, anns, darkOut);
                }
            }
            else
            {
                using (Bitmap darkBg = new Bitmap(1220, 720, PixelFormat.Format32bppArgb))
                using (Bitmap card = new Bitmap(cardPath))
                {
                    using (Graphics g = Graphics.FromImage(darkBg))
                    {
                        g.Clear(Color.FromArgb(16, 22, 36));
                        g.DrawImage(card, (darkBg.Width - card.Width) / 2, 100, card.Width, card.Height);
                    }
                    Rectangle sel = new Rectangle((darkBg.Width - card.Width) / 2, 100, card.Width, card.Height);
                    CaptureOverlayForm.RenderLiquidGlassPreview(darkBg, sel, new List<AnnotationItem>(), darkOut);
                }
            }
        }

        private static void Assert(bool cond, string msg)
        {
            if (!cond) throw new Exception("FALLO ASSERT: " + msg);
        }

        private static int[] ReadArgb(Bitmap bmp)
        {
            Rectangle r = new Rectangle(0, 0, bmp.Width, bmp.Height);
            BitmapData bd = bmp.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int[] px = new int[bmp.Width * bmp.Height];
                for (int y = 0; y < bmp.Height; y++)
                {
                    Marshal.Copy(IntPtr.Add(bd.Scan0, y * bd.Stride), px, y * bmp.Width, bmp.Width);
                }
                return px;
            }
            finally
            {
                bmp.UnlockBits(bd);
            }
        }

        // Lista los tipos de chunk de un PNG (IHDR, IDAT, tEXt...).
        private static List<string> PngChunkTypes(string path)
        {
            byte[] data = File.ReadAllBytes(path);
            List<string> types = new List<string>();
            int pos = 8;
            while (pos + 8 <= data.Length)
            {
                int len = (data[pos] << 24) | (data[pos + 1] << 16) | (data[pos + 2] << 8) | data[pos + 3];
                string type = Encoding.ASCII.GetString(data, pos + 4, 4);
                types.Add(type);
                pos += 12 + len;
                if (type == "IEND") break;
            }
            return types;
        }

        // 12-16. Modos de privacidad: Redact sólido, pixelado por media real,
        // salida aplanada (PNG, OCR) y PNG sin metadatos.
        private static void RunPrivacyModeTests(StringBuilder log)
        {
            string secret = "API_KEY sk-live-4f9a2c7e81";
            using (Bitmap src = RenderSyntheticText(new string[] { secret, "correo.privado@ejemplo.com" }))
            {
                Rectangle crop = new Rectangle(0, 0, src.Width, src.Height);
                Rectangle area = new Rectangle(30, 36, 700, 44);
                int[] srcPx = ReadArgb(src);
                int inkInArea = 0;
                for (int y = area.Top; y < area.Bottom; y++)
                    for (int x = area.Left; x < area.Right; x++)
                        if ((srcPx[y * src.Width + x] & 0xFFFFFF) != 0xFFFFFF) inkInArea++;
                Assert(inkInArea > 500, "El texto de prueba debe pintar el area a tapar");

                // 12. Redact negro y gris oscuro: todos los pixeles del area son el color solido opaco
                string[] colors = new string[] { AppConfig.RedactBlackHex, AppConfig.RedactDarkGrayHex, "#80FF0000" };
                for (int ci = 0; ci < colors.Length; ci++)
                {
                    AnnotationItem red = new AnnotationItem();
                    red.Kind = ToolKind.Blur;
                    red.BlurMode = BlurKind.Redact;
                    red.RedactColorHex = colors[ci];
                    red.Bounds = area;
                    Color expectedC = Renderer.ParseRedactColor(colors[ci]);
                    int expected = expectedC.ToArgb();
                    using (Bitmap outBmp = Renderer.RenderAnnotated(src, crop, new List<AnnotationItem> { red }))
                    {
                        int[] px = ReadArgb(outBmp);
                        int bad = 0;
                        for (int y = area.Top; y < area.Bottom; y++)
                            for (int x = area.Left; x < area.Right; x++)
                                if (px[y * outBmp.Width + x] != expected) bad++;
                        Assert(bad == 0, "Redact: pixeles distintos del color solido = " + bad + " (" + colors[ci] + ")");
                        Assert(((uint)expected >> 24) == 255, "Redact debe ser opaco");
                        // Fuera del area no se toca nada
                        Assert(px[0] == srcPx[0] && px[px.Length - 1] == srcPx[srcPx.Length - 1], "Redact no debe tocar fuera del area");
                    }
                }
                log.AppendLine("12. Redact solido (negro, gris oscuro, color con alfa forzado a opaco): todos los pixeles del area = color solido OK");

                // 13. Pixelado: cada bloque es uniforme y es la media real de sus pixeles
                Rectangle[] pixAreas = new Rectangle[] { area, new Rectangle(30, 30, 700, 60) };
                int[] radii = new int[] { 0, 8 };
                for (int ai = 0; ai < pixAreas.Length; ai++)
                {
                    Rectangle pa = pixAreas[ai];
                    AnnotationItem pix = new AnnotationItem();
                    pix.Kind = ToolKind.Blur;
                    pix.BlurMode = BlurKind.Pixelate;
                    pix.Strength = 2;
                    pix.BlurRadiusPx = radii[ai];
                    pix.Bounds = pa;
                    int chosen = radii[ai] >= 4 ? Math.Max(6, radii[ai]) : 16;
                    int block = Renderer.EffectivePixelBlock(chosen, pa.Height);
                    Assert(block >= (int)Math.Ceiling(pa.Height / 3.0), "Bloque minimo = alto/3");
                    using (Bitmap outBmp = Renderer.RenderAnnotated(src, crop, new List<AnnotationItem> { pix }))
                    {
                        int[] px = ReadArgb(outBmp);
                        int blocks = 0;
                        for (int by = pa.Top; by < pa.Bottom; by += block)
                        {
                            int bh = Math.Min(block, pa.Bottom - by);
                            for (int bx = pa.Left; bx < pa.Right; bx += block)
                            {
                                int bw = Math.Min(block, pa.Right - bx);
                                int first = px[by * outBmp.Width + bx];
                                long sr = 0, sg = 0, sb = 0;
                                for (int y = by; y < by + bh; y++)
                                {
                                    for (int x = bx; x < bx + bw; x++)
                                    {
                                        Assert(px[y * outBmp.Width + x] == first, string.Format("Bloque no uniforme en ({0},{1})", bx, by));
                                        int sp = srcPx[y * src.Width + x];
                                        sr += (sp >> 16) & 255; sg += (sp >> 8) & 255; sb += sp & 255;
                                    }
                                }
                                long n = (long)bw * bh;
                                int mr = (int)((sr + n / 2) / n), mg = (int)((sg + n / 2) / n), mb = (int)((sb + n / 2) / n);
                                Assert(Math.Abs(((first >> 16) & 255) - mr) <= 1 && Math.Abs(((first >> 8) & 255) - mg) <= 1 && Math.Abs((first & 255) - mb) <= 1,
                                    "El bloque debe ser la media real de sus pixeles");
                                blocks++;
                            }
                        }
                        log.AppendLine(string.Format("13{0}. Pixelado {1}x{2}: bloque={3}px, bloques={4}, todos uniformes y = media real OK",
                            ai == 0 ? "a" : "b", pa.Width, pa.Height, block, blocks));
                    }
                }

                // 14. Exportacion PNG: aplanada, sin metadatos (sin tEXt/iTXt/zTXt/eXIf/tIME)
                string tmpPng = Path.Combine(Path.GetTempPath(), "CaptureUltra_selftest_" + Guid.NewGuid().ToString("N") + ".png");
                try
                {
                    AnnotationItem red = new AnnotationItem();
                    red.Kind = ToolKind.Blur;
                    red.BlurMode = BlurKind.Redact;
                    red.Bounds = area;
                    Renderer.ExportPng(src, crop, new List<AnnotationItem> { red }, tmpPng);
                    List<string> chunks = PngChunkTypes(tmpPng);
                    string[] forbidden = new string[] { "tEXt", "iTXt", "zTXt", "eXIf", "tIME" };
                    for (int i = 0; i < forbidden.Length; i++)
                    {
                        Assert(!chunks.Contains(forbidden[i]), "El PNG exportado no debe llevar el chunk " + forbidden[i]);
                    }
                    using (Bitmap loaded = new Bitmap(tmpPng))
                    {
                        int[] px = ReadArgb(loaded);
                        int bad = 0;
                        for (int y = area.Top; y < area.Bottom; y++)
                            for (int x = area.Left; x < area.Right; x++)
                                if (px[y * loaded.Width + x] != Color.Black.ToArgb()) bad++;
                        Assert(bad == 0, "El PNG guardado debe llevar el area tapada (aplanada)");
                    }
                    log.AppendLine("14. PNG exportado aplanado; chunks=" + string.Join(",", chunks.ToArray()) + " (sin metadatos de texto, EXIF ni fecha) OK");
                }
                finally
                {
                    try { File.Delete(tmpPng); } catch { }
                }

                // 15. OCR: lee la imagen aplanada y no puede recuperar el secreto
                List<string> ocrLangs = OcrEngineLocal.GetInstalledLanguageTags();
                bool en = false;
                for (int i = 0; i < ocrLangs.Count; i++) if (ocrLangs[i].StartsWith("en", StringComparison.OrdinalIgnoreCase)) en = true;
                if (en)
                {
                    OcrOutcome plain = OcrEngineLocal.TranscribeWithLanguage(src, "en-US");
                    bool plainReads = plain.Text.Replace(" ", "").ToLowerInvariant().Contains("4f9a");
                    BlurKind[] modes = new BlurKind[] { BlurKind.Redact, BlurKind.Pixelate };
                    for (int mi = 0; mi < modes.Length; mi++)
                    {
                        AnnotationItem a = new AnnotationItem();
                        a.Kind = ToolKind.Blur;
                        a.BlurMode = modes[mi];
                        a.Bounds = area;
                        using (Bitmap flat = Renderer.ApplyBlursToCrop(src, crop, new List<AnnotationItem> { a }))
                        {
                            OcrOutcome o = OcrEngineLocal.TranscribeWithLanguage(flat, "en-US");
                            string low = o.Text.Replace(" ", "").ToLowerInvariant();
                            Assert(!low.Contains("4f9a") && !low.Contains("sk-live") && !low.Contains("api_key"), "OCR no debe leer el secreto tapado (" + modes[mi] + "): " + o.Text);
                            Assert(low.Contains("ejemplo"), "OCR debe seguir leyendo el texto no tapado (" + modes[mi] + ")");
                        }
                    }
                    log.AppendLine(string.Format("15. OCR sobre imagen aplanada: sin tapar lee el secreto={0}; con Redact y Pixelado no lo lee OK", plainReads));
                }
                else
                {
                    log.AppendLine("15. OCR sobre imagen aplanada: SKIP (en-US OCR no instalado)");
                }
            }

            // 16. Config: pixelado por defecto y respeto de la eleccion del usuario
            AppConfig fresh = new AppConfig();
            Assert(fresh.ResolvedBlurMode() == BlurKind.Pixelate, "El modo por defecto debe ser pixelado");
            string tmpCfg = Path.Combine(Path.GetTempPath(), "CaptureUltra_cfg_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                File.WriteAllText(tmpCfg, "{\"default_blur_mode\":\"gaussian\"}", Encoding.UTF8);
                Assert(AppConfig.Load(tmpCfg).ResolvedBlurMode() == BlurKind.Pixelate, "Config 1.2.0 con gaussian implicito pasa a pixelado");
                File.WriteAllText(tmpCfg, "{\"default_blur_mode\":\"pixelate\"}", Encoding.UTF8);
                AppConfig kept = AppConfig.Load(tmpCfg);
                Assert(kept.ResolvedBlurMode() == BlurKind.Pixelate && kept.blur_mode_user_set, "Config con pixelate se respeta");
                File.WriteAllText(tmpCfg, "{\"default_blur_mode\":\"gaussian\",\"blur_mode_user_set\":true}", Encoding.UTF8);
                Assert(AppConfig.Load(tmpCfg).ResolvedBlurMode() == BlurKind.Gaussian, "Eleccion explicita de gaussian se respeta");
                File.WriteAllText(tmpCfg, "{\"default_blur_mode\":\"redact\",\"redact_color\":\"dark_gray\"}", Encoding.UTF8);
                AppConfig rc = AppConfig.Load(tmpCfg);
                Assert(rc.ResolvedBlurMode() == BlurKind.Redact && rc.ResolvedRedactColorHex() == AppConfig.RedactDarkGrayHex, "Config redact + gris oscuro");
            }
            finally
            {
                try { File.Delete(tmpCfg); } catch { }
            }
            log.AppendLine("16. Config: pixelado por defecto, migracion 1.2.0 y eleccion del usuario respetada OK");
        }

        public static int Run(string reportPath)
        {
            StringBuilder log = new StringBuilder();
            try
            {
                string rootDir = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", ".."));
                string sampleBefore = Path.Combine(rootDir, "samples", "captura_ejemplo_antes.png");
                string sampleOut = Path.Combine(rootDir, "samples", "csharp_ejemplo_exportada.png");

                if (!File.Exists(sampleBefore))
                {
                    throw new FileNotFoundException("No se encontró " + sampleBefore);
                }

                // 1. Renderizado + difuminado gaussiano + flecha + rectángulo + texto sobre PNG real
                using (Bitmap src = new Bitmap(sampleBefore))
                {
                    Rectangle crop = new Rectangle(0, 0, src.Width, src.Height);
                    Rectangle blurRect = new Rectangle(60, 286, src.Width - 120, 135);
                    List<AnnotationItem> anns = new List<AnnotationItem>();

                    AnnotationItem blur = new AnnotationItem();
                    blur.Kind = ToolKind.Blur;
                    blur.BlurMode = BlurKind.Gaussian;
                    blur.Strength = 2;
                    blur.Bounds = blurRect;
                    anns.Add(blur);

                    AnnotationItem rectAnn = new AnnotationItem();
                    rectAnn.Kind = ToolKind.Rect;
                    rectAnn.Bounds = new Rectangle(474, 46, 276, 58);
                    rectAnn.ColorHex = "#FF3B30";
                    rectAnn.Strength = 2;
                    anns.Add(rectAnn);

                    AnnotationItem arrowAnn = new AnnotationItem();
                    arrowAnn.Kind = ToolKind.Arrow;
                    arrowAnn.StartPoint = new Point(470, 155);
                    arrowAnn.EndPoint = new Point(592, 92);
                    arrowAnn.ColorHex = "#FF3B30";
                    arrowAnn.Strength = 2;
                    anns.Add(arrowAnn);

                    AnnotationItem txtAnn = new AnnotationItem();
                    txtAnn.Kind = ToolKind.Text;
                    txtAnn.StartPoint = new Point(365, 180);
                    txtAnn.TextValue = "Pulsa aquí";
                    txtAnn.ColorHex = "#FF3B30";
                    txtAnn.Strength = 2;
                    anns.Add(txtAnn);

                    AnnotationItem lineTest = new AnnotationItem();
                    lineTest.Kind = ToolKind.Line;
                    lineTest.StartPoint = new Point(42, 112);
                    lineTest.EndPoint = new Point(415, 112);
                    lineTest.ColorHex = "#FF3B30";
                    lineTest.StrokeWidthPx = 8;
                    anns.Add(lineTest);

                    Renderer.ExportPng(src, crop, anns, sampleOut);

                    using (Bitmap loaded = new Bitmap(sampleOut))
                    {
                        Assert(loaded.Width == src.Width && loaded.Height == src.Height, "Dimensiones PNG exportado");
                        double eBefore = MeanEdgeEnergy(src, blurRect);
                        double eAfter = MeanEdgeEnergy(loaded, blurRect);
                        double reductionPct = (1.0 - (eAfter / Math.Max(0.001, eBefore))) * 100.0;
                        int redPixels = CountRedPixels(loaded);
                        log.AppendLine(string.Format("1. PNG Gaussiano: energia antes={0:F2}, despues={1:F2}, reduccion={2:F1}%, pixeles_rojos={3}", eBefore, eAfter, reductionPct, redPixels));
                        Assert(reductionPct > 75.0, "El difuminado gaussiano debe reducir >75% la nitidez");
                        Assert(redPixels > 500, "Deben existir pixeles rojos de flecha/rectangulo");
                    }

                    // 2. Pixelado
                    List<AnnotationItem> pixAnns = new List<AnnotationItem>();
                    AnnotationItem pix = new AnnotationItem();
                    pix.Kind = ToolKind.Blur;
                    pix.BlurMode = BlurKind.Pixelate;
                    pix.Strength = 2;
                    pix.Bounds = blurRect;
                    pixAnns.Add(pix);
                    using (Bitmap pixOut = Renderer.RenderAnnotated(src, crop, pixAnns))
                    {
                        double eBefore = MeanEdgeEnergy(src, blurRect);
                        double ePix = MeanEdgeEnergy(pixOut, blurRect);
                        double redPixPct = (1.0 - (ePix / Math.Max(0.001, eBefore))) * 100.0;
                        log.AppendLine(string.Format("2. PNG Pixelado: energia antes={0:F2}, despues={1:F2}, reduccion={2:F1}%", eBefore, ePix, redPixPct));
                        Assert(redPixPct > 55.0, "El pixelado debe reducir >55% la nitidez");
                    }

                    List<string> installedOcr = OcrEngineLocal.GetInstalledLanguageTags();
                    bool hasEs = false;
                    bool hasEn = false;
                    for (int i = 0; i < installedOcr.Count; i++)
                    {
                        if (installedOcr[i].StartsWith("es", StringComparison.OrdinalIgnoreCase)) hasEs = true;
                        if (installedOcr[i].StartsWith("en", StringComparison.OrdinalIgnoreCase)) hasEn = true;
                    }
                    log.AppendLine(string.Format("0. OCR instalados: count={0}, hasEs={1}, hasEn={2}", installedOcr.Count, hasEs, hasEn));

                    // 3. OCR WinRT con autodeteccion de idioma en muestra real
                    if (hasEs)
                    {
                        OcrOutcome sampleOcr = OcrEngineLocal.TranscribeWithLanguage(src, "auto");
                        log.AppendLine(string.Format("3. OCR Muestra real: lang={0} ({1}), auto={2}, chars={3}", sampleOcr.LanguageTag, sampleOcr.LanguageName, sampleOcr.AutoDetected, sampleOcr.Text.Length));
                        Assert(sampleOcr.AutoDetected, "OCR debe reportar AutoDetected=true");
                        Assert(sampleOcr.LanguageTag.StartsWith("es", StringComparison.OrdinalIgnoreCase), "OCR muestra real debe identificar español");
                        Assert(sampleOcr.Text.ToLowerInvariant().Contains("factura"), "OCR muestra debe contener 'factura'");
                    }
                    else
                    {
                        log.AppendLine("3. OCR Muestra real: SKIP (es-ES OCR no instalado en este entorno)");
                    }
                }

                List<string> installedOcrTop = OcrEngineLocal.GetInstalledLanguageTags();
                bool hasEsTop = false;
                bool hasEnTop = false;
                for (int i = 0; i < installedOcrTop.Count; i++)
                {
                    if (installedOcrTop[i].StartsWith("es", StringComparison.OrdinalIgnoreCase)) hasEsTop = true;
                    if (installedOcrTop[i].StartsWith("en", StringComparison.OrdinalIgnoreCase)) hasEnTop = true;
                }

                // 4. OCR autodeteccion ingles vs español
                if (hasEsTop)
                {
                    using (Bitmap esBmp = RenderSyntheticText(new string[] { "Configuración de la cuenta:", "revisa tu dirección de correo y guarda el archivo." }))
                    {
                        OcrOutcome esOut = OcrEngineLocal.TranscribeWithLanguage(esBmp, "auto");
                        log.AppendLine(string.Format("4. OCR Español auto: lang={0}, text={1}", esOut.LanguageTag, esOut.Text.Replace("\r\n", " | ")));
                        Assert(esOut.LanguageTag.StartsWith("es", StringComparison.OrdinalIgnoreCase), "Debe detectar español");
                    }
                }
                else
                {
                    log.AppendLine("4. OCR Español auto: SKIP (es-ES OCR no instalado en este entorno)");
                }
                if (hasEnTop)
                {
                    using (Bitmap enBmp = RenderSyntheticText(new string[] { "Please review your billing settings", "and click save to update your account." }))
                    {
                        OcrOutcome enOut = OcrEngineLocal.TranscribeWithLanguage(enBmp, "auto");
                        log.AppendLine(string.Format("5. OCR Ingles auto: lang={0}, text={1}", enOut.LanguageTag, enOut.Text.Replace("\r\n", " | ")));
                        Assert(enOut.LanguageTag.StartsWith("en", StringComparison.OrdinalIgnoreCase), "Debe detectar inglés");
                    }
                }
                else
                {
                    log.AppendLine("5. OCR Ingles auto: SKIP (en-US OCR no instalado en este entorno)");
                }

                // 5. Hotkeys & Config & Startup aislado
                HotkeySpec hk1 = HotkeyParser.Parse("Imp Pant");
                Assert(hk1 != null && hk1.Canonical == "PrintScreen" && hk1.Vk == HotkeyParser.VK_SNAPSHOT, "Parse Imp Pant");
                HotkeySpec hk2 = HotkeyParser.Parse("shift + ctrl + s");
                Assert(hk2 != null && hk2.Canonical == "Ctrl+Shift+S", "Parse Ctrl+Shift+S");

                string tmpCfg = Path.Combine(Path.GetTempPath(), "captureultra_cs_test_cfg.json");
                try
                {
                    AppConfig cfg = new AppConfig();
                    cfg.primary_hotkey = "Ctrl+Shift+S";
                    cfg.ocr_language = "auto";
                    cfg.Save(tmpCfg);
                    AppConfig loadedCfg = AppConfig.Load(tmpCfg);
                    Assert(loadedCfg.primary_hotkey == "Ctrl+Shift+S" && loadedCfg.ocr_language == "auto", "Config roundtrip");
                }
                finally
                {
                    if (File.Exists(tmpCfg)) File.Delete(tmpCfg);
                }

                const string testSubKey = @"Software\CaptureUltra_CS_UnitTest";
                try
                {
                    StartupManager.SetStartupEnabled(true, "\"C:\\Test\\CaptureUltra.exe\" --minimized", testSubKey, "TestVal");
                    Assert(StartupManager.IsStartupEnabled(testSubKey, "TestVal"), "Startup set true");
                    StartupManager.SetStartupEnabled(false, null, testSubKey, "TestVal");
                    Assert(!StartupManager.IsStartupEnabled(testSubKey, "TestVal"), "Startup set false");
                }
                finally
                {
                    try { Registry.CurrentUser.DeleteSubKeyTree(testSubKey, false); } catch { }
                }

                log.AppendLine("6. Hotkeys, Config JSON y Registro Startup: OK");

                // 7. Registro real de RegisterHotKey(PrintScreen) + Ctrl+Shift+4
                bool isCi = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"));
                using (System.Windows.Forms.Control dummyInvoker = new System.Windows.Forms.Control())
                using (GlobalHotkeyHook hook = new GlobalHotkeyHook(dummyInvoker))
                {
                    hook.SetHotkeys(new string[] { "PrintScreen", "Ctrl+Shift+4" });
                    bool started = hook.Start();
                    string summary = hook.StatusSummary;
                    log.AppendLine(string.Format("7. GlobalHotkeyHook live: started={0}, isCi={1}, summary={2}", started, isCi, summary));
                    if (!isCi)
                    {
                        Assert(started && hook.IsRunning, "GlobalHotkeyHook debe arrancar activo");
                        Assert(summary.Contains(HotkeyParser.FormatDisplay("PrintScreen")), "StatusSummary debe incluir PrintScreen localizado");
                    }
                    hook.Stop();
                }

                // 8. Generar vistas previas Liquid Glass sobre fondo claro y oscuro
                string lightPreviewOut = Path.Combine(rootDir, "samples", "csharp_liquid_glass_claro.png");
                string darkPreviewOut = Path.Combine(rootDir, "samples", "csharp_liquid_glass_oscuro.png");
                RenderLiquidGlassSamples(rootDir, sampleBefore, lightPreviewOut, darkPreviewOut);
                Assert(File.Exists(lightPreviewOut) && File.Exists(darkPreviewOut), "Deben generarse las previews Liquid Glass");
                log.AppendLine("8. Liquid Glass previews: OK");

                // 9. Icono pulpo multi-resolución incrustado
                using (Bitmap appIconBmp = Icons.LoadAppBitmap(48))
                {
                    Assert(appIconBmp.Width == 48 && appIconBmp.Height == 48, "LoadAppBitmap debe devolver 48x48");
                    BitmapData ibd = appIconBmp.LockBits(new Rectangle(0, 0, 48, 48), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    int orangePx = 0;
                    try
                    {
                        byte[] buf = new byte[ibd.Stride * 48];
                        Marshal.Copy(ibd.Scan0, buf, 0, buf.Length);
                        for (int y = 0; y < 48; y++)
                        {
                            int row = y * ibd.Stride;
                            for (int x = 0; x < 48; x++)
                            {
                                int p = row + x * 4;
                                byte b = buf[p];
                                byte g = buf[p + 1];
                                byte r = buf[p + 2];
                                byte a = buf[p + 3];
                                if (a > 128 && r > 180 && g > 45 && g < 165 && b < 80) orangePx++;
                            }
                        }
                    }
                    finally
                    {
                        appIconBmp.UnlockBits(ibd);
                    }
                    log.AppendLine(string.Format("9. Icono pulpo 48x48: pixeles_naranja={0}", orangePx));
                    Assert(orangePx > 100, "El icono de pulpo debe contener >100 pixeles naranja");
                }

                // 10. Mover anotaciones + precisión OCR web + layout HiDPI TranscriptionForm
                AnnotationItem moveRect = new AnnotationItem();
                moveRect.Kind = ToolKind.Rect;
                moveRect.Bounds = new Rectangle(100, 100, 120, 40);
                AnnotationItem rectSnap = moveRect.SnapshotGeometry();
                moveRect.Translate(25, -15);
                Assert(moveRect.Bounds.X == 125 && moveRect.Bounds.Y == 85 && moveRect.Bounds.Width == 120, "Translate Rect");
                moveRect.RestoreGeometry(rectSnap);
                Assert(moveRect.Bounds.X == 100 && moveRect.Bounds.Y == 100, "RestoreGeometry Rect");

                AnnotationItem moveArrow = new AnnotationItem();
                moveArrow.Kind = ToolKind.Arrow;
                moveArrow.StartPoint = new Point(10, 20);
                moveArrow.EndPoint = new Point(50, 60);
                moveArrow.Translate(15, 30);
                Assert(moveArrow.StartPoint.X == 25 && moveArrow.StartPoint.Y == 50 && moveArrow.EndPoint.X == 65 && moveArrow.EndPoint.Y == 90, "Translate Arrow");

                AnnotationItem moveFree = new AnnotationItem();
                moveFree.Kind = ToolKind.Freehand;
                moveFree.Points = new List<Point> { new Point(10, 10), new Point(20, 25) };
                moveFree.Translate(-4, 6);
                Assert(moveFree.Points[0].X == 6 && moveFree.Points[0].Y == 16 && moveFree.Points[1].X == 16 && moveFree.Points[1].Y == 31, "Translate Freehand");

                AnnotationItem moveTxt = new AnnotationItem();
                moveTxt.Kind = ToolKind.Text;
                moveTxt.StartPoint = new Point(200, 300);
                moveTxt.TextValue = "Nota";
                moveTxt.Translate(10, -20);
                Assert(moveTxt.StartPoint.X == 210 && moveTxt.StartPoint.Y == 280, "Translate Text");

                if (hasEsTop)
                {
                    using (Bitmap webBmp = RenderSyntheticText(new string[] { "CaptureUltra", "No encontraba el capturador perfecto, así que lo creé." }))
                    {
                        OcrOutcome webOcr = OcrEngineLocal.TranscribeWithLanguage(webBmp, "es-ES");
                        log.AppendLine(string.Format("10a. OCR texto web: {0}", webOcr.Text.Replace("\r\n", " | ")));
                        string low = webOcr.Text.ToLowerInvariant();
                        Assert(low.Contains("captureultra"), "OCR web debe leer CaptureUltra sin cortar borde");
                        Assert(low.Contains("así que") || low.Contains("asi que"), "OCR web debe leer 'así que' con espacio");
                    }
                }
                else
                {
                    log.AppendLine("10a. OCR texto web: SKIP (es-ES OCR no instalado en este entorno)");
                }

                OcrOutcome dummyOutcome = new OcrOutcome("Texto de prueba para seleccionar", "es-ES", "Español (España)", true);
                using (TranscriptionForm tf = new TranscriptionForm(new AppConfig(), null, dummyOutcome, true))
                {
                    Assert(tf.VerifyLayoutNoClip(), "TranscriptionForm botones deben caber sin recorte");
                }
                log.AppendLine("10b. Translate/Restore + TranscriptionForm HiDPI layout: OK");

                // 11. 6-language UI localization verification
                string[] uiLangs = new string[] { "en", "es", "it", "fr", "de", "pt" };
                for (int li = 0; li < uiLangs.Length; li++)
                {
                    string lc = uiLangs[li];
                    I18n.SetLanguage(lc);
                    Assert(I18n.CurrentLang == lc, "I18n.CurrentLang mismatch: " + lc);
                    Assert(!string.IsNullOrEmpty(I18n.T("menu_settings")), "Missing menu_settings in " + lc);
                    Assert(!string.IsNullOrEmpty(I18n.T("btn_save")), "Missing btn_save in " + lc);
                    using (TranscriptionForm tfLang = new TranscriptionForm(new AppConfig(), null, dummyOutcome, true))
                    {
                        Assert(tfLang.VerifyLayoutNoClip(), "TranscriptionForm clip failed for lang " + lc);
                    }
                }
                I18n.SetLanguage("auto");
                log.AppendLine("11. 6-language I18n + TranscriptionForm HiDPI (en/es/it/fr/de/pt): OK");

                RunPrivacyModeTests(log);

                log.AppendLine("ALL_SELFTESTS_PASSED");
                if (!string.IsNullOrEmpty(reportPath))
                {
                    File.WriteAllText(reportPath, log.ToString(), Encoding.UTF8);
                }
                return 0;
            }
            catch (Exception ex)
            {
                log.AppendLine("ERROR: " + ex.ToString());
                if (!string.IsNullOrEmpty(reportPath))
                {
                    File.WriteAllText(reportPath, log.ToString(), Encoding.UTF8);
                }
                return 1;
            }
        }
    }
}
