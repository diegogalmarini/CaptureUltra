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
        Text = 5,
        Select = 6
    }

    public enum BlurKind
    {
        Gaussian = 0,
        Pixelate = 1,
        // Tapado sólido opaco: no conserva ningún píxel original del área.
        Redact = 2
    }

    public sealed class AnnotationItem
    {
        public ToolKind Kind { get; set; }
        public BlurKind BlurMode { get; set; }
        public int Strength { get; set; }
        public int StrokeWidthPx { get; set; }
        public int BlurRadiusPx { get; set; }
        // Color sólido del modo Redact (opaco, sin transparencia).
        public string RedactColorHex { get; set; }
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
            BlurMode = BlurKind.Pixelate;
            RedactColorHex = AppConfig.RedactBlackHex;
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

        public void Translate(int dx, int dy)
        {
            if (Kind == ToolKind.Arrow || Kind == ToolKind.Line)
            {
                StartPoint = new Point(StartPoint.X + dx, StartPoint.Y + dy);
                EndPoint = new Point(EndPoint.X + dx, EndPoint.Y + dy);
            }
            else if (Kind == ToolKind.Rect || Kind == ToolKind.Blur)
            {
                Bounds = new Rectangle(Bounds.X + dx, Bounds.Y + dy, Bounds.Width, Bounds.Height);
            }
            else if (Kind == ToolKind.Freehand)
            {
                if (Points != null)
                {
                    for (int i = 0; i < Points.Count; i++)
                    {
                        Points[i] = new Point(Points[i].X + dx, Points[i].Y + dy);
                    }
                }
            }
            else if (Kind == ToolKind.Text)
            {
                StartPoint = new Point(StartPoint.X + dx, StartPoint.Y + dy);
            }
        }

        public AnnotationItem SnapshotGeometry()
        {
            AnnotationItem copy = new AnnotationItem();
            copy.Kind = Kind;
            copy.Bounds = Bounds;
            copy.StartPoint = StartPoint;
            copy.EndPoint = EndPoint;
            copy.Points = new List<Point>();
            if (Points != null)
            {
                for (int i = 0; i < Points.Count; i++)
                {
                    copy.Points.Add(Points[i]);
                }
            }
            return copy;
        }

        public void RestoreGeometry(AnnotationItem snap)
        {
            if (snap == null) return;
            Bounds = snap.Bounds;
            StartPoint = snap.StartPoint;
            EndPoint = snap.EndPoint;
            Points = new List<Point>();
            if (snap.Points != null)
            {
                for (int i = 0; i < snap.Points.Count; i++)
                {
                    Points.Add(snap.Points[i]);
                }
            }
        }

        public Rectangle GetVisualBounds()
        {
            if (Kind == ToolKind.Rect || Kind == ToolKind.Blur)
            {
                return Bounds;
            }
            if (Kind == ToolKind.Arrow || Kind == ToolKind.Line)
            {
                return NormalizeRect(StartPoint.X, StartPoint.Y, EndPoint.X, EndPoint.Y);
            }
            if (Kind == ToolKind.Freehand && Points != null && Points.Count > 0)
            {
                int minX = Points[0].X;
                int minY = Points[0].Y;
                int maxX = minX;
                int maxY = minY;
                for (int i = 1; i < Points.Count; i++)
                {
                    if (Points[i].X < minX) minX = Points[i].X;
                    if (Points[i].Y < minY) minY = Points[i].Y;
                    if (Points[i].X > maxX) maxX = Points[i].X;
                    if (Points[i].Y > maxY) maxY = Points[i].Y;
                }
                return new Rectangle(minX, minY, Math.Max(4, maxX - minX), Math.Max(4, maxY - minY));
            }
            return new Rectangle(StartPoint.X, StartPoint.Y - 16, 40, 20);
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
        // true cuando el usuario ha elegido el modo a mano (barra o ajustes).
        // Las configuraciones de la 1.2.0 no lo tienen: allí "gaussian" era el
        // valor por defecto y no se puede distinguir de una elección.
        public bool blur_mode_user_set { get; set; }
        // "black" (por defecto) o "dark_gray".
        public string redact_color { get; set; }
        public int default_blur_strength { get; set; }
        public int default_stroke_size { get; set; }
        public bool show_notifications { get; set; }
        public string ocr_language { get; set; }
        public bool ocr_auto_copy { get; set; }
        public string ui_language { get; set; }

        public AppConfig()
        {
            primary_hotkey = "PrintScreen";
            secondary_hotkey = "Ctrl+Shift+4";
            save_dir = DefaultSaveDir();
            quick_save = false;
            default_color = "#F25C05";
            default_blur_mode = "pixelate";
            blur_mode_user_set = false;
            redact_color = "black";
            default_blur_strength = 2;
            default_stroke_size = 2;
            show_notifications = true;
            ocr_language = "auto";
            ocr_auto_copy = true;
            ui_language = "auto";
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

        public const string RedactBlackHex = "#000000";
        public const string RedactDarkGrayHex = "#2B2B2B";

        public BlurKind ResolvedBlurMode()
        {
            return ParseBlurMode(default_blur_mode);
        }

        public static BlurKind ParseBlurMode(string value)
        {
            if (string.Equals(value, "gaussian", StringComparison.OrdinalIgnoreCase)) return BlurKind.Gaussian;
            if (string.Equals(value, "redact", StringComparison.OrdinalIgnoreCase)) return BlurKind.Redact;
            return BlurKind.Pixelate;
        }

        public static string BlurModeToString(BlurKind mode)
        {
            if (mode == BlurKind.Gaussian) return "gaussian";
            if (mode == BlurKind.Redact) return "redact";
            return "pixelate";
        }

        public string ResolvedRedactColorHex()
        {
            return string.Equals(redact_color, "dark_gray", StringComparison.OrdinalIgnoreCase)
                ? RedactDarkGrayHex
                : RedactBlackHex;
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

        // 1.3.0: el modo por defecto pasa de "gaussian" a "pixelate".
        // Hasta la 1.2.0 se guardaba siempre "gaussian" aunque el usuario no lo
        // hubiera elegido, así que solo "pixelate" o "redact" prueban una
        // elección. Un "gaussian" sin marca se trata como el antiguo valor por
        // defecto y pasa a pixelado, que es la opción más segura.
        public void MigrateBlurDefault()
        {
            if (blur_mode_user_set) return;
            if (string.Equals(default_blur_mode, "pixelate", StringComparison.OrdinalIgnoreCase)
                || string.Equals(default_blur_mode, "redact", StringComparison.OrdinalIgnoreCase))
            {
                blur_mode_user_set = true;
                return;
            }
            default_blur_mode = "pixelate";
        }

        public void Normalize()
        {
            if (string.IsNullOrEmpty(primary_hotkey)) primary_hotkey = "PrintScreen";
            if (secondary_hotkey == null) secondary_hotkey = "";
            if (string.IsNullOrEmpty(save_dir)) save_dir = DefaultSaveDir();
            if (string.IsNullOrEmpty(default_color)) default_color = "#F25C05";
            if (default_blur_mode != "gaussian" && default_blur_mode != "pixelate" && default_blur_mode != "redact") default_blur_mode = "pixelate";
            if (redact_color != "black" && redact_color != "dark_gray") redact_color = "black";
            if (default_blur_strength < 1) default_blur_strength = 1;
            if (default_blur_strength > 3) default_blur_strength = 3;
            if (default_stroke_size < 1) default_stroke_size = 1;
            if (default_stroke_size > 3) default_stroke_size = 3;
            if (string.IsNullOrEmpty(ocr_language)) ocr_language = "auto";
            if (string.IsNullOrEmpty(ui_language)) ui_language = "auto";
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
                cfg.MigrateBlurDefault();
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
