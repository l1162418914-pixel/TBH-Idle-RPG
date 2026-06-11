using System;
using System.Runtime.InteropServices;
using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Platform
{
    /// <summary>
    /// 桌面穿透窗下 Unity Input 滚轮不可靠；用 WH_MOUSE_LL 捕获 WM_MOUSEWHEEL。
    /// </summary>
    public static class WinMouseWheelHook
    {
        const int WhMouseLl = 14;
        const int WmMouseWheel = 0x020A;
        const float WheelDelta = 120f;

        delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        struct Point
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Msllhookstruct
        {
            public Point Pt;
            public int MouseData;
            public int Flags;
            public int Time;
            public IntPtr DwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        static extern IntPtr GetModuleHandle(string lpModuleName);

        static LowLevelMouseProc _proc;
        static IntPtr _hook = IntPtr.Zero;
        static float _accum;
        static bool _installed;

        public static void EnsureInstalled()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (_installed || !ShellPlatform.UseNativeDesktopShell)
                return;

            _proc = HookCallback;
            _hook = SetWindowsHookEx(WhMouseLl, _proc, GetModuleHandle(null), 0);
            if (_hook == IntPtr.Zero)
            {
                CqStandaloneDiag.Write("[WinMouseWheel] hook install failed");
                return;
            }

            _installed = true;
            Application.quitting += Shutdown;
            CqStandaloneDiag.Write("[WinMouseWheel] hook installed");
#endif
        }

        public static void Shutdown()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (_hook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hook);
                _hook = IntPtr.Zero;
            }

            _installed = false;
            _accum = 0f;
#endif
        }

        public static float ConsumeAccumulatedDelta()
        {
            var delta = _accum;
            _accum = 0f;
            return delta;
        }

        static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)WmMouseWheel)
            {
                var hook = Marshal.PtrToStructure<Msllhookstruct>(lParam);
                var raw = (short)((hook.MouseData >> 16) & 0xffff);
                _accum += raw / WheelDelta;
            }

            return CallNextHookEx(_hook, nCode, wParam, lParam);
        }
    }
}
