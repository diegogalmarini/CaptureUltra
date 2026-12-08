using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CapturUltra
{
    public sealed class TrayController : ApplicationContext
    {
        public const string PipeName = "CaptureUltra_Native_IPC_v1";

        private sealed class UiDispatcherControl : Control
        {
            public UiDispatcherControl()
            {
                CreateHandle();
            }
        }

        private readonly UiDispatcherControl _invoker;
        private readonly NotifyIcon _tray;
        private readonly ContextMenuStrip _menu;
        private readonly AppConfig _config;
        private readonly GlobalHotkeyHook _hook;
        private readonly CaptureOverlayForm _overlay;
        private SettingsForm _settingsForm;
        private TranscriptionForm _transcriptionForm;
        private volatile bool _exiting;
        private Thread _ipcThread;

        public TrayController(string initialAction)
        {
            _invoker = new UiDispatcherControl();
            _config = AppConfig.Load();

            _hook = new GlobalHotkeyHook(_invoker);
            _hook.SetHotkeys(_config.ActiveHotkeys());
            _hook.Triggered += OnHotkeyTriggered;
            _hook.HookError += OnHookError;

            _overlay = new CaptureOverlayForm(_config);
            _overlay.FinishedCopy += OnCaptureCopied;
            _overlay.FinishedSave += OnCaptureSaved;
            _overlay.TranscribeRequested += OnTranscribeRequested;
            _overlay.Cancelled += OnCaptureCancelled;

            _menu = new ContextMenuStrip();
            _tray = new NotifyIcon();
            _tray.Icon = Icons.LoadTrayIcon();
            _tray.ContextMenuStrip = _menu;
            _tray.MouseClick += OnTrayMouseClick;

            RefreshMenu();
            _tray.Visible = true;
            _hook.Start();
            AppLog.Write("CaptureUltra iniciado. Atajos: " + _hook.StatusSummary);
            StartIpcServer();

            if (initialAction == "capture")
            {
                TriggerSoon(delegate { TriggerCapture(false); });
            }
            else if (initialAction == "settings")
            {
                TriggerSoon(OpenSettings);
            }
            else if (_config.show_notifications)
            {
                string hk = HotkeyParser.FormatDisplay(_config.primary_hotkey);
                _tray.ShowBalloonTip(2500, "CaptureUltra", string.Format("Listo en segundo plano. Pulsa {0} para capturar.", hk), ToolTipIcon.None);
            }
        }

        private static void TriggerSoon(Action action)
        {
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
            t.Interval = 150;
            t.Tick += delegate
            {
                t.Stop();
                t.Dispose();
                action();
            };
            t.Start();
        }

        private void RefreshMenu()
        {
            _menu.Items.Clear();
            string ver = string.IsNullOrEmpty(Application.ProductVersion) ? "1.1.3" : Application.ProductVersion;
            string hk = HotkeyParser.FormatDisplay(_config.primary_hotkey);
            string tip = string.Format("CaptureUltra v{0} - Pulsa {1}", ver, hk);
            _tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;

            ToolStripMenuItem itemCap = new ToolStripMenuItem(string.Format("Nueva captura ({0})", hk));
            itemCap.Click += delegate { TriggerCapture(false); };
            _menu.Items.Add(itemCap);

            ToolStripMenuItem itemOcr = new ToolStripMenuItem("Transcribir texto (OCR)");
            itemOcr.Click += delegate { TriggerCapture(true); };
            _menu.Items.Add(itemOcr);

            ToolStripMenuItem itemDir = new ToolStripMenuItem("Abrir carpeta de capturas");
            itemDir.Click += delegate { OpenSaveFolder(); };
            _menu.Items.Add(itemDir);

            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem itemCfg = new ToolStripMenuItem("Configuración y atajos…");
            itemCfg.Click += delegate { OpenSettings(); };
            _menu.Items.Add(itemCfg);

            ToolStripMenuItem itemStart = new ToolStripMenuItem("Iniciar con Windows");
            itemStart.Checked = StartupManager.IsStartupEnabled();
            itemStart.CheckOnClick = true;
            itemStart.CheckedChanged += delegate
            {
                try
                {
                    StartupManager.SetStartupEnabled(itemStart.Checked);
                }
                catch { }
            };
            _menu.Items.Add(itemStart);

            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem itemSupport = new ToolStripMenuItem("Apoyar a CaptureUltra \u2665");
            itemSupport.Click += delegate { OpenSupportLink(); };
            _menu.Items.Add(itemSupport);

            ToolStripMenuItem itemVer = new ToolStripMenuItem(string.Format("CaptureUltra v{0}", ver));
            itemVer.Enabled = false;
            _menu.Items.Add(itemVer);

            ToolStripMenuItem itemQuit = new ToolStripMenuItem("Salir");
            itemQuit.Click += delegate { QuitApp(); };
            _menu.Items.Add(itemQuit);
        }

        private void StartIpcServer()
        {
            _ipcThread = new Thread(IpcLoop);
            _ipcThread.Name = "CapturUltraIpcThread";
            _ipcThread.IsBackground = true;
            _ipcThread.Start();
        }

        private void IpcLoop()
        {
            while (!_exiting)
            {
                try
                {
                    using (NamedPipeServerStream server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.None))
                    {
                        server.WaitForConnection();
                        if (_exiting) break;
                        using (StreamReader reader = new StreamReader(server, Encoding.UTF8))
                        {
                            string cmd = (reader.ReadToEnd() ?? "").Trim().ToUpperInvariant();
                            _invoker.BeginInvoke((Action)delegate
                            {
                                if (cmd == "SETTINGS") OpenSettings();
                                else TriggerCapture(false);
                            });
                        }
                    }
                }
                catch
                {
                    if (_exiting) break;
                    Thread.Sleep(200);
                }
            }
        }

        private void OnTrayMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                TriggerCapture(false);
            }
        }

        private void OnHotkeyTriggered(string spec)
        {
            if (_settingsForm != null && !_settingsForm.IsDisposed && _settingsForm.Visible)
            {
                return;
            }
            TriggerCapture(false);
        }

        private void OnHookError(string message)
        {
            _tray.ShowBalloonTip(4000, "CaptureUltra", message, ToolTipIcon.Warning);
        }

        public void TriggerCapture(bool autoTranscribe)
        {
            if (_overlay.IsDisposed || _overlay.Visible) return;
            _hook.SetPaused(true);
            try
            {
                Rectangle vs = SystemInformation.VirtualScreen;
                Bitmap shot = Renderer.CaptureVirtualDesktop();
                _overlay.StartCapture(shot, vs, autoTranscribe);
            }
            catch (Exception ex)
            {
                AppLog.Write("TriggerCapture fallo: " + ex.ToString());
                _hook.SetPaused(false);
            }
        }

        private void OnCaptureCopied(string dims)
        {
            _hook.SetPaused(false);
            if (_config.show_notifications)
            {
                _tray.ShowBalloonTip(2500, "CaptureUltra", string.Format("Captura copiada al portapapeles ({0}).", dims), ToolTipIcon.None);
            }
        }

        private void OnCaptureSaved(string path)
        {
            _hook.SetPaused(false);
            if (_config.show_notifications)
            {
                _tray.ShowBalloonTip(3000, "CaptureUltra", "PNG guardado en:\n" + path, ToolTipIcon.None);
            }
        }

        private void OnCaptureCancelled()
        {
            _hook.SetPaused(false);
        }

        private void OnTranscribeRequested(Bitmap croppedBmp)
        {
            _hook.SetPaused(false);
            OcrOutcome outcome = OcrEngineLocal.TranscribeWithLanguage(croppedBmp, _config.ocr_language);
            bool copied = false;
            if (!string.IsNullOrEmpty(outcome.Text) && _config.ocr_auto_copy)
            {
                Clipboard.SetText(outcome.Text);
                copied = true;
            }
            if (_config.show_notifications && !string.IsNullOrEmpty(outcome.Text))
            {
                string msg = copied
                    ? string.Format("Texto ({0}) copiado al portapapeles.", outcome.LanguageName)
                    : string.Format("Texto ({0}) transcrito.", outcome.LanguageName);
                _tray.ShowBalloonTip(2500, "CaptureUltra", msg, ToolTipIcon.None);
            }

            if (_transcriptionForm != null && !_transcriptionForm.IsDisposed)
            {
                _transcriptionForm.Close();
                _transcriptionForm.Dispose();
            }
            _transcriptionForm = new TranscriptionForm(_config, croppedBmp, outcome, copied);
            _transcriptionForm.SelectNewRegionRequested += delegate { TriggerSoon(delegate { TriggerCapture(true); }); };
            _transcriptionForm.Show();
            _transcriptionForm.BringToFront();
            _transcriptionForm.Activate();
        }

        public void OpenSettings()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                _settingsForm = new SettingsForm(_config, _hook);
                _settingsForm.SettingsApplied += RefreshMenu;
            }
            _settingsForm.LoadValues();
            _settingsForm.Show();
            _settingsForm.BringToFront();
            _settingsForm.Activate();
        }

        private void OpenSaveFolder()
        {
            string dir = _config.ResolvedSaveDir();
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            Process.Start("explorer.exe", dir);
        }

        private static void OpenSupportLink()
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://captureultra.com/#support") { UseShellExecute = true });
            }
            catch { }
        }

        private void QuitApp()
        {
            _exiting = true;
            _hook.Stop();
            _tray.Visible = false;
            _tray.Dispose();
            _overlay.Dispose();
            _invoker.Dispose();
            try
            {
                using (NamedPipeClientStream wake = new NamedPipeClientStream(".", PipeName, PipeDirection.Out))
                {
                    wake.Connect(50);
                }
            }
            catch { }
            ExitThread();
        }
    }
}
