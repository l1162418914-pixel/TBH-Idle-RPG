using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace TBH.CQ.Platform
{
    /// <summary>Windows DWM 透明合成（Unity 透明 overlay 必需）。</summary>
    public static class WinDwm
    {
        const int DwmwaTransitionForcedDisabled = 3;

        [StructLayout(LayoutKind.Sequential)]
        struct Margins
        {
            public int cxLeftWidth;
            public int cxRightWidth;
            public int cyTopHeight;
            public int cyBottomHeight;
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("dwmapi.dll")]
        static extern int DwmIsCompositionEnabled(out bool enabled);

        public static bool TryExtendFrameIntoClientArea(IntPtr hwnd)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (hwnd == IntPtr.Zero)
                return false;

            if (DwmIsCompositionEnabled(out var enabled) != 0 || !enabled)
                return false;

            var margins = new Margins
            {
                cxLeftWidth = -1,
                cxRightWidth = -1,
                cyTopHeight = -1,
                cyBottomHeight = -1
            };
            if (DwmExtendFrameIntoClientArea(hwnd, ref margins) != 0)
                return false;

            var disable = 1;
            DwmSetWindowAttribute(hwnd, DwmwaTransitionForcedDisabled, ref disable, sizeof(int));
            return true;
#else
            return false;
#endif
        }
    }
}
