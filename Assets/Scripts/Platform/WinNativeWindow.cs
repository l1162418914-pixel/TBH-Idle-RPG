using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using UnityEngine;

namespace TBH.CQ.Platform
{
    /// <summary>查找 Unity 游戏主窗口 HWND（MainWindowHandle 有时为 0）。</summary>
    public static class WinNativeWindow
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        public static IntPtr ResolveGameHwnd()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            var hwnd = Process.GetCurrentProcess().MainWindowHandle;
            if (hwnd != IntPtr.Zero)
                return hwnd;

            var product = Application.productName;
            if (!string.IsNullOrEmpty(product))
            {
                hwnd = FindWindow(null, product);
                if (hwnd != IntPtr.Zero)
                    return hwnd;
            }

            hwnd = FindWindow(null, "TBH_CQ");
            if (hwnd != IntPtr.Zero)
                return hwnd;

            hwnd = FindWindow("UnityWndClass", null);
            return hwnd;
#else
            return IntPtr.Zero;
#endif
        }
    }
}
