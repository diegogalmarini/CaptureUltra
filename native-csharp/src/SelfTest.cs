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

        private static void RenderLiquidGlassSamples(string cardPath, string lightOut, string darkOut)
        {
            // Vista clara estilo documento/navegador
            using (Bitmap lightBg = new Bitmap(1000, 620, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(lightBg))
                {
                    g.Clear(Color.FromArgb(244, 246, 250));
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    using (SolidBrush top = new SolidBrush(Color.White))
                        g.FillRectangle(top, 0, 0, 1000, 46);
                    using (Font tf = new Font("Segoe UI", 18f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (Font bf = new Font("Segoe UI", 14f, FontStyle.Regular, GraphicsUnit.Pixel))
                    using (SolidBrush ink = new SolidBrush(Color.FromArgb(15, 23, 42)))
                    using (SolidBrush muted = new SolidBrush(Color.FromArgb(51, 65, 85)))
                    {
                        g.DrawString("Documento local — Vista clara Liquid Glass", tf, ink, 24, 12);
                        using (SolidBrush cardBr = new SolidBrush(Color.White))
                        using (Pen cardPen = new Pen(Color.FromArgb(226, 232, 240), 1f))
                        {
                            g.FillRectangle(cardBr, 60, 80, 880, 480);
                            g.DrawRectangle(cardPen, 60, 80, 880, 480);
                        }
                        g.DrawString("Resumen de acceso y credenciales locales", tf, ink, 92, 108);
                        g.DrawString("1. Selecciona el área exacta que quieres compartir o transcribir.", bf, muted, 92, 158);
                        g.DrawString("2. Marca el detalle con una flecha o difumina datos sensibles:", bf, muted, 92, 194);
                        g.DrawString("   Token privado: cu-local-8841-SECRETO-2026", bf, muted, 92, 230);
                        g.DrawString("   Correo personal: diego.privado@ejemplo.com", bf, muted, 92, 266);
                        g.DrawString("3. Pulsa O para transcribir, Ctrl+C para copiar o Ctrl+S para guardar.", bf, muted, 92, 302);
                        using (SolidBrush btnBr = new SolidBrush(Color.FromArgb(2, 132, 199)))
                            g.FillRectangle(btnBr, 92, 358, 210, 42);
                        using (SolidBrush wBr = new SolidBrush(Color.White))
                            g.DrawString("Confirmar operación", bf, wBr, 124, 370);
                    }
                }
                Rectangle sel = new Rectangle(200, 140, 470, 315);
                List<AnnotationItem> anns = new List<AnnotationItem>();
                AnnotationItem blur = new AnnotationItem();
                blur.Kind = ToolKind.Blur; blur.BlurMode = BlurKind.Gaussian; blur.Strength = 2;
                blur.Bounds = new Rectangle(218, 224, 380, 74);
                anns.Add(blur);
                AnnotationItem arrow = new AnnotationItem();
                arrow.Kind = ToolKind.Arrow; arrow.ColorHex = "#F25C05"; arrow.Strength = 2;
                arrow.StartPoint = new Point(380, 330); arrow.EndPoint = new Point(290, 374);
                anns.Add(arrow);

                AnnotationItem lineAnn = new AnnotationItem();
                lineAnn.Kind = ToolKind.Line; lineAnn.ColorHex = "#0A84FF"; lineAnn.StrokeWidthPx = 6;
                lineAnn.StartPoint = new Point(220, 184); lineAnn.EndPoint = new Point(450, 184);
                anns.Add(lineAnn);

                CaptureOverlayForm.RenderLiquidGlassPreview(lightBg, sel, anns, lightOut, new Point(430, 360), 14);
            }

            // Vista oscura con la tarjeta real
            using (Bitmap darkBg = new Bitmap(1220, 720, PixelFormat.Format32bppArgb))
            using (Bitmap card = new Bitmap(cardPath))
            {
                using (Graphics g = Graphics.FromImage(darkBg))
                {
                    g.Clear(Color.FromArgb(16, 22, 36));
                    using (SolidBrush block = new SolidBrush(Color.FromArgb(24, 33, 52)))
                    {
                        g.FillRectangle(block, 40, 72, 280, 240);
                        g.FillRectangle(block, 900, 96, 280, 260);
                    }
                    int cx = (darkBg.Width - card.Width) / 2;
                    int cy = 100;
                    g.DrawImage(card, cx, cy, card.Width, card.Height);
                }
                Rectangle sel = new Rectangle((darkBg.Width - card.Width) / 2, 100, card.Width, card.Height);
                List<AnnotationItem> anns = new List<AnnotationItem>();
                AnnotationItem blur = new AnnotationItem();
                blur.Kind = ToolKind.Blur; blur.BlurMode = BlurKind.Gaussian; blur.Strength = 2;
                blur.Bounds = new Rectangle(sel.Left + 60, sel.Top + 286, sel.Width - 120, 135);
                anns.Add(blur);
                AnnotationItem rectAnn = new AnnotationItem();
                rectAnn.Kind = ToolKind.Rect; rectAnn.ColorHex = "#FF3B30"; rectAnn.Strength = 2;
                rectAnn.Bounds = new Rectangle(sel.Left + 474, sel.Top + 46, 276, 58);
                anns.Add(rectAnn);
                AnnotationItem arrow = new AnnotationItem();
                arrow.Kind = ToolKind.Arrow; arrow.ColorHex = "#FF3B30"; arrow.Strength = 2;
                arrow.StartPoint = new Point(sel.Left + 470, sel.Top + 155);
                arrow.EndPoint = new Point(sel.Left + 592, sel.Top + 92);
                anns.Add(arrow);

                CaptureOverlayForm.RenderLiquidGlassPreview(darkBg, sel, anns, darkOut);
            }
        }

        private static void Assert(bool cond, string msg)
        {
            if (!cond) throw new Exception("FALLO ASSERT: " + msg);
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

                    // 3. OCR WinRT con autodeteccion de idioma en muestra real
                    OcrOutcome sampleOcr = OcrEngineLocal.TranscribeWithLanguage(src, "auto");
                    log.AppendLine(string.Format("3. OCR Muestra real: lang={0} ({1}), auto={2}, chars={3}", sampleOcr.LanguageTag, sampleOcr.LanguageName, sampleOcr.AutoDetected, sampleOcr.Text.Length));
                    Assert(sampleOcr.AutoDetected, "OCR debe reportar AutoDetected=true");
                    Assert(sampleOcr.LanguageTag.StartsWith("es", StringComparison.OrdinalIgnoreCase), "OCR muestra real debe identificar español");
                    Assert(sampleOcr.Text.ToLowerInvariant().Contains("factura"), "OCR muestra debe contener 'factura'");
                }

                // 4. OCR autodeteccion ingles vs español
                using (Bitmap esBmp = RenderSyntheticText(new string[] { "Configuración de la cuenta:", "revisa tu dirección de correo y guarda el archivo." }))
                {
                    OcrOutcome esOut = OcrEngineLocal.TranscribeWithLanguage(esBmp, "auto");
                    log.AppendLine(string.Format("4. OCR Español auto: lang={0}, text={1}", esOut.LanguageTag, esOut.Text.Replace("\r\n", " | ")));
                    Assert(esOut.LanguageTag.StartsWith("es", StringComparison.OrdinalIgnoreCase), "Debe detectar español");
                }
                using (Bitmap enBmp = RenderSyntheticText(new string[] { "Please review your billing settings", "and click save to update your account." }))
                {
                    OcrOutcome enOut = OcrEngineLocal.TranscribeWithLanguage(enBmp, "auto");
                    log.AppendLine(string.Format("5. OCR Ingles auto: lang={0}, text={1}", enOut.LanguageTag, enOut.Text.Replace("\r\n", " | ")));
                    Assert(enOut.LanguageTag.StartsWith("en", StringComparison.OrdinalIgnoreCase), "Debe detectar inglés");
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
                using (System.Windows.Forms.Control dummyInvoker = new System.Windows.Forms.Control())
                using (GlobalHotkeyHook hook = new GlobalHotkeyHook(dummyInvoker))
                {
                    hook.SetHotkeys(new string[] { "PrintScreen", "Ctrl+Shift+4" });
                    bool started = hook.Start();
                    string summary = hook.StatusSummary;
                    log.AppendLine(string.Format("7. GlobalHotkeyHook live: started={0}, summary={1}", started, summary));
                    Assert(started && hook.IsRunning, "GlobalHotkeyHook debe arrancar activo");
                    Assert(summary.Contains("Imp Pant"), "StatusSummary debe incluir Imp Pant");
                    hook.Stop();
                }

                // 8. Generar vistas previas Liquid Glass sobre fondo claro y oscuro
                string lightPreviewOut = Path.Combine(rootDir, "samples", "csharp_liquid_glass_claro.png");
                string darkPreviewOut = Path.Combine(rootDir, "samples", "csharp_liquid_glass_oscuro.png");
                RenderLiquidGlassSamples(sampleBefore, lightPreviewOut, darkPreviewOut);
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
