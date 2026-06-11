using TBH.CQ.Camp;
using TBH.CQ.Gameplay;
using TBH.CQ.Gameplay.Expedition;
using TBH.CQ.Interaction;
using TBH.CQ.Platform;
using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.UI
{
    /// <summary>REEL-1a：MapSegment 内横拖 + 滚轮（远征占位带）。</summary>
    [DefaultExecutionOrder(13)]
    public sealed class MapSegmentScrollController : MonoBehaviour, IRunMarchLane
    {
        const float WheelStep = 96f;
        const float KeyPanStep = 12f;

        public static MapSegmentScrollController Instance { get; private set; }

        RectTransform _viewport;
        RectTransform _content;
        float _nominalContentWidth = ShellLayout.MapSegmentContentWidth;
        float _contentWidth = ShellLayout.MapSegmentContentWidth;
        float _scrollX;
        float _lastViewW = -1f;
        bool _dragging;
        Vector2 _lastScreen;
        bool _autoMarchActive;
        bool _marchFrozen;
        int _marchDirection = -1;
        float _autoMarchSpeed = 96f;

        public bool IsPanActive => _dragging;
        public float ScrollX => _scrollX;
        public bool AutoMarchActive => _autoMarchActive;
        public bool MarchFrozen => _marchFrozen;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            _viewport = transform as RectTransform;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void PrepareContentLayout(RectTransform content, float contentWidth)
        {
            _content = content;
            _nominalContentWidth = contentWidth;
            _contentWidth = contentWidth;
            SetupContentSize();
        }

        public void RefreshLayout()
        {
            if (_content == null)
                return;

            var viewW = ResolveViewWidth();
            _contentWidth = Mathf.Max(_nominalContentWidth, viewW);
            SetupContentSize();
            CqCampMapLayout.StretchScrollGround(_content, "ExpeditionGround", _contentWidth);
            _lastViewW = viewW;
            _scrollX = ClampScroll(_scrollX);
            ApplyScroll();
        }

        void LateUpdate()
        {
            if (_viewport == null || _content == null)
                return;

            var viewW = ResolveViewWidth();
            if (Mathf.Approximately(viewW, _lastViewW))
                return;

            _lastViewW = viewW;
            _scrollX = ClampScroll(_scrollX);
            ApplyScroll();
        }

        public void SetAutoMarch(bool active, int direction = -1)
        {
            _autoMarchActive = active;
            _marchDirection = direction < 0 ? -1 : 1;
            if (!active)
                _marchFrozen = false;
        }

        public void FreezeMarch() => _marchFrozen = true;

        public void ResumeMarch(int direction = -1)
        {
            _marchFrozen = false;
            _marchDirection = direction < 0 ? -1 : 1;
        }

        public void SnapScroll(float x)
        {
            _scrollX = ClampScroll(x);
            ApplyScroll();
        }

        void Update()
        {
            TickAutoMarch();

            if (!CanProcess())
                return;

            if (Mathf.Abs(WinMouseInput.ScrollDeltaY) > 0.01f)
                TryWheelScroll(WinMouseInput.ScrollDeltaY);

            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow))
            {
                if (!IsClientInViewport(WinMouseInput.ClientPosition))
                    return;
            }

            if (Input.GetKey(KeyCode.LeftArrow))
                ScrollBy(-KeyPanStep);
            if (Input.GetKey(KeyCode.RightArrow))
                ScrollBy(KeyPanStep);

            if (WinMouseInput.UseWin32)
                PollWin32Pan();
            else
                PollUnityPan();
        }

        bool CanProcess()
        {
            if (_viewport == null || _content == null)
                return false;
            if (CqShellController.Instance != null && CqShellController.Instance.IsGlobalDragActive())
                return false;
            if (CqBuildSession.Instance != null && CqBuildSession.Instance.IsActive)
                return false;
            return true;
        }

        void SetupContentSize()
        {
            if (_content == null)
                return;

            _content.anchorMin = new Vector2(0f, 0f);
            _content.anchorMax = new Vector2(0f, 1f);
            _content.pivot = new Vector2(0f, 0f);
            _content.sizeDelta = new Vector2(_contentWidth, 0f);
        }

        void TryWheelScroll(float direction)
        {
            if (!IsClientInViewport(WinMouseInput.ClientPosition))
                return;
            if (IsOverStripUi(WinMouseInput.ScreenPosition))
                return;
            if (PickableProbe.Instance?.GetHovered() != null)
                return;

            ScrollBy(direction * WheelStep);
        }

        void PollWin32Pan()
        {
            var client = WinMouseInput.ClientPosition;
            var screen = WinMouseInput.ScreenPosition;

            if (_dragging && WinMouseInput.IsLeftHeld())
            {
                var delta = screen - _lastScreen;
                _lastScreen = screen;
                if (Mathf.Abs(delta.x) > 0.01f)
                    ScrollBy(delta.x);
                return;
            }

            _dragging = false;

            if (!IsClientInPanZone(client))
                return;
            if (!WinMouseInput.LeftDown)
                return;
            if (IsOverStripUi(screen) || PickableProbe.Instance?.GetHovered() != null)
                return;

            _dragging = true;
            _lastScreen = screen;
        }

        void PollUnityPan()
        {
            var screen = (Vector2)Input.mousePosition;
            var client = WinMouseInput.ClientPosition;

            if (_dragging && Input.GetMouseButton(0))
            {
                var delta = screen - _lastScreen;
                _lastScreen = screen;
                if (Mathf.Abs(delta.x) > 0.01f)
                    ScrollBy(delta.x);
                return;
            }

            _dragging = false;

            if (!IsClientInPanZone(client))
                return;
            if (!Input.GetMouseButtonDown(0))
                return;
            if (IsOverStripUi(screen) || PickableProbe.Instance?.GetHovered() != null)
                return;

            _dragging = true;
            _lastScreen = screen;
        }

        void TickAutoMarch()
        {
            if (!_autoMarchActive || _marchFrozen || _content == null)
                return;
            ScrollBy(_marchDirection * _autoMarchSpeed * Time.deltaTime);
        }

        void ScrollBy(float deltaX)
        {
            if (Mathf.Abs(deltaX) < 0.01f)
                return;
            _scrollX = ClampScroll(_scrollX + deltaX);
            ApplyScroll();
        }

        float ClampScroll(float x)
        {
            var viewW = ResolveViewWidth();
            var minX = Mathf.Min(0f, viewW - _contentWidth);
            return Mathf.Clamp(x, minX, 0f);
        }

        float ResolveViewWidth()
        {
            if (_viewport != null && _viewport.rect.width > 1f)
                return _viewport.rect.width;
            if (ShellBootstrap.Instance != null)
            {
                var mapSeg = ShellBootstrap.Instance.MapSegment;
                if (mapSeg != null && mapSeg.rect.width > 1f)
                    return mapSeg.rect.width;
            }
            return Screen.width * 0.5f;
        }

        void ApplyScroll()
        {
            if (_content == null)
                return;
            _content.anchoredPosition = new Vector2(_scrollX, 0f);
        }

        bool IsClientInViewport(Vector2 clientPos)
        {
            var rect = ShellUiUtil.RectTransformToScreenRect(_viewport);
            if (rect.width <= 0 || rect.height <= 0)
                return false;
            return clientPos.x >= rect.x && clientPos.x < rect.xMax &&
                   clientPos.y >= rect.y && clientPos.y < rect.yMax;
        }

        bool IsClientInPanZone(Vector2 clientPos)
        {
            if (_viewport != null && ShellUiUtil.TryGetPanZoneClientRect(_viewport, out var panZone))
                return ShellUiUtil.ClientPointInRect(clientPos, panZone);
            return false;
        }

        static bool IsOverStripUi(Vector2 screenPos) =>
            (CqHudDockMenu.Instance != null && CqHudDockMenu.Instance.ContainsScreenPoint(screenPos)) ||
            (CqModules.MusicPlayerUi && CqMusicPlayerDock.Instance != null &&
             CqMusicPlayerDock.Instance.ContainsScreenPoint(screenPos)) ||
            (CqBuildPanel.EnsureInstance().IsOpen && CqBuildPanel.EnsureInstance().ContainsScreenPoint(screenPos));
    }
}
