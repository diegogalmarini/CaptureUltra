using System;
using System.Diagnostics;
using System.Reflection;
using Microsoft.Win32;

namespace CapturUltra
{
    public static class StartupManager
    {
        public const string RunSubKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string RunValueName = "CaptureUltra";

        public static string GetLaunchCommand()
        {
            string exePath = Assembly.GetExecutingAssembly().Location;
            return string.Format("\"{0}\" --minimized", exePath);
        }

        public static bool IsStartupEnabled(string subkey, string valueName)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subkey, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(valueName);
                    return val != null && val.ToString().Trim().Length > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool IsStartupEnabled()
        {
            return IsStartupEnabled(RunSubKey, RunValueName);
        }

        public static string GetStartupCommand(string subkey, string valueName)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subkey, false))
                {
                    if (key == null) return null;
                    object val = key.GetValue(valueName);
                    return val != null ? val.ToString() : null;
                }
            }
            catch
            {
                return null;
            }
        }

        public static void SetStartupEnabled(bool enabled, string command, string subkey, string valueName)
        {
            if (enabled)
            {
                string cmd = string.IsNullOrEmpty(command) ? GetLaunchCommand() : command;
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(subkey))
                {
                    if (key != null)
                    {
                        key.SetValue(valueName, cmd, RegistryValueKind.String);
                    }
                }
            }
            else
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subkey, true))
                {
                    if (key != null)
                    {
                        key.DeleteValue(valueName, false);
                    }
                }
            }
        }

        public static void SetStartupEnabled(bool enabled)
        {
            SetStartupEnabled(enabled, null, RunSubKey, RunValueName);
        }

        public static bool IsLightshotRunning()
        {
            try
            {
                Process[] procs = Process.GetProcessesByName("Lightshot");
                return procs != null && procs.Length > 0;
            }
            catch
            {
                return false;
            }
        }
    }
}
