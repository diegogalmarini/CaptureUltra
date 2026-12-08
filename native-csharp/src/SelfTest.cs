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
