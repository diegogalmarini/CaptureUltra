using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace CapturUltra
{
    public enum ToolKind
    {
        Freehand = 0,
        Line = 1,
        Arrow = 2,
        Rect = 3,
        Blur = 4,
        Text = 5
    }

    public enum BlurKind
    {
        Gaussian = 0,
        Pixelate = 1
    }

    public sealed class AnnotationItem
    {
        public ToolKind Kind { get; set; }
        public BlurKind BlurMode { get; set; }
        public int Strength { get; set; }
        public int StrokeWidthPx { get; set; }
        public int BlurRadiusPx { get; set; }
        public string ColorHex { get; set; }
        public Rectangle Bounds { get; set; }
        public Point StartPoint { get; set; }
        public Point EndPoint { get; set; }
        public List<Point> Points { get; set; }
        public string TextValue { get; set; }

        public AnnotationItem()
        {
            ColorHex = "#F25C05";
            Strength = 2;
            BlurMode = BlurKind.Gaussian;
            Points = new List<Point>();
            TextValue = "";
        }

        public static Rectangle NormalizeRect(int x1, int y1, int x2, int y2)
        {
            int left = Math.Min(x1, x2);
            int top = Math.Min(y1, y2);
            int w = Math.Abs(x2 - x1);
            int h = Math.Abs(y2 - y1);
            return new Rectangle(left, top, w, h);
        }

        public static Rectangle ClampRect(Rectangle r, int maxW, int maxH)
        {
            int x1 = Math.Max(0, Math.Min(r.Left, maxW));
            int y1 = Math.Max(0, Math.Min(r.Top, maxH));
            int x2 = Math.Max(0, Math.Min(r.Right, maxW));
            int y2 = Math.Max(0, Math.Min(r.Bottom, maxH));
            return new Rectangle(x1, y1, Math.Max(0, x2 - x1), Math.Max(0, y2 - y1));
        }

        public bool IsMeaningful()
        {
            if (Kind == ToolKind.Arrow || Kind == ToolKind.Line)
            {
                int dx = EndPoint.X - StartPoint.X;
                int dy = EndPoint.Y - StartPoint.Y;
                return (dx * dx + dy * dy) >= 16;
            }
            if (Kind == ToolKind.Blur || Kind == ToolKind.Rect)
            {
                return Bounds.Width >= 6 && Bounds.Height >= 6;
            }
            if (Kind == ToolKind.Freehand)
            {
                return Points != null && Points.Count >= 2;
            }
            if (Kind == ToolKind.Text)
            {
                return !string.IsNullOrEmpty(TextValue) && TextValue.Trim().Length > 0;
            }
            return false;
        }
    }

    public sealed class AppConfig
    {
        public string primary_hotkey { get; set; }
        public string secondary_hotkey { get; set; }
        public string save_dir { get; set; }
        public bool quick_save { get; set; }
        public string default_color { get; set; }
        public string default_blur_mode { get; set; }
        public int default_blur_strength { get; set; }
        public int default_stroke_size { get; set; }
        public bool show_notifications { get; set; }
        public string ocr_language { get; set; }
        public bool ocr_auto_copy { get; set; }

        public AppConfig()
        {
            primary_hotkey = "PrintScreen";
            secondary_hotkey = "Ctrl+Shift+4";
            save_dir = DefaultSaveDir();
            quick_save = false;
            default_color = "#F25C05";
            default_blur_mode = "gaussian";
            default_blur_strength = 2;
            default_stroke_size = 2;
            show_notifications = true;
            ocr_language = "auto";
            ocr_auto_copy = true;
        }

        public static string DefaultConfigPath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "CaptureUltra", "config.json");
        }

        public static string DefaultSaveDir()
        {
            string pics = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (string.IsNullOrEmpty(pics) || !Directory.Exists(pics))
            {
                pics = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }
            return Path.Combine(pics, "CaptureUltra");
        }

        public string ResolvedSaveDir()
        {
            if (string.IsNullOrEmpty(save_dir) || save_dir.Trim().Length == 0)
            {
                return DefaultSaveDir();
            }
            return save_dir;
        }

        public BlurKind ResolvedBlurMode()
        {
            return string.Equals(default_blur_mode, "pixelate", StringComparison.OrdinalIgnoreCase)
                ? BlurKind.Pixelate
                : BlurKind.Gaussian;
        }

        public List<string> ActiveHotkeys()
        {
            List<string> list = new List<string>();
            if (!string.IsNullOrEmpty(primary_hotkey) && primary_hotkey.Trim().Length > 0)
            {
                list.Add(primary_hotkey.Trim());
            }
            if (!string.IsNullOrEmpty(secondary_hotkey) && secondary_hotkey.Trim().Length > 0)
            {
                string sec = secondary_hotkey.Trim();
                if (!list.Contains(sec))
                {
                    list.Add(sec);
                }
            }
            return list;
        }

        public void Normalize()
        {
            if (string.IsNullOrEmpty(primary_hotkey)) primary_hotkey = "PrintScreen";
            if (secondary_hotkey == null) secondary_hotkey = "";
            if (string.IsNullOrEmpty(save_dir)) save_dir = DefaultSaveDir();
            if (string.IsNullOrEmpty(default_color)) default_color = "#F25C05";
            if (default_blur_mode != "gaussian" && default_blur_mode != "pixelate") default_blur_mode = "gaussian";
            if (default_blur_strength < 1) default_blur_strength = 1;
            if (default_blur_strength > 3) default_blur_strength = 3;
            if (default_stroke_size < 1) default_stroke_size = 1;
            if (default_stroke_size > 3) default_stroke_size = 3;
            if (string.IsNullOrEmpty(ocr_language)) ocr_language = "auto";
        }

        public void Save(string path)
        {
            Normalize();
            string target = string.IsNullOrEmpty(path) ? DefaultConfigPath() : path;
            string dir = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            JavaScriptSerializer js = new JavaScriptSerializer();
            string json = js.Serialize(this);
            File.WriteAllText(target, json, Encoding.UTF8);
        }

        public void Save()
        {
            Save(null);
        }

        public static AppConfig Load(string path)
        {
            bool useDefault = string.IsNullOrEmpty(path);
            string target = useDefault ? DefaultConfigPath() : path;
            if (!File.Exists(target) && useDefault)
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string legacyPath = Path.Combine(appData, "CapturUltra", "config.json");
                if (File.Exists(legacyPath))
                {
                    AppConfig migrated = ReadConfigFile(legacyPath);
                    try { migrated.Save(target); } catch { }
                    return migrated;
                }
                return new AppConfig();
            }
            if (!File.Exists(target))
            {
                return new AppConfig();
            }
            return ReadConfigFile(target);
        }

        private static AppConfig ReadConfigFile(string target)
        {
            try
            {
                string raw = File.ReadAllText(target, Encoding.UTF8);
                JavaScriptSerializer js = new JavaScriptSerializer();
                AppConfig cfg = js.Deserialize<AppConfig>(raw);
                if (cfg == null) cfg = new AppConfig();
                cfg.Normalize();
                return cfg;
            }
            catch
            {
                return new AppConfig();
            }
        }

        public static AppConfig Load()
        {
            return Load(null);
        }
    }

    public static class AppLog
    {
        private static readonly object LogSync = new object();

        public static string LogPath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "CaptureUltra", "captureultra.log");
        }

        public static void Write(string msg)
        {
            try
            {
                string path = LogPath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                lock (LogSync)
                {
                    FileInfo fi = new FileInfo(path);
                    if (fi.Exists && fi.Length > 131072)
                    {
                        File.WriteAllText(path, "", Encoding.UTF8);
                    }
                    string line = string.Format("[{0}] {1}{2}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), msg, Environment.NewLine);
                    File.AppendAllText(path, line, Encoding.UTF8);
                }
            }
            catch { }
        }
    }
}
