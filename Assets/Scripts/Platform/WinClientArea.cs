using System;
using System.Runtime.InteropServices;
using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Platform
{
    /// <summary>
    /// Win32 客户区尺寸（与 GetCursorPos/ScreenToClient 同一坐标系）。
    /// Unity Screen.width/height 在 DPI/边框下可能与客户区不一致，穿透 block 须对齐客户区。
    /// </summary>
    public static class WinClientArea
    {
        [StructLayout(LayoutKind.Sequential)]
        struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        static extern bool GetClientRect(IntPtr hWnd, out NativeRect lpRect);

        static int _width;
        static int _height;
        static int _lastRefreshFrame = -1;

        public static int Width
        {
            get
            {
                RefreshIfNeeded();
                return _width > 0 ? _width : Screen.width;
            }
        }

        public static int Height
        {
            get
            {
                RefreshIfNeeded();
                return _height > 0 ? _height : Screen.height;
            }
        }

        public static float ScaleFromUnityX =>
            Screen.width > 0 ? Width / (float)Screen.width : 1f;

        public static float ScaleFromUnityY =>
            Screen.height > 0 ? Height / (float)Screen.height : 1f;

        public static void RefreshIfNeeded()
        {
            var frame = Time.frameCount;
            if (_lastRefreshFrame == frame)
                return;
            _lastRefreshFrame = frame;
            RefreshNow();
        }

        public static void RefreshNow()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (ShellPlatform.UseNativeDesktopShell)
            {
                var hwnd = WinNativeWindow.ResolveGameHwnd();
                if (hwnd != IntPtr.Zero && GetClientRect(hwnd, out var r))
                {
                    _width = Math.Max(0, r.Right - r.Left);
                    _height = Math.Max(0, r.Bottom - r.Top);
                    return;
                }
            }
#endif
            _width = Screen.width;
            _height = Screen.height;
        }

        public static Vector2 UnityScreenToClient(Vector2 unityScreen)
        {
            RefreshIfNeeded();
            return new Vector2(
                unityScreen.x * ScaleFromUnityX,
                (Screen.height - unityScreen.y) * ScaleFromUnityY);
        }

        public static Vector2 ClientToUnityScreen(Vector2 client)
        {
            RefreshIfNeeded();
            var sx = ScaleFromUnityX > 0.0001f ? 1f / ScaleFromUnityX : 1f;
            var sy = ScaleFromUnityY > 0.0001f ? 1f / ScaleFromUnityY : 1f;
            return new Vector2(client.x * sx, Screen.height - client.y * sy);
        }
    }
}
