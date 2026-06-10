using System.Collections;
using System.Collections.Generic;
using TBH.CQ.Camp;
using TBH.CQ.Interaction;
using TBH.CQ.Platform;
using TBH.CQ.UI;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.Shell
{
    /// <summary>场景根：布局 + 穿透刷新。对标 Godot scripts/main.gd。</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class ShellBootstrap : MonoBehaviour
    {
        [Header("Shell nodes")]
        [SerializeField] RectTransform shellRoot;
        [SerializeField] RectTransform passZone;
        [SerializeField] RectTransform skyBand;
        [SerializeField] RectTransform stageBand;
        [SerializeField] RectTransform mapLayer;
        [SerializeField] RectTransform mapContent;
        [SerializeField] RectTransform hudDock;
        [SerializeField] RectTransform questHud;

        ShellMetrics _metrics;
        int _layoutFrame = -1;
        bool _layoutReady;
        float _lastStripFrac = -1f;
        int _lastScreenW;
        int _lastScreenH;

        public ShellMetrics Metrics => _metrics;

        public static ShellBootstrap Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            EnsureCanvasVisible();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>由 CqRuntimeSetup 注入节点引用。</summary>
        public void BindRuntime(
            RectTransform shell,
            RectTransform pass,
            RectTransform sky,
            RectTransform stage,
            RectTransform mapLayerRt,
            RectTransform content,
            RectTransform hud,
            RectTransform quest)
        {
            shellRoot = shell;
            passZone = pass;
            skyBand = sky;
            stageBand = stage;
            mapLayer = mapLayerRt;
            mapContent = content;
            hudDock = hud;
            questHud = quest;
        }

        void Start()
        {
            StartCoroutine(LayoutWhenReady());
        }

        IEnumerator LayoutWhenReady()
        {
            for (var i = 0; i < 12; i++)
            {
                yield return null;
                TryLayout(force: true);
                if (_layoutReady)
                    yield break;
            }
            Debug.LogWarning("[ShellBootstrap] layout deferred — waiting for valid Screen size.");
        }

        int _lastLayoutW;
        int _lastLayoutH;
        float _lastLayoutStripTopY = -1f;

        void Update()
        {
            if (!_layoutReady)
            {
                TryLayout(force: true);
                RefreshPassthrough();
                return;
            }

            var w = Screen.width;
            var h = Screen.height;
            var stripFrac = ComputeStripFraction(h);
            if (w != _lastScreenW || h != _lastScreenH ||
                Mathf.Abs(stripFrac - _lastStripFrac) > 0.001f)
                TryLayout(force: true);
            else
                RefreshPassthrough();
        }

        void TryLayout(bool force)
        {
            EnsureCanvasVisible();
            Canvas.ForceUpdateCanvases();

            var h = Screen.height;
            if (h <= 16)
                return;

            ApplyShellWindowSize();
            LayoutShell(force);
            ApplyEditorPreviewTint();
            RefreshPassthrough();

            if (_metrics.WindowHeight > 0f)
            {
                if (!_layoutReady)
                {
                    Debug.Log(
                        $"[ShellBootstrap] ready screen={Screen.width}x{Screen.height} " +
                        $"strip={_metrics.StripHeight:F0}px stripFrac={_lastStripFrac:F3}");
                }
                _layoutReady = true;
            }
        }

        void ApplyShellWindowSize()
        {
            // 窗口尺寸由 TransparentWindowController.SetWindowPos 负责；
            // 每帧 SetResolution 会导致 Win 独立版闪退/黑屏。
        }

        static float ComputeStripFraction(float screenHeight)
        {
            if (screenHeight <= 16f)
                return ShellLayout.StripRatio;
            var byRatio = ShellLayout.StripRatio;
            var byMin = ShellLayout.StripMinHeight / screenHeight;
            return Mathf.Clamp(Mathf.Max(byRatio, byMin), 0f, 1f);
        }

        void LayoutShell(bool force)
        {
            var w = Screen.width;
            var h = Screen.height;
            if (h <= 16)
                return;

            var strip = ComputeStripFraction(h);
            if (!force &&
                w == _lastLayoutW &&
                h == _lastLayoutH &&
                Mathf.Approximately(strip, _lastStripFrac))
                return;

            _layoutFrame = Time.frameCount;
            _lastScreenW = w;
            _lastScreenH = h;
            _lastStripFrac = strip;
            _lastLayoutW = w;
            _lastLayoutH = h;
            _metrics = new ShellMetrics(w, h);

            var stage = strip * (1f - ShellLayout.SkyRatio);

            StretchFill(shellRoot);
            StretchAnchors(passZone, 0f, strip, 1f, 1f);
            StretchAnchors(stageBand, 0f, 0f, 1f, stage);
            StretchAnchors(skyBand, 0f, stage, 1f, strip);
            StretchFill(mapLayer);

            PinTopRight(
                questHud,
                ShellLayout.QuestHudMargin,
                ShellLayout.QuestHudMargin,
                ShellLayout.QuestHudWidth,
                ShellLayout.QuestHudHeight);

            PinStripRight(
                hudDock,
                strip,
                ShellLayout.HudWidth,
                ShellLayout.HudHeight,
                marginRight: 8f);

            if (CqShellController.Instance != null)
                CqShellController.Instance.SetStripLayout(_metrics);

            MapPanController.Instance?.RefreshLayout();
            if (mapContent != null)
                CqCampMapLayout.RepinStaticEntities(mapContent);

            if (!Mathf.Approximately(_lastLayoutStripTopY, _metrics.StripTopY))
            {
                _lastLayoutStripTopY = _metrics.StripTopY;
                if (WinPassthrough.Instance != null)
                    WinPassthrough.Instance.ConfigureStripLayout(_metrics.StageTopY);

                if (ShellPlatform.UseNativeDesktopShell)
                {
                    var scope = GetComponent<CqDesktopRenderScope>();
                    if (scope == null)
                        scope = gameObject.AddComponent<CqDesktopRenderScope>();
                    scope.Apply(_lastStripFrac, GetComponent<Canvas>());
                }
            }
        }

        void ApplyEditorPreviewTint()
        {
            if (ShellPlatform.UseNativeDesktopShell)
                return;

            if (passZone != null)
            {
                var img = passZone.GetComponent<Image>();
                if (img != null)
                    img.color = new Color(0.15f, 0.17f, 0.20f, 1f);
            }
        }

        public void RefreshHitRegions() => RefreshPassthrough();

        void RefreshPassthrough()
        {
            if (!ShellPlatform.UseNativeDesktopShell)
                return;

            var wp = WinPassthrough.Instance;
            if (wp == null)
                return;

            if (CqShellController.Instance != null && CqShellController.Instance.IsGlobalDragActive())
            {
                wp.SetCaptureAll(true);
                return;
            }

            if (CqPopupService.Instance != null && CqPopupService.Instance.IsOpen)
            {
                wp.SetCaptureAll(true);
                wp.SetBlockRects(CollectBlockRects());
                return;
            }

            if (CqQuestPanelStub.Instance != null && CqQuestPanelStub.Instance.IsOpen)
            {
                wp.SetCaptureAll(true);
                wp.SetBlockRects(CollectBlockRects());
                return;
            }

            if (CqHudPanelStub.Instance != null && CqHudPanelStub.Instance.IsOpen)
            {
                wp.SetCaptureAll(true);
                wp.SetBlockRects(CollectBlockRects());
                return;
            }

            if (CqBuildSession.Instance != null && CqBuildSession.Instance.IsPlacing)
            {
                wp.SetCaptureAll(false);
                wp.SetBlockRects(CollectBlockRects());
                return;
            }

            wp.SetCaptureAll(false);
            wp.SetBlockRects(CollectBlockRects());
        }

        List<RectInt> CollectBlockRects()
        {
            var outRects = new List<RectInt>();

            foreach (var marker in ShellInteractive.All)
                AppendIfVisible(outRects, marker);

            foreach (var marker in ShellForceInteractive.All)
                AppendIfVisible(outRects, marker);

            foreach (var pick in PickableRegistry.All)
            {
                if (pick == null || !pick.isActiveAndEnabled)
                    continue;
                var rect = pick.GetHitRectScreen();
                if (rect.width > 0 && rect.height > 0)
                    outRects.Add(rect);
            }

            if (CqShellController.Instance != null)
                outRects.AddRange(CqShellController.Instance.CollectDragHitRects());

            return outRects;
        }

        static void AppendIfVisible(List<RectInt> list, MonoBehaviour marker)
        {
            if (marker == null || !marker.isActiveAndEnabled)
                return;
            var rt = marker.GetComponent<RectTransform>();
            if (rt == null || !rt.gameObject.activeInHierarchy)
                return;
            var rect = ShellUiUtil.RectTransformToScreenRect(rt);
            if (rect.width <= 0 || rect.height <= 0)
                return;
            list.Add(rect);
        }

        static void StretchFill(RectTransform rt)
        {
            if (rt == null)
                return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
        }

        static void StretchAnchors(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            if (rt == null)
                return;
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
        }

        static void PinTopRight(RectTransform rt, float marginRight, float marginTop, float width, float height)
        {
            if (rt == null)
                return;
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-marginRight, -marginTop);
            rt.sizeDelta = new Vector2(width, height);
        }

        static void PinStripRight(RectTransform rt, float stripFrac, float width, float height, float marginRight)
        {
            if (rt == null)
                return;
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, stripFrac);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-marginRight, 0f);
            rt.sizeDelta = new Vector2(width, height);
        }

        static void EnsureCanvasVisible()
        {
            foreach (var canvas in Object.FindObjectsOfType<Canvas>())
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    continue;
                Canvas.ForceUpdateCanvases();
                var rt = canvas.GetComponent<RectTransform>();
                if (rt == null)
                    continue;
                var factor = canvas.scaleFactor;
                if (factor < 0.001f)
                    factor = 1f;
                if (rt.localScale.sqrMagnitude < 0.001f)
                    rt.localScale = Vector3.one * factor;
            }
        }
    }
}
