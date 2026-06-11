using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Platform
{
    /// <summary>
    /// Win32 穿透：对标 Godot WinPassthrough + win_hit_test.dll（WS_EX_TRANSPARENT + GetCursorPos）。
    /// 仅 Windows 独立版 / Windows 编辑器有效。
    /// </summary>
    public sealed class WinPassthrough : MonoBehaviour
    {
        public static WinPassthrough Instance { get; private set; }

        const int GwlExStyle = -20;
        const int WsExTransparent = 0x00000020;

        [StructLayout(LayoutKind.Sequential)]
        struct Point
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(
            IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        static extern bool GetCursorPos(out Point lpPoint);

        [DllImport("user32.dll")]
        static extern bool ScreenToClient(IntPtr hWnd, ref Point lpPoint);

        const uint SwpNomove = 0x0002;
        const uint SwpNosize = 0x0001;
        const uint SwpNozorder = 0x0004;
        const uint SwpNoactivate = 0x0010;
        const uint SwpFramechanged = 0x0020;

        IntPtr _hwnd = IntPtr.Zero;
        float _stageTopY = -1f;
        bool _attached;
        bool _captureAll;
        int _attachRetries;
        bool _lastPass;
        bool _loggedAttach;
        readonly List<RectInt> _blockRects = new();

        public bool IsAttached => _attached && _hwnd != IntPtr.Zero;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null)
                return;
            var go = new GameObject(nameof(WinPassthrough));
            DontDestroyOnLoad(go);
            go.AddComponent<WinPassthrough>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                DetachNative();
                Instance = null;
            }
        }

        void LateUpdate()
        {
            if (!ShellPlatform.UseNativeDesktopShell)
                return;

#if !UNITY_STANDALONE_WIN && !UNITY_EDITOR_WIN
            return;
#else
            WinClientArea.RefreshIfNeeded();

            if (!_attached)
            {
                if (_attachRetries++ < 120)
                    TryAttachNative();
                return;
            }

            if (_captureAll || _stageTopY < 1f)
            {
                SetClickThrough(false);
                return;
            }

            if (WinMouseInput.IsLeftHeld() && TryGetCursorClient(out var holdPt) &&
                PointInBlockRects(holdPt.X, holdPt.Y, _blockRects))
            {
                if (_lastPass)
                {
                    _lastPass = false;
                    SetClickThrough(false);
                }
                return;
            }

            UpdateAutoPassthrough(_stageTopY, _blockRects);
#endif
        }

        /// <param name="stageTopY">城镇舞台顶边 Y（Horizon，自窗口顶向下像素）。舞台内仅 block 区域拦截点击。</param>
        public void ConfigureStripLayout(float stageTopY)
        {
            if (Mathf.Approximately(_stageTopY, stageTopY) && _stageTopY >= 1f)
                return;

            _stageTopY = stageTopY;
            if (!ShellPlatform.UseNativeDesktopShell)
                return;

            if (!_attached)
                _attachRetries = 0;
            TryAttachNative();
            SetClickThrough(false);
            _lastPass = false;

            if (!_loggedAttach)
            {
                _loggedAttach = true;
                CqStandaloneDiag.Write(
                    $"[WinPassthrough] stage_top_y={stageTopY:F0} " +
                    $"client={WinClientArea.Width}x{WinClientArea.Height} unity={Screen.width}x{Screen.height}");
            }
        }

        public void SetCaptureAll(bool captureAll)
        {
            _captureAll = captureAll;
            if (_attached)
                SetClickThrough(!captureAll);
        }

        public void SetBlockRects(IEnumerable<RectInt> rects)
        {
            _blockRects.Clear();
            if (rects == null)
                return;
            _blockRects.AddRange(rects);
        }

        public void DetachNative()
        {
            SetClickThrough(false);
            _hwnd = IntPtr.Zero;
            _attached = false;
        }

        public Dictionary<string, object> DiagStatus()
        {
            return new Dictionary<string, object>
            {
                ["mode"] = "fullscreen_transparent",
                ["stage_top_y"] = _stageTopY,
                ["dll"] = true,
                ["native_attached"] = IsAttached,
                ["hwnd"] = _hwnd.ToInt64()
            };
        }

        void TryAttachNative()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (_attached && _hwnd != IntPtr.Zero)
                return;

            var hwnd = WinNativeWindow.ResolveGameHwnd();
            if (hwnd == IntPtr.Zero)
                return;
            _hwnd = hwnd;
            _attached = true;
            SetClickThrough(false);
            CqStandaloneDiag.Write($"[WinPassthrough] attached hwnd={hwnd.ToInt64()}");
#endif
        }

        bool TryGetCursorClient(out Point pt)
        {
            pt = default;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (_hwnd == IntPtr.Zero || !GetCursorPos(out pt))
                return false;
            return ScreenToClient(_hwnd, ref pt);
#else
            return false;
#endif
        }

        void UpdateAutoPassthrough(float stageTopY, List<RectInt> blockRects)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (_hwnd == IntPtr.Zero)
                return;

            if (!GetCursorPos(out var pt))
                return;
            if (!ScreenToClient(_hwnd, ref pt))
                return;

            var pass = true;
            if (stageTopY > 0f && pt.Y >= (int)stageTopY)
            {
                // 城镇舞台：默认穿透，仅建筑/单位/UI block 区域可点（对标 Godot stage_top_y + block）
                pass = !PointInBlockRects(pt.X, pt.Y, blockRects);
            }
            else if (PointInBlockRects(pt.X, pt.Y, blockRects))
            {
                pass = false;
            }

            if (pass != _lastPass)
            {
                _lastPass = pass;
                SetClickThrough(pass);
            }
#endif
        }

        static bool PointInBlockRects(int x, int y, List<RectInt> rects)
        {
            for (var i = 0; i < rects.Count; i++)
            {
                var r = rects[i];
                if (x >= r.x && x < r.x + r.width && y >= r.y && y < r.y + r.height)
                    return true;
            }
            return false;
        }

        void SetClickThrough(bool enabled)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (_hwnd == IntPtr.Zero)
                return;
            var ex = GetWindowLong(_hwnd, GwlExStyle);
            if (enabled)
                ex |= WsExTransparent;
            else
                ex &= ~WsExTransparent;
            SetWindowLong(_hwnd, GwlExStyle, ex);
            SetWindowPos(_hwnd, IntPtr.Zero, 0, 0, 0, 0,
                SwpNomove | SwpNosize | SwpNozorder | SwpNoactivate | SwpFramechanged);
            _lastPass = enabled;
#endif
        }
    }
}
