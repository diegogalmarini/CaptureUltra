using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using Windows.Foundation;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace CapturUltra
{
    public sealed class OcrLanguageInfo
    {
        public string Tag { get; private set; }
        public string Name { get; private set; }

        public OcrLanguageInfo(string tag, string name)
        {
            Tag = tag;
            Name = name;
        }
    }

    public sealed class OcrOutcome
    {
        public string Text { get; private set; }
        public string LanguageTag { get; private set; }
        public string LanguageName { get; private set; }
        public bool AutoDetected { get; private set; }

        public OcrOutcome(string text, string languageTag, string languageName, bool autoDetected)
        {
            Text = text;
            LanguageTag = languageTag;
            LanguageName = languageName;
            AutoDetected = autoDetected;
        }
    }

    public static class OcrEngineLocal
    {
        private sealed class Candidate
        {
            public string Tag;
            public string Name;
            public string Text;
        }

        private static readonly Dictionary<string, HashSet<string>> StopWords = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> Diacritics = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        static OcrEngineLocal()
        {
            StopWords["es"] = new HashSet<string>(new string[] {
                "el", "la", "los", "las", "un", "una", "unos", "unas", "de", "del", "al", "y", "e", "o", "u",
                "en", "con", "por", "para", "sin", "sobre", "entre", "que", "como", "se", "su", "sus", "tu", "tus",
                "mi", "mis", "es", "son", "fue", "no", "si", "sí", "más", "pero", "este", "esta", "estos", "estas",
                "revisa", "cuenta", "correo", "archivo", "configuración", "local", "factura", "facturación",
                "guardar", "guarda", "privado", "privada", "datos", "teléfono", "móvil", "automática", "activar",
                "dirección", "pulsa", "aquí", "captura", "texto", "clave", "personal", "idioma", "copiar"
            }, StringComparer.OrdinalIgnoreCase);

            StopWords["en"] = new HashSet<string>(new string[] {
                "the", "and", "for", "with", "your", "you", "to", "of", "in", "on", "at", "by", "from", "or", "as",
                "is", "are", "was", "were", "be", "this", "that", "these", "those", "it", "its", "an", "not", "can",
                "will", "please", "review", "click", "save", "update", "account", "settings", "billing", "email",
                "phone", "password", "file", "local", "auto", "automatic", "button", "error", "warning", "privacy"
            }, StringComparer.OrdinalIgnoreCase);

            StopWords["fr"] = new HashSet<string>(new string[] {
                "le", "la", "les", "un", "une", "des", "de", "du", "et", "ou", "en", "pour", "avec", "sur", "dans",
                "est", "sont", "vous", "votre", "ce", "cette", "paramètres", "compte", "enregistrer", "fichier"
            }, StringComparer.OrdinalIgnoreCase);

            StopWords["pt"] = new HashSet<string>(new string[] {
                "o", "a", "os", "as", "um", "uma", "de", "do", "da", "dos", "das", "em", "no", "na", "para", "com",
                "por", "que", "seu", "sua", "configurações", "conta", "salvar", "arquivo", "privacidade"
            }, StringComparer.OrdinalIgnoreCase);

            StopWords["de"] = new HashSet<string>(new string[] {
                "der", "die", "das", "ein", "eine", "und", "oder", "für", "mit", "auf", "in", "von", "zu", "ist",
                "sind", "sie", "ihr", "konto", "einstellungen", "speichern", "datei"
            }, StringComparer.OrdinalIgnoreCase);

            StopWords["it"] = new HashSet<string>(new string[] {
                "il", "lo", "la", "i", "gli", "le", "un", "una", "di", "del", "della", "e", "o", "in", "con", "per",
                "che", "è", "sono", "tuo", "tua", "impostazioni", "salva", "file"
            }, StringComparer.OrdinalIgnoreCase);

            Diacritics["es"] = "áéíóúüñ¿¡ÁÉÍÓÚÜÑ";
            Diacritics["fr"] = "àâäæçéèêëîïôœùûüÿÀÂÄÆÇÉÈÊËÎÏÔŒÙÛÜŸ";
            Diacritics["pt"] = "áâãàçéêíóôõúÁÂÃÀÇÉÊÍÓÔÕÚ";
            Diacritics["de"] = "äöüßÄÖÜ";
            Diacritics["it"] = "àèéìíîòóùúÀÈÉÌÍÎÒÓÙÚ";
        }

        private static T AwaitWinRt<T>(IAsyncOperation<T> op)
        {
            if (op.Status == AsyncStatus.Started)
            {
                ManualResetEventSlim ev = new ManualResetEventSlim(false);
                op.Completed = delegate { ev.Set(); };
                ev.Wait();
                ev.Dispose();
            }
            if (op.Status == AsyncStatus.Error)
            {
                throw op.ErrorCode;
            }
            return op.GetResults();
        }

        public static List<OcrLanguageInfo> GetAvailableLanguages()
        {
            List<OcrLanguageInfo> list = new List<OcrLanguageInfo>();
            try
            {
                IReadOnlyList<Language> langs = OcrEngine.AvailableRecognizerLanguages;
                for (int i = 0; i < langs.Count; i++)
                {
                    list.Add(new OcrLanguageInfo(langs[i].LanguageTag, langs[i].DisplayName));
                }
            }
            catch { }
            if (list.Count == 0)
            {
                list.Add(new OcrLanguageInfo("es-ES", "Español (España)"));
                list.Add(new OcrLanguageInfo("en-US", "Inglés (Estados Unidos)"));
            }
            return list;
        }

        public static List<string> GetInstalledLanguageTags()
        {
            List<string> tags = new List<string>();
            try
            {
                IReadOnlyList<Language> langs = OcrEngine.AvailableRecognizerLanguages;
                for (int i = 0; i < langs.Count; i++)
                {
                    tags.Add(langs[i].LanguageTag);
                }
            }
            catch { }
            return tags;
        }

        private static Bitmap Preprocess(Bitmap source)
        {
            int w = source.Width;
            int h = source.Height;
            int targetW = (w < 500 || h < 250) ? w * 2 : w;
            int targetH = (w < 500 || h < 250) ? h * 2 : h;
            Bitmap res = new Bitmap(targetW, targetH, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(res))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(source, 0, 0, targetW, targetH);
            }
            return res;
        }

        private static double ComputeMeanLuma(Bitmap bmp)
        {
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int totalBytes = bd.Stride * bmp.Height;
                byte[] buf = new byte[totalBytes];
                Marshal.Copy(bd.Scan0, buf, 0, totalBytes);
                long sum = 0;
                long count = 0;
                int stepY = Math.Max(1, bmp.Height / 60);
                int stepX = Math.Max(1, bmp.Width / 60);
                for (int y = 0; y < bmp.Height; y += stepY)
                {
                    int row = y * bd.Stride;
                    for (int x = 0; x < bmp.Width; x += stepX)
                    {
                        int p = row + x * 4;
                        int luma = (buf[p + 2] * 299 + buf[p + 1] * 587 + buf[p] * 114) / 1000;
                        sum += luma;
                        count++;
                    }
                }
                return count > 0 ? (double)sum / count : 128.0;
            }
            finally
            {
                bmp.UnlockBits(bd);
            }
        }

        private static Bitmap InvertBitmap(Bitmap src)
        {
            Bitmap inv = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(inv))
            {
                ColorMatrix cm = new ColorMatrix(new float[][]
                {
                    new float[] {-1, 0, 0, 0, 0},
                    new float[] {0, -1, 0, 0, 0},
                    new float[] {0, 0, -1, 0, 0},
                    new float[] {0, 0, 0, 1, 0},
                    new float[] {1, 1, 1, 0, 1}
                });
                using (ImageAttributes ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(cm);
                    g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
                }
            }
            return inv;
        }

        private static SoftwareBitmap BitmapToSoftwareBitmap(Bitmap bmp)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                byte[] pngBytes = ms.ToArray();
                using (InMemoryRandomAccessStream ras = new InMemoryRandomAccessStream())
                {
                    using (DataWriter writer = new DataWriter(ras.GetOutputStreamAt(0)))
                    {
                        writer.WriteBytes(pngBytes);
                        AwaitWinRt<uint>(writer.StoreAsync());
                        AwaitWinRt<bool>(writer.FlushAsync());
                        writer.DetachStream();
                    }
                    ras.Seek(0);
                    BitmapDecoder decoder = AwaitWinRt(BitmapDecoder.CreateAsync(ras));
                    return AwaitWinRt(decoder.GetSoftwareBitmapAsync());
                }
            }
        }

        private static string ExtractLines(OcrResult result)
        {
            if (result == null || result.Lines == null) return "";
            List<string> lines = new List<string>();
            for (int i = 0; i < result.Lines.Count; i++)
            {
                string t = result.Lines[i].Text;
                if (!string.IsNullOrEmpty(t)) lines.Add(t.TrimEnd());
            }
            return string.Join(Environment.NewLine, lines.ToArray()).Trim();
        }

        private static List<Candidate> RecognizeCandidates(Bitmap prepared, string languageTag)
        {
            List<Candidate> candidates = new List<Candidate>();
            using (SoftwareBitmap sb = BitmapToSoftwareBitmap(prepared))
            {
                if (string.Equals(languageTag, "auto", StringComparison.OrdinalIgnoreCase))
                {
                    IReadOnlyList<Language> langs = OcrEngine.AvailableRecognizerLanguages;
                    for (int i = 0; i < langs.Count; i++)
                    {
                        Language lang = langs[i];
                        OcrEngine eng = OcrEngine.TryCreateFromLanguage(lang);
                        if (eng != null)
                        {
                            OcrResult ocrRes = AwaitWinRt(eng.RecognizeAsync(sb));
                            Candidate c = new Candidate();
                            c.Tag = lang.LanguageTag;
                            c.Name = lang.DisplayName;
                            c.Text = ExtractLines(ocrRes);
                            candidates.Add(c);
                        }
                    }
                }
                else
                {
                    OcrEngine eng = null;
                    string usedTag = languageTag;
                    string usedName = languageTag;
                    if (!string.IsNullOrEmpty(languageTag))
                    {
                        try
                        {
                            Language lang = new Language(languageTag);
                            if (OcrEngine.IsLanguageSupported(lang))
                            {
                                eng = OcrEngine.TryCreateFromLanguage(lang);
                                usedTag = lang.LanguageTag;
                                usedName = lang.DisplayName;
                            }
                        }
                        catch { }
                    }
                    if (eng == null)
                    {
                        eng = OcrEngine.TryCreateFromUserProfileLanguages();
                        if (eng != null)
                        {
                            usedTag = eng.RecognizerLanguage.LanguageTag;
                            usedName = eng.RecognizerLanguage.DisplayName;
                        }
                    }
                    if (eng != null)
                    {
                        OcrResult ocrRes = AwaitWinRt(eng.RecognizeAsync(sb));
                        Candidate c = new Candidate();
                        c.Tag = usedTag;
                        c.Name = usedName;
                        c.Text = ExtractLines(ocrRes);
                        candidates.Add(c);
                    }
                }
            }
            return candidates;
        }

        private static int CountCjk(string text)
        {
            int count = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if ((ch >= '\u4e00' && ch <= '\u9fff') || (ch >= '\u3040' && ch <= '\u30ff') || (ch >= '\uac00' && ch <= '\ud7af'))
                {
                    count++;
                }
            }
            return count;
        }

        private static double ScoreCandidate(string tag, string text)
        {
            if (string.IsNullOrEmpty(text) || text.Trim().Length == 0) return -1.0;
            string clean = text.Trim();
            int dash = tag.IndexOf('-');
            string baseLang = (dash > 0 ? tag.Substring(0, dash) : tag).ToLowerInvariant();
            int cjk = CountCjk(clean);

            MatchCollection matches = Regex.Matches(clean, @"[A-Za-zÁÉÍÓÚÜÑáéíóúüñÀ-ÿ]+");
            int latinWords = matches.Count;
            int digits = 0;
            for (int i = 0; i < clean.Length; i++)
            {
                if (char.IsDigit(clean[i])) digits++;
            }

            double score = 0.0;
            if (baseLang == "zh" || baseLang == "ja" || baseLang == "ko")
            {
                if (cjk >= 2) score += cjk * 4.0;
                else score += latinWords * 0.25 + digits * 0.05;
                return score;
            }

            score += latinWords * 0.6 + digits * 0.1;

            HashSet<string> ownStops;
            StopWords.TryGetValue(baseLang, out ownStops);

            for (int i = 0; i < matches.Count; i++)
            {
                string w = matches[i].Value.ToLowerInvariant();
                if (ownStops != null && ownStops.Contains(w))
                {
                    score += 6.0;
                }
                foreach (KeyValuePair<string, HashSet<string>> kv in StopWords)
                {
                    if (!string.Equals(kv.Key, baseLang, StringComparison.OrdinalIgnoreCase) && kv.Value.Contains(w))
                    {
                        score -= 2.5;
                    }
                }
            }

            string diacSet;
            if (Diacritics.TryGetValue(baseLang, out diacSet))
            {
                for (int i = 0; i < clean.Length; i++)
                {
                    if (diacSet.IndexOf(clean[i]) >= 0)
                    {
                        score += 4.5;
                    }
                }
            }

            if (cjk > latinWords * 2 && cjk >= 4)
            {
                score -= cjk * 2.0;
            }

            return score;
        }

        private static OcrOutcome PickBest(List<Candidate> candidates, bool autoMode)
        {
            if (candidates.Count == 0)
            {
                return new OcrOutcome("", "es-ES", "Español (España)", autoMode);
            }
            if (!autoMode)
            {
                Candidate first = candidates[0];
                return new OcrOutcome(first.Text, first.Tag, first.Name, false);
            }

            Candidate best = candidates[0];
            double bestScore = double.NegativeInfinity;
            for (int i = 0; i < candidates.Count; i++)
            {
                double s = ScoreCandidate(candidates[i].Tag, candidates[i].Text);
                if (s > bestScore)
                {
                    bestScore = s;
                    best = candidates[i];
                }
            }
            return new OcrOutcome(best.Text, best.Tag, best.Name, true);
        }

        public static OcrOutcome TranscribeWithLanguage(Bitmap image, string languageTag)
        {
            bool autoMode = string.IsNullOrEmpty(languageTag) || string.Equals(languageTag, "auto", StringComparison.OrdinalIgnoreCase);
            using (Bitmap prepared = Preprocess(image))
            {
                OcrOutcome first = PickBest(RecognizeCandidates(prepared, autoMode ? "auto" : languageTag), autoMode);
                double luma = ComputeMeanLuma(prepared);
                if (luma < 95.0 && first.Text.Trim().Length < 8)
                {
                    using (Bitmap inverted = InvertBitmap(prepared))
                    {
                        OcrOutcome alt = PickBest(RecognizeCandidates(inverted, autoMode ? "auto" : languageTag), autoMode);
                        if (alt.Text.Trim().Length > first.Text.Trim().Length)
                        {
                            return alt;
                        }
                    }
                }
                return first;
            }
        }
    }
}
