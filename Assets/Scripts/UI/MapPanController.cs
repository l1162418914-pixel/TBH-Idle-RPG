using TBH.CQ.Camp;
using TBH.CQ.Interaction;
using TBH.CQ.Platform;
using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.UI
{
    /// <summary>城镇地图横拖 + 滚轮。对标 cq_map_layer.gd。</summary>
    [DefaultExecutionOrder(12)]
    public sealed class MapPanController : MonoBehaviour
    {
        public const float DefaultContentWidth = 3200f;
        const float WheelStep = 96f;
        const float PanZoneHeightRatio = 0.55f;
        const float KeyPanStep = 12f;

        public static MapPanController Instance { get; private set; }

        RectTransform _viewport;
        RectTransform _content;
        RectTransform _questHud;
        float _contentWidth = DefaultContentWidth;
        float _scrollX;
        float _lastViewW = -1f;
        bool _dragging;
        Vector2 _lastScreen;

        public bool IsMapPanActive => _dragging;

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

        public void Configure(RectTransform content, RectTransform questHud, float contentWidth)
        {
            _content = content;
            _questHud = questHud;
            _contentWidth = contentWidth;
            RefreshLayout();
        }

        /// <summary>在 Content 下摆放建筑 / 单位之前调用，避免父节点改锚点后子节点飘到天上。</summary>
        public void PrepareContentLayout(RectTransform content, float contentWidth)
        {
            _content = content;
            _contentWidth = contentWidth;
            SetupContentSize();
        }

        public void RefreshLayout()
        {
            SetupContentSize();
            var viewW = ResolveViewWidth();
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

        void Update()
        {
            if (!CanProcess())
                return;

            if (Mathf.Abs(WinMouseInput.ScrollDeltaY) > 0.01f)
                TryWheelScroll(WinMouseInput.ScrollDeltaY);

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
            if (CqPopupService.Instance != null && CqPopupService.Instance.IsOpen)
                return false;
            if (CqShellController.Instance != null && CqShellController.Instance.IsGlobalDragActive())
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
            _content.anchoredPosition = Vector2.zero;
            _content.sizeDelta = new Vector2(_contentWidth, 0f);
        }

        void TryWheelScroll(float direction)
        {
            if (!IsClientInMapLayer(WinMouseInput.ClientPosition))
                return;
            if (IsOverHudDock(WinMouseInput.ScreenPosition) || IsOverQuestHud(WinMouseInput.ScreenPosition))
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

            if (CqBuildSession.Instance != null && CqBuildSession.Instance.IsPlacing)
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

            if (CqBuildSession.Instance != null && CqBuildSession.Instance.IsPlacing)
                return;

            if (IsOverStripUi(screen) || PickableProbe.Instance?.GetHovered() != null)
                return;

            _dragging = true;
            _lastScreen = screen;
        }

        public void ScrollToMapCenterX(float mapCenterX)
        {
            if (_content == null)
                return;
            var viewW = ResolveViewWidth();
            _scrollX = ClampScroll(viewW * 0.5f - mapCenterX);
            ApplyScroll();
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
                var m = ShellBootstrap.Instance.Metrics;
                if (m.WindowWidth > 0f)
                    return m.WindowWidth;
            }
            return Screen.width;
        }

        void ApplyScroll()
        {
            if (_content == null)
                return;
            _content.anchoredPosition = new Vector2(_scrollX, 0f);
        }

        bool IsClientInMapLayer(Vector2 clientPos)
        {
            if (!TryGetStripClientRect(out var rect))
                return false;
            return clientPos.x >= rect.x && clientPos.x < rect.xMax &&
                   clientPos.y >= rect.y && clientPos.y < rect.yMax;
        }

        bool IsClientInPanZone(Vector2 clientPos)
        {
            if (!TryGetStripClientRect(out var rect))
                return false;
            var panTop = rect.y + Mathf.RoundToInt(rect.height * (1f - PanZoneHeightRatio));
            return clientPos.x >= rect.x && clientPos.x < rect.xMax &&
                   clientPos.y >= panTop && clientPos.y < rect.yMax;
        }

        bool TryGetStripClientRect(out RectInt rect)
        {
            if (ShellBootstrap.Instance != null)
            {
                var m = ShellBootstrap.Instance.Metrics;
                if (m.WindowHeight > 0f)
                {
                    rect = new RectInt(0, (int)m.StripTopY, (int)m.WindowWidth, (int)m.StripHeight);
                    return true;
                }
            }

            rect = ShellUiUtil.RectTransformToScreenRect(_viewport);
            return rect.width > 0 && rect.height > 0;
        }

        bool IsOverStripUi(Vector2 screenPos) =>
            IsOverQuestHud(screenPos) || IsOverHudDock(screenPos) ||
            IsOverBuildUi(screenPos);

        bool IsOverBuildUi(Vector2 screenPos) =>
            CqBuildPanel.EnsureInstance().IsOpen &&
            CqBuildPanel.EnsureInstance().ContainsScreenPoint(screenPos);

        bool IsOverHudDock(Vector2 screenPos)
        {
            var dock = CqHudDockMenu.Instance;
            return dock != null && dock.ContainsScreenPoint(screenPos);
        }

        bool IsOverQuestHud(Vector2 screenPos)
        {
            if (_questHud == null || !_questHud.gameObject.activeInHierarchy)
                return false;
            return RectTransformUtility.RectangleContainsScreenPoint(_questHud, screenPos, null);
        }
    }
}
