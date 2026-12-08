using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace CapturUltra
{
    public sealed class HotkeySpec
    {
        public string Canonical { get; private set; }
        public int Vk { get; private set; }
        public bool Ctrl { get; private set; }
        public bool Alt { get; private set; }
        public bool Shift { get; private set; }
        public bool Win { get; private set; }

        public HotkeySpec(string canonical, int vk, bool ctrl, bool alt, bool shift, bool win)
        {
            Canonical = canonical;
            Vk = vk;
            Ctrl = ctrl;
            Alt = alt;
            Shift = shift;
            Win = win;
        }

        public string Display()
        {
            return HotkeyParser.FormatDisplay(Canonical);
        }
    }

    public static class HotkeyParser
    {
        public const int VK_SHIFT = 0x10;
        public const int VK_CONTROL = 0x11;
        public const int VK_MENU = 0x12;
        public const int VK_LWIN = 0x5B;
        public const int VK_RWIN = 0x5C;
        public const int VK_SNAPSHOT = 0x2C;

        private static readonly Dictionary<string, int> NameToVk = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> DisplayMap = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<int, string> VkToName = new Dictionary<int, string>();

        static HotkeyParser()
        {
            RegisterKey("PrintScreen", VK_SNAPSHOT);
            RegisterKey("Insert", 0x2D);
            RegisterKey("Delete", 0x2E);
            RegisterKey("Home", 0x24);
            RegisterKey("End", 0x23);
            RegisterKey("PageUp", 0x21);
            RegisterKey("PageDown", 0x22);
            RegisterKey("Space", 0x20);
            RegisterKey("Tab", 0x09);
            RegisterKey("Pause", 0x13);
            RegisterKey("ScrollLock", 0x91);
            RegisterKey("Up", 0x26);
            RegisterKey("Down", 0x28);
            RegisterKey("Left", 0x25);
            RegisterKey("Right", 0x27);

            for (int i = 0; i < 26; i++)
            {
                char ch = (char)('A' + i);
                RegisterKey(ch.ToString(), (int)ch);
            }
            for (int i = 0; i < 10; i++)
            {
                char d = (char)('0' + i);
                RegisterKey(d.ToString(), (int)d);
            }
            for (int f = 1; f <= 24; f++)
            {
                RegisterKey("F" + f.ToString(), 0x6F + f);
            }

            Aliases["prtsc"] = "PrintScreen";
            Aliases["prtscr"] = "PrintScreen";
            Aliases["print"] = "PrintScreen";
            Aliases["printscreen"] = "PrintScreen";
            Aliases["imppant"] = "PrintScreen";
            Aliases["imp pant"] = "PrintScreen";
            Aliases["imprpant"] = "PrintScreen";
            Aliases["snapshot"] = "PrintScreen";
            Aliases["ins"] = "Insert";
            Aliases["del"] = "Delete";
            Aliases["supr"] = "Delete";
            Aliases["pgup"] = "PageUp";
            Aliases["pgdn"] = "PageDown";
            Aliases["ctrl"] = "Ctrl";
            Aliases["control"] = "Ctrl";
            Aliases["alt"] = "Alt";
            Aliases["shift"] = "Shift";
            Aliases["mayus"] = "Shift";
            Aliases["win"] = "Win";
            Aliases["super"] = "Win";
            Aliases["meta"] = "Win";

            DisplayMap["PrintScreen"] = "Imp Pant";
            DisplayMap["Insert"] = "Insert";
            DisplayMap["Delete"] = "Supr";
            DisplayMap["Space"] = "Espacio";
            DisplayMap["PageUp"] = "Re Pág";
            DisplayMap["PageDown"] = "Av Pág";
            DisplayMap["Home"] = "Inicio";
            DisplayMap["End"] = "Fin";
        }

        private static void RegisterKey(string name, int vk)
        {
            NameToVk[name] = vk;
            if (!VkToName.ContainsKey(vk))
            {
                VkToName[vk] = name;
            }
        }

        public static bool IsModifierVk(int vk)
        {
            return vk == VK_SHIFT || vk == 0xA0 || vk == 0xA1
                || vk == VK_CONTROL || vk == 0xA2 || vk == 0xA3
                || vk == VK_MENU || vk == 0xA4 || vk == 0xA5
                || vk == VK_LWIN || vk == VK_RWIN;
        }

        private static string NormalizeToken(string token)
        {
            string trimmed = token.Trim();
            if (trimmed.Length == 0) return "";
            string aliased;
            if (Aliases.TryGetValue(trimmed, out aliased))
            {
                return aliased;
            }
            foreach (string key in NameToVk.Keys)
            {
                if (string.Equals(key, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return key;
                }
            }
            return trimmed;
        }

        public static HotkeySpec Parse(string spec)
        {
            if (string.IsNullOrEmpty(spec) || spec.Trim().Length == 0)
            {
                return null;
            }

            string compact = spec.Replace(" ", "");
            string[] parts = compact.Split(new char[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return null;

            string lowSpec = spec.Trim();
            if (parts.Length == 1 && Aliases.ContainsKey(lowSpec))
            {
                parts = new string[] { lowSpec };
            }

            bool ctrl = false;
            bool alt = false;
            bool shift = false;
            bool win = false;
            string mainKey = null;

            for (int i = 0; i < parts.Length; i++)
            {
                string norm = NormalizeToken(parts[i]);
                if (norm == "Ctrl") ctrl = true;
                else if (norm == "Alt") alt = true;
                else if (norm == "Shift") shift = true;
                else if (norm == "Win") win = true;
                else if (NameToVk.ContainsKey(norm))
                {
                    if (mainKey != null) return null;
                    mainKey = norm;
                }
                else
                {
                    return null;
                }
            }

            if (mainKey == null) return null;

            List<string> canonical = new List<string>();
            if (ctrl) canonical.Add("Ctrl");
            if (alt) canonical.Add("Alt");
            if (shift) canonical.Add("Shift");
            if (win) canonical.Add("Win");
            canonical.Add(mainKey);

            return new HotkeySpec(string.Join("+", canonical.ToArray()), NameToVk[mainKey], ctrl, alt, shift, win);
        }

        public static string FormatDisplay(string spec)
        {
            HotkeySpec parsed = Parse(spec);
            if (parsed == null) return I18n.T("key_unassigned");
            string[] tokens = parsed.Canonical.Split('+');
            for (int i = 0; i < tokens.Length; i++)
            {
                string tok = tokens[i];
                if (tok == "PrintScreen") tokens[i] = I18n.T("key_printscreen");
                else if (tok == "Delete") tokens[i] = I18n.T("key_delete");
                else if (tok == "Space") tokens[i] = I18n.T("key_space");
                else if (tok == "PageUp") tokens[i] = I18n.T("key_pageup");
                else if (tok == "PageDown") tokens[i] = I18n.T("key_pagedown");
                else if (tok == "Home") tokens[i] = I18n.T("key_home");
                else if (tok == "End") tokens[i] = I18n.T("key_end");
                else
                {
                    string pretty;
                    if (DisplayMap.TryGetValue(tok, out pretty))
                    {
                        tokens[i] = pretty;
                    }
                }
            }
            return string.Join(" + ", tokens);
        }

        public static string FromKeyEventArgs(KeyEventArgs e)
        {
            Keys keyCode = e.KeyCode;
            if (keyCode == Keys.ControlKey || keyCode == Keys.LControlKey || keyCode == Keys.RControlKey
                || keyCode == Keys.ShiftKey || keyCode == Keys.LShiftKey || keyCode == Keys.RShiftKey
                || keyCode == Keys.Menu || keyCode == Keys.LMenu || keyCode == Keys.RMenu
                || keyCode == Keys.LWin || keyCode == Keys.RWin || keyCode == Keys.Escape)
            {
                return null;
            }

            int vk = (int)keyCode;
            string name;
            if (!VkToName.TryGetValue(vk, out name))
            {
                return null;
            }

            List<string> parts = new List<string>();
            if (e.Control) parts.Add("Ctrl");
            if (e.Alt) parts.Add("Alt");
            if (e.Shift) parts.Add("Shift");
            parts.Add(name);

            HotkeySpec parsed = Parse(string.Join("+", parts.ToArray()));
            return parsed != null ? parsed.Canonical : null;
        }
    }

    public sealed class GlobalHotkeyHook : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private const int WM_QUIT = 0x0012;
        private const int WM_HOTKEY = 0x0312;

        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint MOD_WIN = 0x0008;
        private const uint MOD_NOREPEAT = 0x4000;

        private sealed class HotkeyMessageWindow : NativeWindow, IDisposable
        {
            private readonly GlobalHotkeyHook _owner;

            public HotkeyMessageWindow(GlobalHotkeyHook owner)
            {
                _owner = owner;
                CreateHandle(new CreateParams());
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_HOTKEY)
                {
                    _owner.OnWmHotkey(m.WParam.ToInt32());
                    return;
                }
                base.WndProc(ref m);
            }

            public void Dispose()
            {
                if (Handle != IntPtr.Zero)
                {
                    DestroyHandle();
                }
            }
        }

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSG
        {
            public IntPtr hwnd;
            public uint message;
            public IntPtr wParam;
            public IntPtr lParam;
            public uint time;
            public int pt_x;
            public int pt_y;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookExW(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern int GetMessageW(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

        [DllImport("user32.dll")]
        private static extern bool TranslateMessage(ref MSG lpMsg);

        [DllImport("user32.dll")]
        private static extern IntPtr DispatchMessageW(ref MSG lpMsg);

        [DllImport("user32.dll")]
        private static extern bool PostThreadMessageW(uint idThread, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandleW(string lpModuleName);

        private readonly object _sync = new object();
        private readonly List<HotkeySpec> _configuredHotkeys = new List<HotkeySpec>();
        private readonly Dictionary<int, HotkeySpec> _registeredWinHotkeys = new Dictionary<int, HotkeySpec>();
        private readonly List<HotkeySpec> _hookFallbackHotkeys = new List<HotkeySpec>();
        private readonly HashSet<int> _consumedVks = new HashSet<int>();
        private readonly HashSet<int> _activeDownVks = new HashSet<int>();
        private readonly ManualResetEventSlim _ready = new ManualResetEventSlim(false);
        private readonly ISynchronizeInvoke _invoker;
        private readonly HotkeyMessageWindow _msgWin;

        private LowLevelKeyboardProc _procDelegate;
        private IntPtr _hookHandle = IntPtr.Zero;
        private Thread _thread;
        private uint _threadId;
        private volatile bool _hookRunning;
        private volatile bool _started;
        private bool _paused;
        private string _statusSummary = "";

        public event Action<string> Triggered;
        public event Action<string> HookError;

        public GlobalHotkeyHook(ISynchronizeInvoke invoker)
        {
            _invoker = invoker;
            _msgWin = new HotkeyMessageWindow(this);
        }

        public bool IsRunning
        {
            get
            {
                lock (_sync)
                {
                    return _registeredWinHotkeys.Count > 0 || (_hookRunning && _hookHandle != IntPtr.Zero);
                }
            }
        }

        public string StatusSummary
        {
            get
            {
                lock (_sync)
                {
                    return _statusSummary;
                }
            }
        }

        private void RunOnUi(Action action)
        {
            if (_invoker != null && _invoker.InvokeRequired)
            {
                _invoker.Invoke(action, null);
            }
            else
            {
                action();
            }
        }

        public void SetHotkeys(IEnumerable<string> specs)
        {
            List<HotkeySpec> parsedList = new List<HotkeySpec>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            if (specs != null)
            {
                foreach (string s in specs)
                {
                    HotkeySpec p = HotkeyParser.Parse(s);
                    if (p != null && seen.Add(p.Canonical))
                    {
                        parsedList.Add(p);
                    }
                }
            }
            lock (_sync)
            {
                _configuredHotkeys.Clear();
                _configuredHotkeys.AddRange(parsedList);
            }
            if (_started)
            {
                RunOnUi(RegisterActiveHotkeys);
            }
        }

        public void SetPaused(bool paused)
        {
            bool changed;
            lock (_sync)
            {
                changed = (_paused != paused);
                _paused = paused;
                if (paused)
                {
                    _activeDownVks.Clear();
                }
            }
            if (_started && changed)
            {
                if (paused) RunOnUi(UnregisterAllWinHotkeys);
                else RunOnUi(RegisterActiveHotkeys);
            }
        }

        private void UnregisterAllWinHotkeys()
        {
            lock (_sync)
            {
                foreach (int id in _registeredWinHotkeys.Keys)
                {
                    UnregisterHotKey(_msgWin.Handle, id);
                }
                _registeredWinHotkeys.Clear();
            }
        }

        private void RegisterActiveHotkeys()
        {
            UnregisterAllWinHotkeys();

            List<HotkeySpec> snapshot;
            bool paused;
            lock (_sync)
            {
                snapshot = new List<HotkeySpec>(_configuredHotkeys);
                paused = _paused;
                _hookFallbackHotkeys.Clear();
            }

            if (paused) return;

            List<string> summaryParts = new List<string>();
            int nextId = 100;
            for (int i = 0; i < snapshot.Count; i++)
            {
                HotkeySpec hk = snapshot[i];
                uint mods = MOD_NOREPEAT;
                if (hk.Alt) mods |= MOD_ALT;
                if (hk.Ctrl) mods |= MOD_CONTROL;
                if (hk.Shift) mods |= MOD_SHIFT;
                if (hk.Win) mods |= MOD_WIN;

                bool ok = RegisterHotKey(_msgWin.Handle, nextId, mods, (uint)hk.Vk);
                if (ok)
                {
                    lock (_sync)
                    {
                        _registeredWinHotkeys[nextId] = hk;
                    }
                    summaryParts.Add(hk.Display() + " (RegisterHotKey)");
                    nextId++;
                }
                else
                {
                    int err = Marshal.GetLastWin32Error();
                    AppLog.Write(string.Format("RegisterHotKey fallo para {0} (err={1}); usando fallback WH_KEYBOARD_LL.", hk.Canonical, err));
                    lock (_sync)
                    {
                        _hookFallbackHotkeys.Add(hk);
                    }
                    summaryParts.Add(hk.Display() + " (Hook LL)");
                }
            }

            lock (_sync)
            {
                _statusSummary = string.Join(", ", summaryParts.ToArray());
            }
            AppLog.Write("Atajos activos: " + _statusSummary);
        }

        private void OnWmHotkey(int id)
        {
            HotkeySpec hk = null;
            bool paused;
            lock (_sync)
            {
                paused = _paused;
                if (!paused)
                {
                    _registeredWinHotkeys.TryGetValue(id, out hk);
                }
            }
            if (hk != null)
            {
                AppLog.Write("WM_HOTKEY disparado: " + hk.Canonical);
                RaiseTriggered(hk.Canonical);
            }
        }

        public bool Start()
        {
            _started = true;
            RunOnUi(RegisterActiveHotkeys);

            if (_thread == null || !_thread.IsAlive)
            {
                _ready.Reset();
                _thread = new Thread(RunLoop);
                _thread.Name = "CapturUltraHotkeyThread";
                _thread.IsBackground = true;
                _thread.Start();
                _ready.Wait(2000);
            }
            return IsRunning;
        }

        public void Stop()
        {
            _started = false;
            try { RunOnUi(UnregisterAllWinHotkeys); } catch { }

            uint tid = _threadId;
            if (tid != 0)
            {
                PostThreadMessageW(tid, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
            }
            if (_thread != null && _thread.IsAlive)
            {
                _thread.Join(2000);
            }
            _thread = null;
            _threadId = 0;
            _hookRunning = false;
        }

        private static bool IsVkPressed(int vk)
        {
            return (GetAsyncKeyState(vk) & 0x8000) != 0;
        }

        private HotkeySpec MatchFallbackHotkey(int vk)
        {
            if (HotkeyParser.IsModifierVk(vk)) return null;
            bool ctrl = IsVkPressed(HotkeyParser.VK_CONTROL);
            bool alt = IsVkPressed(HotkeyParser.VK_MENU);
            bool shift = IsVkPressed(HotkeyParser.VK_SHIFT);
            bool win = IsVkPressed(HotkeyParser.VK_LWIN) || IsVkPressed(HotkeyParser.VK_RWIN);

            lock (_sync)
            {
                if (_paused) return null;
                for (int i = 0; i < _hookFallbackHotkeys.Count; i++)
                {
                    HotkeySpec hk = _hookFallbackHotkeys[i];
                    if (hk.Vk == vk && hk.Ctrl == ctrl && hk.Alt == alt && hk.Shift == shift && hk.Win == win)
                    {
                        return hk;
                    }
                }
            }
            return null;
        }

        private void RaiseTriggered(string canonical)
        {
            Action<string> handler = Triggered;
            if (handler == null) return;
            if (_invoker != null && _invoker.InvokeRequired)
            {
                try
                {
                    _invoker.BeginInvoke(handler, new object[] { canonical });
                }
                catch { }
            }
            else
            {
                handler(canonical);
            }
        }

        private void RaiseError(string message)
        {
            Action<string> handler = HookError;
            if (handler == null) return;
            if (_invoker != null && _invoker.InvokeRequired)
            {
                try
                {
                    _invoker.BeginInvoke(handler, new object[] { message });
                }
                catch { }
            }
            else
            {
                handler(message);
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && lParam != IntPtr.Zero)
            {
                KBDLLHOOKSTRUCT kb = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                int vk = (int)kb.vkCode;
                int msg = wParam.ToInt32();
                if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                {
                    if (_consumedVks.Contains(vk))
                    {
                        return (IntPtr)1;
                    }
                    if (!_activeDownVks.Contains(vk))
                    {
                        HotkeySpec matched = MatchFallbackHotkey(vk);
                        if (matched != null)
                        {
                            _activeDownVks.Add(vk);
                            _consumedVks.Add(vk);
                            AppLog.Write("WH_KEYBOARD_LL disparado: " + matched.Canonical);
                            RaiseTriggered(matched.Canonical);
                            return (IntPtr)1;
                        }
                    }
                }
                else if (msg == WM_KEYUP || msg == WM_SYSKEYUP)
                {
                    _activeDownVks.Remove(vk);
                    if (_consumedVks.Remove(vk))
                    {
                        return (IntPtr)1;
                    }
                }
            }
            return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        private void RunLoop()
        {
            _threadId = GetCurrentThreadId();
            _procDelegate = new LowLevelKeyboardProc(HookCallback);

            IntPtr hMod = IntPtr.Zero;
            try
            {
                using (Process curProcess = Process.GetCurrentProcess())
                using (ProcessModule curModule = curProcess.MainModule)
                {
                    hMod = GetModuleHandleW(curModule.ModuleName);
                }
            }
            catch { }

            _hookHandle = SetWindowsHookExW(WH_KEYBOARD_LL, _procDelegate, hMod, 0);
            if (_hookHandle == IntPtr.Zero)
            {
                int err = Marshal.GetLastWin32Error();
                _hookRunning = false;
                _ready.Set();
                AppLog.Write(string.Format("SetWindowsHookExW fallo (err={0})", err));
                if (!IsRunning)
                {
                    RaiseError(I18n.Tf("err_hotkey_hook", err));
                }
                return;
            }

            _hookRunning = true;
            _ready.Set();

            MSG msg;
            while (GetMessageW(out msg, IntPtr.Zero, 0, 0) > 0)
            {
                TranslateMessage(ref msg);
                DispatchMessageW(ref msg);
            }

            if (_hookHandle != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookHandle);
                _hookHandle = IntPtr.Zero;
            }
            _procDelegate = null;
            _hookRunning = false;
        }

        public void Dispose()
        {
            Stop();
            _msgWin.Dispose();
            _ready.Dispose();
        }
    }
}
