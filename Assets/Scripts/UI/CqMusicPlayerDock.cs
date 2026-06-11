using TBH.CQ.Gameplay;
using TBH.CQ.Presentation;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>底栏音乐播放入口控制器：逻辑 / 输入；视图见 <see cref="IMusicPlayerDockView"/>。</summary>
    public sealed class CqMusicPlayerDock : MonoBehaviour
    {
        public static CqMusicPlayerDock Instance { get; private set; }

        IMusicPlayerDockView _view = new DefaultMusicPlayerDockView();
        bool _presentationHooked;

        public static CqMusicPlayerDock EnsureInstance()
        {
            if (!CqModules.MusicPlayerUi)
                return null;
            if (Instance != null)
                return Instance;

            var go = new GameObject(nameof(CqMusicPlayerDock));
            DontDestroyOnLoad(go);
            return go.AddComponent<CqMusicPlayerDock>();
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
            EnsureViewMounted();
        }

        void Start()
        {
            TryHookPresentation();
            if (ShellBootstrap.Instance != null)
                ApplyShellLayout(ShellBootstrap.Instance.Metrics);
            RefreshState();
        }

        void OnDestroy()
        {
            if (StageBandPresentationService.Instance != null)
                StageBandPresentationService.Instance.Changed -= OnPresentationChanged;
            _view?.Unmount();
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            if (!_presentationHooked)
                TryHookPresentation();
            RefreshState();
        }

        /// <summary>换皮 / Prefab 视图注入（传 null 恢复默认程序化 UI）。</summary>
        public void SetView(IMusicPlayerDockView view)
        {
            _view?.Unmount();
            _view = view ?? new DefaultMusicPlayerDockView();
            EnsureViewMounted();

            if (ShellBootstrap.Instance != null)
                ApplyShellLayout(ShellBootstrap.Instance.Metrics);

            var focus = StageBandPresentationService.Instance?.Focus ?? StageBandFocus.Neutral;
            ApplySideVisibility(focus);
            RefreshState();
            CqOverlayPassthrough.Refresh();
        }

        void EnsureViewMounted()
        {
            if (_view == null)
                _view = new DefaultMusicPlayerDockView();
            _view.Mount(transform);
        }

        void TryHookPresentation()
        {
            if (!CqModules.StageBandPresentation)
            {
                ApplySideVisibility(StageBandFocus.Neutral);
                return;
            }

            var svc = StageBandPresentationService.Instance;
            if (svc == null)
                return;

            svc.Changed -= OnPresentationChanged;
            svc.Changed += OnPresentationChanged;
            _presentationHooked = true;
            OnPresentationChanged(svc.Snapshot);
        }

        void OnPresentationChanged(StageBandPresentationSnapshot snapshot) =>
            ApplySideVisibility(snapshot.Focus);

        void ApplySideVisibility(StageBandFocus focus)
        {
            var campOn = focus != StageBandFocus.Map;
            var mapOn = focus != StageBandFocus.Camp;
            _view?.ApplySideVisibility(campOn, mapOn);
            CqOverlayPassthrough.Refresh();
        }

        public void ApplyShellLayout(ShellMetrics metrics) => _view?.ApplyShellLayout(in metrics);

        public bool ContainsScreenPoint(Vector2 screenPos) =>
            _view != null && (_view.ContainsCampSide(screenPos) || _view.ContainsMapSide(screenPos));

        public bool ContainsCampSide(Vector2 screenPos) =>
            _view != null && _view.ContainsCampSide(screenPos);

        public bool ContainsMapSide(Vector2 screenPos) =>
            _view != null && _view.ContainsMapSide(screenPos);

        public bool TryHandleClick(Vector2 screenPos)
        {
            if (_view == null)
                return false;

            switch (_view.HitTest(screenPos))
            {
                case MusicPlayerDockSide.Camp:
                    StageBandPresentationService.Instance?.Audio?.ToggleCampPlayback();
                    return true;
                case MusicPlayerDockSide.Map:
                    StageBandPresentationService.Instance?.Audio?.ToggleMapPlayback();
                    return true;
                default:
                    return false;
            }
        }

        void RefreshState()
        {
            var audio = StageBandPresentationService.Instance?.Audio;
            if (audio == null || _view == null)
                return;

            _view.SyncState(new MusicPlayerDockViewState
            {
                CampPlaying = audio.IsCampPlaying,
                MapPlaying = audio.IsMapPlaying,
                CampTrackLabel = audio.CampTrackLabel,
                MapTrackLabel = audio.MapTrackLabel
            });
        }
    }



    public enum MusicPlayerDockSide
    {
        None = 0,
        Camp = 1,
        Map = 2
    }

    /// <summary>音乐播放入口视图状态（逻辑层 → 视图层）。</summary>
    public struct MusicPlayerDockViewState
    {
        public bool CampPlaying { get; set; }
        public bool MapPlaying { get; set; }
        public string CampTrackLabel { get; set; }
        public string MapTrackLabel { get; set; }
    }

    /// <summary>
    /// 底栏左右音乐播放入口视图。默认 <see cref="DefaultMusicPlayerDockView"/>；
    /// 换 Prefab / 美术时实现本接口并通过 <see cref="CqMusicPlayerDock.SetView"/> 注入。
    /// </summary>
    public interface IMusicPlayerDockView
    {
        void Mount(Transform host);
        void Unmount();
        void ApplyShellLayout(in ShellMetrics metrics);
        void ApplySideVisibility(bool campVisible, bool mapVisible);
        void SyncState(in MusicPlayerDockViewState state);
        bool ContainsCampSide(Vector2 screenPos);
        bool ContainsMapSide(Vector2 screenPos);
        MusicPlayerDockSide HitTest(Vector2 screenPos);
    }

    /// <summary>无 UI 占位。</summary>
    public sealed class MusicPlayerDockViewStub : IMusicPlayerDockView
    {
        public static readonly MusicPlayerDockViewStub Instance = new();

        MusicPlayerDockViewStub() { }

        public void Mount(Transform host) { }
        public void Unmount() { }
        public void ApplyShellLayout(in ShellMetrics metrics) { }
        public void ApplySideVisibility(bool campVisible, bool mapVisible) { }
        public void SyncState(in MusicPlayerDockViewState state) { }
        public bool ContainsCampSide(Vector2 screenPos) => false;
        public bool ContainsMapSide(Vector2 screenPos) => false;
        public MusicPlayerDockSide HitTest(Vector2 screenPos) => MusicPlayerDockSide.None;
    }

    /// <summary>程序化默认音乐播放入口。</summary>
    public sealed class DefaultMusicPlayerDockView : IMusicPlayerDockView
    {
        sealed class MusicChip
        {
            public RectTransform Side;
            public RectTransform Chip;
            public Text StateGlyph;
            public Text TrackLabel;
            public bool IsCamp;
        }

        Transform _host;
        RectTransform _canvasRoot;
        MusicChip _campChip;
        MusicChip _mapChip;
        bool _campVisible = true;
        bool _mapVisible = true;

        public void Mount(Transform host)
        {
            Unmount();
            _host = host;
            BuildUi();
        }

        public void Unmount()
        {
            if (_canvasRoot != null)
            {
                Object.Destroy(_canvasRoot.gameObject);
                _canvasRoot = null;
            }

            _campChip = null;
            _mapChip = null;
            _host = null;
        }

        public void ApplyShellLayout(in ShellMetrics metrics)
        {
            if (metrics.WindowHeight <= 16f)
                return;

            var bottom = metrics.HudDockBottom + ShellLayout.HudHeight + ShellLayout.MusicAboveHudGap;

            if (_campChip?.Side != null)
            {
                _campChip.Side.anchorMin = _campChip.Side.anchorMax = new Vector2(0f, 0f);
                _campChip.Side.pivot = new Vector2(0f, 0f);
                _campChip.Side.anchoredPosition = new Vector2(ShellLayout.QuestHudMargin, bottom);
            }

            if (_mapChip?.Side != null)
            {
                _mapChip.Side.anchorMin = _mapChip.Side.anchorMax = new Vector2(1f, 0f);
                _mapChip.Side.pivot = new Vector2(1f, 0f);
                _mapChip.Side.anchoredPosition = new Vector2(-ShellLayout.RightHudMargin, bottom);
            }
        }

        public void ApplySideVisibility(bool campVisible, bool mapVisible)
        {
            _campVisible = campVisible;
            _mapVisible = mapVisible;
            if (_campChip?.Side != null)
                _campChip.Side.gameObject.SetActive(campVisible);
            if (_mapChip?.Side != null)
                _mapChip.Side.gameObject.SetActive(mapVisible);
        }

        public void SyncState(in MusicPlayerDockViewState state)
        {
            RefreshChip(_campChip, state.CampPlaying, state.CampTrackLabel);
            RefreshChip(_mapChip, state.MapPlaying, state.MapTrackLabel);
        }

        public bool ContainsCampSide(Vector2 screenPos) =>
            _campVisible && HitCamp(screenPos);

        public bool ContainsMapSide(Vector2 screenPos) =>
            _mapVisible && HitMap(screenPos);

        public MusicPlayerDockSide HitTest(Vector2 screenPos)
        {
            if (HitCamp(screenPos))
                return MusicPlayerDockSide.Camp;
            if (HitMap(screenPos))
                return MusicPlayerDockSide.Map;
            return MusicPlayerDockSide.None;
        }

        bool HitCamp(Vector2 screenPos) =>
            _campChip?.Chip != null &&
            _campChip.Side.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(_campChip.Chip, screenPos, null);

        bool HitMap(Vector2 screenPos) =>
            _mapChip?.Chip != null &&
            _mapChip.Side.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(_mapChip.Chip, screenPos, null);

        void BuildUi()
        {
            if (_host == null)
                return;

            var canvasGo = new GameObject("MusicPlayerCanvas");
            canvasGo.transform.SetParent(_host, false);
            _canvasRoot = canvasGo.GetComponent<RectTransform>();
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 102;
            canvasGo.AddComponent<GraphicRaycaster>();
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            canvasGo.AddComponent<CqCanvasRootFix>();

            var white = CqShellUiAssets.WhiteSprite;
            _campChip = BuildSide(canvasGo.transform, white, "CampMusicSide", CqShellUiTheme.CampAccent, isCamp: true);
            _mapChip = BuildSide(canvasGo.transform, white, "MapMusicSide", CqShellUiTheme.MapAccent, isCamp: false);
        }

        static void RefreshChip(MusicChip chip, bool playing, string trackLabel)
        {
            if (chip == null)
                return;

            if (chip.StateGlyph != null)
                chip.StateGlyph.text = playing ? "⏸" : "▶";
            if (chip.TrackLabel != null)
                chip.TrackLabel.text = trackLabel;
        }

        static MusicChip BuildSide(Transform canvas, Sprite white, string sideName, Color accent, bool isCamp)
        {
            var sideGo = new GameObject(sideName, typeof(RectTransform));
            sideGo.transform.SetParent(canvas, false);
            var side = sideGo.GetComponent<RectTransform>();
            side.sizeDelta = new Vector2(ShellLayout.MusicChipWidth, ShellLayout.MusicChipHeight);

            var chipGo = new GameObject("MusicChip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            chipGo.transform.SetParent(side, false);
            var chip = chipGo.GetComponent<RectTransform>();
            chip.anchorMin = chip.anchorMax = new Vector2(isCamp ? 0f : 1f, 0f);
            chip.pivot = new Vector2(isCamp ? 0f : 1f, 0f);
            chip.sizeDelta = new Vector2(ShellLayout.MusicChipWidth, ShellLayout.MusicChipHeight);

            var border = chipGo.GetComponent<Image>();
            border.sprite = white;
            border.color = CqShellUiTheme.GoldTrim;
            chipGo.AddComponent<ShellForceInteractive>();

            var innerGo = new GameObject("Inner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            innerGo.transform.SetParent(chip, false);
            StretchFill(innerGo.GetComponent<RectTransform>(), 1f);
            innerGo.GetComponent<Image>().sprite = white;
            innerGo.GetComponent<Image>().color = CqShellUiTheme.MenuBg;

            var accentGo = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            accentGo.transform.SetParent(innerGo.transform, false);
            var accentRt = accentGo.GetComponent<RectTransform>();
            accentRt.anchorMin = accentRt.anchorMax = new Vector2(0f, 0.5f);
            accentRt.pivot = new Vector2(0f, 0.5f);
            accentRt.anchoredPosition = new Vector2(4f, 0f);
            accentRt.sizeDelta = new Vector2(3f, ShellLayout.MusicChipHeight - 8f);
            accentGo.GetComponent<Image>().sprite = white;
            accentGo.GetComponent<Image>().color = accent;
            accentGo.GetComponent<Image>().raycastTarget = false;

            var stateGo = new GameObject("State", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            stateGo.transform.SetParent(innerGo.transform, false);
            var stateRt = stateGo.GetComponent<RectTransform>();
            stateRt.anchorMin = stateRt.anchorMax = new Vector2(0f, 0.5f);
            stateRt.pivot = new Vector2(0f, 0.5f);
            stateRt.anchoredPosition = new Vector2(10f, 0f);
            stateRt.sizeDelta = new Vector2(14f, ShellLayout.MusicChipHeight);
            var stateGlyph = stateGo.GetComponent<Text>();
            stateGlyph.text = "▶";
            stateGlyph.font = CqShellUiAssets.BodyFont;
            stateGlyph.fontSize = 11;
            stateGlyph.fontStyle = FontStyle.Bold;
            stateGlyph.alignment = TextAnchor.MiddleCenter;
            stateGlyph.color = CqShellUiTheme.BodyText;
            stateGlyph.raycastTarget = false;

            var labelGo = new GameObject("Track", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelGo.transform.SetParent(innerGo.transform, false);
            var labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(0f, 0f);
            labelRt.anchorMax = new Vector2(1f, 1f);
            labelRt.offsetMin = new Vector2(26f, 2f);
            labelRt.offsetMax = new Vector2(-6f, -2f);
            var trackLabel = labelGo.GetComponent<Text>();
            trackLabel.text = isCamp ? "Lo-fi" : "行军";
            trackLabel.font = CqShellUiAssets.BodyFont;
            trackLabel.fontSize = 10;
            trackLabel.fontStyle = FontStyle.Bold;
            trackLabel.alignment = isCamp ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            trackLabel.color = CqShellUiTheme.BodyText;
            trackLabel.raycastTarget = false;

            return new MusicChip
            {
                Side = side,
                Chip = chip,
                StateGlyph = stateGlyph,
                TrackLabel = trackLabel,
                IsCamp = isCamp
            };
        }

        static void StretchFill(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
