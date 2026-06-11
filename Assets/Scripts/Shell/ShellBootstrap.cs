using System.Collections;
using System.Collections.Generic;
using TBH.CQ.Camp;
using TBH.CQ.Gameplay;
using TBH.CQ.Interaction;
using TBH.CQ.Platform;
using TBH.CQ.Presentation;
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
        [SerializeField] RectTransform campSegment;
        [SerializeField] RectTransform mapSegment;
        [SerializeField] RectTransform mapLayer;
        [SerializeField] RectTransform mapContent;
        [SerializeField] RectTransform mapSegmentContent;
        [SerializeField] RectTransform hudDock;
        [SerializeField] RectTransform questHud;

        public RectTransform CampSegment => campSegment;
        public RectTransform MapSegment => mapSegment;
        public RectTransform MapSegmentContent => mapSegmentContent;
        public RectTransform CampMapContent => mapContent;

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
            RectTransform camp,
            RectTransform mapSeg,
            RectTransform mapLayerRt,
            RectTransform content,
            RectTransform hud,
            RectTransform quest,
            RectTransform mapExpeditionContent = null)
        {
            shellRoot = shell;
            passZone = pass;
            skyBand = sky;
            stageBand = stage;
            campSegment = camp;
            mapSegment = mapSeg;
            mapLayer = mapLayerRt;
            mapContent = content;
            mapSegmentContent = mapExpeditionContent;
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
        RectInt _lastWorkArea;

        void Update()
        {
            if (!_layoutReady)
            {
                TryLayout(force: true);
                RefreshPassthrough();
                return;
            }

            WinClientArea.RefreshIfNeeded();
            var w = WinClientArea.Width;
            var h = WinClientArea.Height;
            var stripFrac = ComputeStripFraction(h);
            var workChanged = ShellPlatform.UseNativeDesktopShell && WorkAreaChanged();
            if (workChanged || w != _lastScreenW || h != _lastScreenH ||
                Mathf.Abs(stripFrac - _lastStripFrac) > 0.001f)
                TryLayout(force: true);
            else
                RefreshPassthrough();
        }

        void TryLayout(bool force)
        {
            EnsureCanvasVisible();
            Canvas.ForceUpdateCanvases();

            WinClientArea.RefreshNow();
            var h = WinClientArea.Height;
            if (h <= 16)
                return;

            ApplyShellWindowSize();
            LayoutShell(force);
            ApplyEditorPreviewTint();
            ApplyDesktopShellVisuals();
            RefreshPassthrough();

            if (_metrics.WindowHeight > 0f)
            {
                if (!_layoutReady)
                {
                    var usable = ShellUiUtil.UsableScreenRect();
                    Debug.Log(
                        $"[ShellBootstrap] ready screen={Screen.width}x{Screen.height} " +
                        $"usable={usable.width}x{usable.height} " +
                        $"strip={_metrics.StripHeight:F0}px stripFrac={_lastStripFrac:F3}");
                }
                _layoutReady = true;
            }
        }

        void ApplyShellWindowSize()
        {
            if (!ShellPlatform.UseNativeDesktopShell)
                return;

            var area = ShellUiUtil.UsableScreenRect();
            if (area.width <= 0 || area.height <= 0)
                return;

            var drift = Mathf.Abs(Screen.width - area.width) > 2 ||
                        Mathf.Abs(Screen.height - area.height) > 2;
            var unchanged = area.x == _lastWorkArea.x && area.y == _lastWorkArea.y &&
                            area.width == _lastWorkArea.width && area.height == _lastWorkArea.height;

            if (!drift && unchanged)
                return;

            _lastWorkArea = area;
            WinWorkArea.TryFitGameWindow(alwaysOnTop: true);
        }

        bool WorkAreaChanged()
        {
            var area = ShellUiUtil.UsableScreenRect();
            return area.x != _lastWorkArea.x || area.y != _lastWorkArea.y ||
                   area.width != _lastWorkArea.width || area.height != _lastWorkArea.height;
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

            if (CqModules.Reel1a && campSegment != null && mapSegment != null)
            {
                var share = StageBandPresentationLayout.NeutralCampShare;
                if (CqModules.StageBandPresentation && StageBandPresentationService.Instance != null)
                    share = StageBandPresentationService.Instance.CampShare;
                else if (StageBandLayoutPresenter.Instance != null)
                    share = StageBandLayoutPresenter.Instance.CampShare;

                StretchAnchors(campSegment, 0f, 0f, share, 1f);
                StretchAnchors(mapSegment, share, 0f, 1f, 1f);
            }
            else if (mapLayer != null)
            {
                StretchFill(mapLayer);
            }

            if (questHud != null)
            {
                PinTopRight(
                    questHud,
                    ShellLayout.QuestHudMargin,
                    ShellLayout.QuestHudMargin,
                    ShellLayout.QuestHudWidth,
                    ShellLayout.QuestHudHeight);
            }

            PinBottomRight(
                hudDock,
                ShellLayout.RightHudMargin,
                _metrics.HudDockBottom,
                ShellLayout.HudWidth,
                ShellLayout.HudHeight);

            CqHudDockMenu.Instance?.ApplyShellLayout(_metrics);
            CqMusicPlayerDock.Instance?.ApplyShellLayout(_metrics);

            if (CqBuildPanel.Instance != null && CqBuildPanel.Instance.IsOpen)
                CqBuildPanel.Instance.Relayout();

            if (!_layoutReady)
                CqStandaloneDiag.Write(
                    $"[ShellBootstrap] hud dock bottom={_metrics.HudDockBottom:F0}px " +
                    $"size={ShellLayout.HudWidth}x{ShellLayout.HudHeight} strip={_metrics.StripHeight:F0}");

            if (CqShellController.Instance != null)
                CqShellController.Instance.SetStripLayout(_metrics);

            MapPanController.Instance?.RefreshLayout();
            MapSegmentScrollController.Instance?.RefreshLayout();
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

        /// <summary>桌面模式：去掉 StageBand / Sky 调试底色，空地区域透出壁纸。</summary>
        void ApplyDesktopShellVisuals()
        {
            CqDesktopShellVisuals.Apply(shellRoot, passZone, skyBand, stageBand, mapLayer);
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

            AppendPanZoneBlockRects(outRects);
            CqOverlayPassthrough.CollectOpenPanelRects(outRects);

            return outRects;
        }

        /// <summary>
        /// DECISIONS D-02：间隙可穿透；视口下 55% 横拖带拦截，按住时不拉出桌面方框。
        /// </summary>
        void AppendPanZoneBlockRects(List<RectInt> outRects)
        {
            if (CqModules.Reel1a)
            {
                if (mapLayer != null && ShellUiUtil.TryGetPanZoneClientRect(mapLayer, out var campPan))
                    outRects.Add(campPan);
                else if (campSegment != null &&
                         ShellUiUtil.TryGetPanZoneClientRect(campSegment, out campPan))
                    outRects.Add(campPan);

                if (mapSegment != null && ShellUiUtil.TryGetPanZoneClientRect(mapSegment, out var mapPan))
                    outRects.Add(mapPan);
                return;
            }

            if (mapLayer != null && ShellUiUtil.TryGetPanZoneClientRect(mapLayer, out var legacy))
                outRects.Add(legacy);
            else if (stageBand != null && ShellUiUtil.TryGetPanZoneClientRect(stageBand, out legacy))
                outRects.Add(legacy);
        }

        static void AppendRectIfValid(List<RectInt> list, RectTransform rt)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy)
                return;
            var rect = ShellUiUtil.RectTransformToScreenRect(rt);
            if (rect.width <= 0 || rect.height <= 0)
                return;
            list.Add(rect);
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

        static void PinBottomRight(RectTransform rt, float marginRight, float marginBottom, float width, float height)
        {
            if (rt == null)
                return;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-marginRight, marginBottom);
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
