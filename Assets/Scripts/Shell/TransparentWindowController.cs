using System;
using System.Collections;
using System.Runtime.InteropServices;
using TBH.CQ.Platform;
using UnityEngine;

namespace TBH.CQ.Shell
{
    /// <summary>无边框全屏透明窗：对标 Godot main.gd _apply_window_transparency / _apply_shell_window。</summary>
    [RequireComponent(typeof(ShellBootstrap))]
    public sealed class TransparentWindowController : MonoBehaviour
    {
        const int GwlStyle = -16;
        const int WsCaption = 0x00C00000;
        const int WsThickframe = 0x00040000;
        const int WsMinimize = 0x20000000;
        const int WsMaximize = 0x01000000;
        const int WsSysmenu = 0x00080000;

        const int GwlExStyle = -20;
        const int WsExLayered = 0x00080000;
        const int WsExTopmost = 0x00000008;

        const int SwShow = 5;

        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(
            IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

        const uint SwpNomove = 0x0002;
        const uint SwpNosize = 0x0001;
        const uint SwpNozorder = 0x0004;
        const uint SwpFramechanged = 0x0020;
        const uint LwaAlpha = 0x00000002;
        const uint LwaColorKey = 0x00000001;
        static readonly IntPtr HwndTopmost = new(-1);

        [SerializeField] bool alwaysOnTop = true;
        [SerializeField] bool hideUntilReady = false;

        bool _applied;

        void Start()
        {
            if (!ShellPlatform.UseNativeDesktopShell)
            {
                if (Camera.main != null)
                {
                    Camera.main.clearFlags = CameraClearFlags.SolidColor;
                    Camera.main.backgroundColor = new Color(0.12f, 0.14f, 0.16f, 1f);
                }
                Debug.Log("[TransparentWindow] Editor preview — native Win32 shell disabled.");
                return;
            }

            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;

            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = new Color(0f, 0f, 0f, 0f);
            }

            if (hideUntilReady)
                TryHideWindow();

            Debug.Log("[TransparentWindow] waiting for hwnd...");
            StartCoroutine(ApplyWhenReady());
        }

        System.Collections.IEnumerator ApplyWhenReady()
        {
            for (var i = 0; i < 60; i++)
            {
                yield return null;
                if (TryApplyWindowChrome())
                    break;
            }

            TryShowWindow();
            if (!_applied)
                Debug.LogWarning("[TransparentWindow] hwnd not ready — 若全黑请用 ①运行游戏(安全模式).cmd");
        }

        bool TryApplyWindowChrome()
        {
#if !UNITY_STANDALONE_WIN && !UNITY_EDITOR_WIN
            return true;
#else
            if (_applied)
                return true;

            var hwnd = WinNativeWindow.ResolveGameHwnd();
            if (hwnd == IntPtr.Zero)
                return false;

            var style = GetWindowLong(hwnd, GwlStyle);
            style &= ~(WsCaption | WsThickframe | WsMinimize | WsMaximize | WsSysmenu);
            SetWindowLong(hwnd, GwlStyle, style);

            var ex = GetWindowLong(hwnd, GwlExStyle);
            ex |= WsExLayered;
            if (alwaysOnTop)
                ex |= WsExTopmost;
            SetWindowLong(hwnd, GwlExStyle, ex);

            var dwmOk = WinDwm.TryExtendFrameIntoClientArea(hwnd);
            // DWM 成功时用 per-pixel alpha；否则用纯黑 color-key 让上方未绘制区域透明
            if (dwmOk)
                SetLayeredWindowAttributes(hwnd, 0, 255, LwaAlpha);
            else
                SetLayeredWindowAttributes(hwnd, 0x00000000, 0, LwaColorKey);

            var rect = ShellUiUtil.UsableScreenRect();
            SetWindowPos(hwnd, alwaysOnTop ? HwndTopmost : IntPtr.Zero,
                rect.x, rect.y, rect.width, rect.height,
                SwpFramechanged);

            _applied = true;
            CqStandaloneDiag.Write(
                $"[TransparentWindow] {rect.width}x{rect.height} @ ({rect.x},{rect.y}) dwm={dwmOk}");
            return true;
#endif
        }

        void TryHideWindow()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            var hwnd = WinNativeWindow.ResolveGameHwnd();
            if (hwnd != IntPtr.Zero)
                ShowWindow(hwnd, 0);
#endif
        }

        void TryShowWindow()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            var hwnd = WinNativeWindow.ResolveGameHwnd();
            if (hwnd != IntPtr.Zero)
                ShowWindow(hwnd, SwShow);
#endif
        }
    }
}
