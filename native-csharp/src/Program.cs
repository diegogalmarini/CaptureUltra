using System;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CapturUltra
{
    internal static class Program
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SetCurrentProcessExplicitAppUserModelID(string AppID);

        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Length >= 1 && string.Equals(args[0], "--self-test", StringComparison.OrdinalIgnoreCase))
            {
                string reportPath = args.Length >= 2 ? args[1] : null;
                return SelfTest.Run(reportPath);
            }

            try { SetCurrentProcessExplicitAppUserModelID("CaptureUltra.App"); } catch { }

            string initialAction = "minimized";
            string ipcCmd = "CAPTURE";
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--capture", StringComparison.OrdinalIgnoreCase))
                    {
                        initialAction = "capture";
                        ipcCmd = "CAPTURE";
                    }
                    else if (string.Equals(args[i], "--settings", StringComparison.OrdinalIgnoreCase))
                    {
                        initialAction = "settings";
                        ipcCmd = "SETTINGS";
                    }
                }
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, @"Local\CaptureUltra_Native_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    NotifyRunningInstance(ipcCmd);
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    AppLog.Write("ThreadException: " + e.Exception.ToString());
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                {
                    AppLog.Write("UnhandledException: " + (e.ExceptionObject != null ? e.ExceptionObject.ToString() : "null"));
                };
                try
                {
                    using (TrayController controller = new TrayController(initialAction))
                    {
                        Application.Run(controller);
                    }
                }
                catch (Exception ex)
                {
                    AppLog.Write("Fatal Main: " + ex.ToString());
                    throw;
                }
                return 0;
            }
        }

        private static void NotifyRunningInstance(string cmd)
        {
            try
            {
                using (NamedPipeClientStream client = new NamedPipeClientStream(".", TrayController.PipeName, PipeDirection.Out))
                {
                    client.Connect(300);
                    byte[] data = Encoding.UTF8.GetBytes(cmd);
                    client.Write(data, 0, data.Length);
                    client.Flush();
                }
            }
            catch { }
        }
    }
}
