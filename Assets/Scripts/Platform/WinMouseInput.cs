using System.Runtime.InteropServices;
using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Platform
{
    /// <summary>桌面穿透模式下 Unity Input 鼠标键不可靠，改用 Win32。</summary>
    public static class WinMouseInput
    {
        const int VkLButton = 0x01;
        const int VkRButton = 0x02;

        [StructLayout(LayoutKind.Sequential)]
        struct Point
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        static extern bool GetCursorPos(out Point lpPoint);

        [DllImport("user32.dll")]
        static extern bool ScreenToClient(System.IntPtr hWnd, ref Point lpPoint);

        static bool _prevHeld;
        static bool _prevRightHeld;
        static bool _downEdge;
        static bool _upEdge;
        static bool _rightDownEdge;
        static float _scrollDeltaY;

        public static float ScrollDeltaY => _scrollDeltaY;

        public static bool UseWin32 =>
#if UNITY_STANDALONE_WIN
            ShellPlatform.UseNativeDesktopShell;
#else
            false;
#endif

        /// <summary>每帧初调用一次，刷新 Down/Up 边沿。</summary>
        public static void PollEdges()
        {
            var held = IsLeftHeldRaw();
            _downEdge = held && !_prevHeld;
            _upEdge = !held && _prevHeld;
            _prevHeld = held;

            var rightHeld = IsRightHeldRaw();
            _rightDownEdge = rightHeld && !_prevRightHeld;
            _prevRightHeld = rightHeld;
        }

        public static void PollWheel()
        {
            _scrollDeltaY = 0f;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (UseWin32)
            {
                WinMouseWheelHook.EnsureInstalled();
                _scrollDeltaY = WinMouseWheelHook.ConsumeAccumulatedDelta();
                if (Mathf.Abs(_scrollDeltaY) > 0.001f)
                    return;
            }
#endif

            _scrollDeltaY = Input.mouseScrollDelta.y;
            if (Mathf.Abs(_scrollDeltaY) > 0.001f)
                return;
            var axis = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(axis) > 0.001f)
                _scrollDeltaY = axis;
        }

        public static bool LeftDown => _downEdge;
        public static bool LeftUp => _upEdge;
        public static bool RightDown => _rightDownEdge;

        public static Vector2 ClientPosition
        {
            get
            {
                if (UseWin32)
                {
                    var hwnd = WinNativeWindow.ResolveGameHwnd();
                    if (hwnd != System.IntPtr.Zero &&
                        GetCursorPos(out var pt) &&
                        ScreenToClient(hwnd, ref pt))
                        return new Vector2(pt.X, pt.Y);
                }

                return WinClientArea.UnityScreenToClient(Input.mousePosition);
            }
        }

        public static Vector2 ScreenPosition
        {
            get
            {
                var client = ClientPosition;
                return ShellUiUtil.ClientToUnityScreen(client);
            }
        }

        public static bool IsLeftHeld() => IsLeftHeldRaw();

        static bool IsLeftHeldRaw()
        {
            if (UseWin32)
                return (GetAsyncKeyState(VkLButton) & 0x8000) != 0;
            return Input.GetMouseButton(0);
        }

        static bool IsRightHeldRaw()
        {
            if (UseWin32)
                return (GetAsyncKeyState(VkRButton) & 0x8000) != 0;
            return Input.GetMouseButton(1);
        }
    }
}
