using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace Sesle
{
    internal enum MouseInputKind
    {
        None,
        WheelUp,
        WheelDown,
        MiddleClick,
        XButton1,
        XButton2
    }

    internal class GlobalMouseEventArgs
    {
        public MouseInputKind Kind { get; set; }
        public bool Ctrl { get; set; }
        public bool Alt { get; set; }
        public bool Shift { get; set; }
        public bool IsOverTrayIcon { get; set; }
        public bool Handled { get; set; }
    }

    /// <summary>
    /// Ultra-lightweight WH_MOUSE_LL hook that handles:
    /// 1) Mouse wheel over the Monitarus taskbar tray icon (Brightness, or Ctrl+Wheel for Color Temperature)
    /// 2) Custom mouse-based global hotkeys (e.g., Ctrl+Scroll Up, Alt+Scroll Down, Mouse4/5)
    /// Returns immediately on WM_MOUSEMOVE with zero allocations so pointer movement never lags.
    /// </summary>
    internal class GlobalMouseHook : IDisposable
    {
        private readonly NativeMethods.LowLevelMouseProc _hookProc;
        private IntPtr _hookId = IntPtr.Zero;
        private Forms.NotifyIcon _trayIcon;
        private IntPtr _trayHwnd = IntPtr.Zero;
        private uint _trayUid = 0;
        private NativeMethods.RECT _cachedTrayRect;
        private bool _hasCachedTrayRect;
        private DateTime _lastTrayHoverUtc = DateTime.MinValue;
        private System.Drawing.Point _lastTrayHoverPt;

        public Func<GlobalMouseEventArgs, bool> MouseInputHandler;

        public GlobalMouseHook()
        {
            _hookProc = HookCallback;
        }

        public void AttachTrayIcon(Forms.NotifyIcon trayIcon)
        {
            _trayIcon = trayIcon;
            if (_trayIcon != null)
            {
                _trayIcon.MouseMove += delegate
                {
                    _lastTrayHoverUtc = DateTime.UtcNow;
                    try { _lastTrayHoverPt = Forms.Cursor.Position; } catch { }
                    RefreshTrayRect();
                };
            }
            ResolveTrayIdentifier();
            RefreshTrayRect();
        }

        public void RefreshTrayRect()
        {
            if (_trayIcon == null || !_trayIcon.Visible)
            {
                _hasCachedTrayRect = false;
                return;
            }
            if (_trayHwnd == IntPtr.Zero) ResolveTrayIdentifier();
            if (_trayHwnd == IntPtr.Zero)
            {
                _hasCachedTrayRect = false;
                return;
            }

            try
            {
                NativeMethods.NOTIFYICONIDENTIFIER id = new NativeMethods.NOTIFYICONIDENTIFIER();
                id.cbSize = (uint)Marshal.SizeOf(typeof(NativeMethods.NOTIFYICONIDENTIFIER));
                id.hWnd = _trayHwnd;
                id.uID = _trayUid;
                id.guidItem = Guid.Empty;

                NativeMethods.RECT rect;
                int hr = NativeMethods.Shell_NotifyIconGetRect(ref id, out rect);
                if (hr != 0)
                {
                    ResolveTrayIdentifier();
                    id.hWnd = _trayHwnd;
                    id.uID = _trayUid;
                    hr = NativeMethods.Shell_NotifyIconGetRect(ref id, out rect);
                }
                if (hr == 0 && rect.Width > 0 && rect.Height > 0)
                {
                    _cachedTrayRect = rect;
                    _hasCachedTrayRect = true;
                    return;
                }
            }
            catch { }
            _hasCachedTrayRect = false;
        }

        public void RestartHook()
        {
            if (_hookId != IntPtr.Zero)
            {
                try { NativeMethods.UnhookWindowsHookEx(_hookId); } catch { }
                _hookId = IntPtr.Zero;
            }
            ResolveTrayIdentifier();
            RefreshTrayRect();
            Start();
        }

        public void Start()
        {
            if (_hookId != IntPtr.Zero) return;
            try
            {
                using (Process curProcess = Process.GetCurrentProcess())
                using (ProcessModule curModule = curProcess.MainModule)
                {
                    IntPtr hMod = NativeMethods.GetModuleHandle(curModule != null ? curModule.ModuleName : null);
                    _hookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _hookProc, hMod, 0);
                }
            }
            catch
            {
                _hookId = IntPtr.Zero;
            }
        }

        private void ResolveTrayIdentifier()
        {
            _trayHwnd = IntPtr.Zero;
            _trayUid = 0;
            if (_trayIcon == null) return;
            try
            {
                Type t = typeof(Forms.NotifyIcon);
                FieldInfo winField = t.GetField("window", BindingFlags.NonPublic | BindingFlags.Instance);
                FieldInfo idField = t.GetField("id", BindingFlags.NonPublic | BindingFlags.Instance);
                if (winField != null)
                {
                    Forms.NativeWindow nw = winField.GetValue(_trayIcon) as Forms.NativeWindow;
                    if (nw != null) _trayHwnd = nw.Handle;
                }
                if (idField != null)
                {
                    object val = idField.GetValue(_trayIcon);
                    if (val != null) _trayUid = unchecked((uint)Convert.ToInt32(val));
                }
            }
            catch { }
        }

        private bool IsPointOverTrayIcon(NativeMethods.POINT pt)
        {
            if (_trayIcon == null || !_trayIcon.Visible) return false;

            // Pure in-memory check (never block WH_MOUSE_LL with cross-process Shell_NotifyIconGetRect!)
            if (_hasCachedTrayRect)
            {
                NativeMethods.RECT rect = _cachedTrayRect;
                return pt.x >= rect.Left &&
                       pt.x < rect.Right &&
                       pt.y >= rect.Top &&
                       pt.y < rect.Bottom;
            }

            // Tight fallback only if Shell_NotifyIconGetRect failed
            if ((DateTime.UtcNow - _lastTrayHoverUtc).TotalMilliseconds <= 450)
            {
                if (Math.Abs(pt.x - _lastTrayHoverPt.X) <= 10 &&
                    Math.Abs(pt.y - _lastTrayHoverPt.Y) <= 10)
                {
                    return true;
                }
            }
            return false;
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == NativeMethods.WM_MOUSEWHEEL ||
                    msg == NativeMethods.WM_MBUTTONDOWN ||
                    msg == NativeMethods.WM_XBUTTONDOWN)
                {
                    Func<GlobalMouseEventArgs, bool> handler = MouseInputHandler;
                    if (handler != null)
                    {
                        NativeMethods.MSLLHOOKSTRUCT info = (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));
                        MouseInputKind kind = MouseInputKind.None;

                        if (msg == NativeMethods.WM_MOUSEWHEEL)
                        {
                            short delta = unchecked((short)((info.mouseData >> 16) & 0xFFFF));
                            if (delta > 0) kind = MouseInputKind.WheelUp;
                            else if (delta < 0) kind = MouseInputKind.WheelDown;
                        }
                        else if (msg == NativeMethods.WM_MBUTTONDOWN)
                        {
                            kind = MouseInputKind.MiddleClick;
                        }
                        else if (msg == NativeMethods.WM_XBUTTONDOWN)
                        {
                            ushort xbtn = (ushort)((info.mouseData >> 16) & 0xFFFF);
                            if (xbtn == 1) kind = MouseInputKind.XButton1;
                            else if (xbtn == 2) kind = MouseInputKind.XButton2;
                        }

                        if (kind != MouseInputKind.None)
                        {
                            bool ctrl = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_CONTROL) & 0x8000) != 0;
                            bool alt = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_MENU) & 0x8000) != 0;
                            bool shift = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_SHIFT) & 0x8000) != 0;
                            bool overTray = (kind == MouseInputKind.WheelUp || kind == MouseInputKind.WheelDown) && IsPointOverTrayIcon(info.pt);

                            GlobalMouseEventArgs args = new GlobalMouseEventArgs
                            {
                                Kind = kind,
                                Ctrl = ctrl,
                                Alt = alt,
                                Shift = shift,
                                IsOverTrayIcon = overTray,
                                Handled = false
                            };

                            if (handler(args) || args.Handled)
                            {
                                return (IntPtr)1;
                            }
                        }
                    }
                }
            }
            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            if (_hookId != IntPtr.Zero)
            {
                try { NativeMethods.UnhookWindowsHookEx(_hookId); } catch { }
                _hookId = IntPtr.Zero;
            }
        }
    }
}

