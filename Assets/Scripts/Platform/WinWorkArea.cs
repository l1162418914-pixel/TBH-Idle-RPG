using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace TBH.CQ.Platform
{
    /// <summary>
    /// Win32 工作区（排除任务栏），对标 Godot DisplayServer.screen_get_usable_rect(screen)。
    /// </summary>
    public static class WinWorkArea
    {
        const uint SpiGetWorkArea = 0x0030;
        const uint MonitorDefaultToNearest = 2;
        const uint SwpFramechanged = 0x0020;
        const uint SwpShowwindow = 0x0040;

        [StructLayout(LayoutKind.Sequential)]
        struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        struct MonitorInfo
        {
            public int cbSize;
            public NativeRect rcMonitor;
            public NativeRect rcWork;
            public uint dwFlags;
        }

        [DllImport("user32.dll")]
        static extern bool SystemParametersInfo(uint uiAction, uint uiParam, ref NativeRect pvParam, uint fWinIni);

        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfo lpmi);

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(
            IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

        static readonly IntPtr HwndTopmost = new(-1);

        static RectInt ToRect(NativeRect r) =>
            new(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);

        /// <summary>主显示器工作区（SPI_GETWORKAREA）。</summary>
        public static bool TryGetPrimary(out RectInt area)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            var native = new NativeRect();
            if (SystemParametersInfo(SpiGetWorkArea, 0, ref native, 0))
            {
                area = ToRect(native);
                return area.width > 0 && area.height > 0;
            }
#endif
            area = default;
            return false;
        }

        /// <summary>窗口所在显示器的工作区（对标 Godot win.current_screen + screen_get_usable_rect）。</summary>
        public static bool TryGetForWindow(IntPtr hwnd, out RectInt area)
        {
            area = default;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (hwnd == IntPtr.Zero)
                return false;

            var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
            if (monitor == IntPtr.Zero)
                return false;

            var info = new MonitorInfo { cbSize = Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfo(monitor, ref info))
                return false;

            area = ToRect(info.rcWork);
            return area.width > 0 && area.height > 0;
#else
            return false;
#endif
        }

        /// <summary>优先窗口所在屏，否则主屏。</summary>
        public static bool TryGetUsable(out RectInt area, IntPtr hwnd = default)
        {
            if (hwnd != IntPtr.Zero && TryGetForWindow(hwnd, out area))
                return true;
            if (hwnd == IntPtr.Zero)
            {
                hwnd = WinNativeWindow.ResolveGameHwnd();
                if (hwnd != IntPtr.Zero && TryGetForWindow(hwnd, out area))
                    return true;
            }
            return TryGetPrimary(out area);
        }

        /// <summary>
        /// 无边框窗口化 + 贴齐工作区（Godot _apply_shell_window：MODE_WINDOWED + size/position）。
        /// </summary>
        public static bool TryFitGameWindow(bool alwaysOnTop = true)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            var hwnd = WinNativeWindow.ResolveGameHwnd();
            if (hwnd == IntPtr.Zero)
                return false;

            if (!TryGetUsable(out var area, hwnd))
                return false;

            // Unity 默认可能以 FullScreenWindow 启动，需强制 Windowed 才尊重 SetWindowPos
            if (Screen.fullScreenMode != FullScreenMode.Windowed)
                Screen.fullScreenMode = FullScreenMode.Windowed;

            SetWindowPos(
                hwnd,
                alwaysOnTop ? HwndTopmost : IntPtr.Zero,
                area.x,
                area.y,
                area.width,
                area.height,
                SwpFramechanged | SwpShowwindow);
            return true;
#else
            return false;
#endif
        }
    }
}
