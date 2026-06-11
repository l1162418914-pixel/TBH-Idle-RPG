using TBH.CQ.Gameplay;
using TBH.CQ.Gameplay.CampTask;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>左营任务轻量表现：CampContent 上活动锚点 + 气泡文案。</summary>
    public sealed class CqCampTaskActivityView : MonoBehaviour
    {
        public static CqCampTaskActivityView Instance { get; private set; }

        RectTransform _root;
        RectTransform _spotRoot;
        RectTransform _bubble;
        Text _bubbleLabel;
        Image _glow;
        Image _core;
        Image _restGlow;
        float _pulse;
        CampTaskPhase _phase = CampTaskPhase.Idle;
        CampTaskActivityKind _kind = CampTaskActivityKind.Fishing;
        CampTaskPhase _lastSyncedPhase = CampTaskPhase.Idle;
        CampTaskActivityKind _lastBuiltKind = (CampTaskActivityKind)(-1);
        bool _visible;

        public static CqCampTaskActivityView EnsureInstance()
        {
            if (Instance != null)
                return Instance;

            var go = new GameObject(nameof(CqCampTaskActivityView));
            DontDestroyOnLoad(go);
            return go.AddComponent<CqCampTaskActivityView>();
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
            if (CampTaskSessionService.Instance != null)
                CampTaskSessionService.Instance.Changed -= OnSessionChanged;
            if (Instance == this)
                Instance = null;
        }

        void Start()
        {
            if (!CqModules.CampTaskQueue)
                return;

            TryAttachToCamp();
            if (CampTaskSessionService.Instance != null)
            {
                CampTaskSessionService.Instance.Changed -= OnSessionChanged;
                CampTaskSessionService.Instance.Changed += OnSessionChanged;
                Sync(CampTaskSessionService.Instance.Snapshot);
            }
        }

        void Update()
        {
            if (!CqModules.CampTaskQueue)
                return;

            if (_root == null)
                TryAttachToCamp();

            if (!_visible)
                return;

            _pulse += Time.deltaTime;
            TickCountdownLabel();

            if (_phase == CampTaskPhase.Rest || _phase == CampTaskPhase.RestDone)
            {
                if (_restGlow != null && _restGlow.gameObject.activeSelf)
                {
                    var restWave = 0.7f + 0.3f * Mathf.Sin(_pulse * 3.1f);
                    _restGlow.color = new Color(1f, 0.62f, 0.22f, 0.45f * restWave);
                }

                return;
            }

            if (_glow == null)
                return;

            var wave = 0.82f + 0.18f * Mathf.Sin(_pulse * 2.6f);
            if (_phase == CampTaskPhase.ReadyToHarvest)
                wave = 0.75f + 0.25f * Mathf.Sin(_pulse * 4.2f);

            var accent = CampTaskActivityCatalog.Accent(_kind);
            _glow.color = new Color(accent.r, accent.g, accent.b, accent.a * wave * 0.55f);
            if (_core != null)
                _core.color = new Color(accent.r, accent.g, accent.b, 0.92f);
        }

        void OnSessionChanged() =>
            Sync(CampTaskSessionService.Instance?.Snapshot ?? default);

        public void Sync(in CampTaskSessionSnapshot snap)
        {
            if (!CqModules.CampTaskQueue)
                return;

            if (_root == null && !TryAttachToCamp())
                return;

            _phase = snap.Phase;
            if (_phase == CampTaskPhase.Idle)
            {
                SetVisible(false);
                _lastSyncedPhase = CampTaskPhase.Idle;
                return;
            }

            SetVisible(true);

            if (_phase == CampTaskPhase.Rest || _phase == CampTaskPhase.RestDone)
            {
                ShowRest(snap);
                _lastSyncedPhase = _phase;
                return;
            }

            if (_phase == CampTaskPhase.AllDone)
            {
                ShowAllDone();
                _lastSyncedPhase = _phase;
                return;
            }

            _kind = CampTaskActivityCatalog.KindForTaskIndex(snap.CurrentTaskIndex);
            if (_lastBuiltKind != _kind || _lastSyncedPhase != _phase)
            {
                LayoutSpot(_kind);
                _lastBuiltKind = _kind;
            }

            SetRestVisualActive(false);
            ApplyActivityLabel(snap);
            _lastSyncedPhase = _phase;
        }

        void TickCountdownLabel()
        {
            if (CampTaskSessionService.Instance == null)
                return;

            var snap = CampTaskSessionService.Instance.Snapshot;
            if (snap.Phase != CampTaskPhase.TaskRunning && snap.Phase != CampTaskPhase.Rest)
                return;

            ApplyActivityLabel(snap);
        }

        void ApplyActivityLabel(in CampTaskSessionSnapshot snap)
        {
            if (_bubbleLabel == null)
                return;

            switch (snap.Phase)
            {
                case CampTaskPhase.TaskRunning:
                    _bubbleLabel.text =
                        $"{CampTaskActivityCatalog.RunningVerb(_kind)}\n" +
                        $"{FormatClock(snap.PhaseRemainingSeconds)}";
                    break;

                case CampTaskPhase.ReadyToHarvest:
                    _bubbleLabel.text = CampTaskActivityCatalog.HarvestVerb(_kind);
                    break;

                case CampTaskPhase.Rest:
                    _bubbleLabel.text = $"休息\n{FormatClock(snap.PhaseRemainingSeconds)}";
                    break;
            }
        }

        void ShowRest(in CampTaskSessionSnapshot snap)
        {
            SetRestVisualActive(true);
            _lastBuiltKind = (CampTaskActivityKind)(-1);
            if (_spotRoot != null)
                _spotRoot.gameObject.SetActive(false);

            if (_bubbleLabel == null)
                return;

            _bubbleLabel.text = _phase switch
            {
                CampTaskPhase.Rest => $"休息\n{FormatClock(snap.PhaseRemainingSeconds)}",
                CampTaskPhase.RestDone => "待开始\n点运行条继续",
                _ => "休息",
            };

            if (_bubble != null)
            {
                _bubble.SetParent(_root, false);
                _bubble.anchorMin = _bubble.anchorMax = Vector2.zero;
                _bubble.pivot = new Vector2(0.5f, 0f);
                _bubble.anchoredPosition = new Vector2(380f, 118f);
            }
        }

        void ShowAllDone()
        {
            SetRestVisualActive(false);
            if (_spotRoot != null)
                _spotRoot.gameObject.SetActive(false);

            if (_bubbleLabel != null)
                _bubbleLabel.text = "今日完成";
            if (_bubble != null)
            {
                _bubble.SetParent(_root, false);
                _bubble.anchorMin = _bubble.anchorMax = Vector2.zero;
                _bubble.pivot = new Vector2(0.5f, 0f);
                _bubble.anchoredPosition = new Vector2(380f, 118f);
            }
        }

        void LayoutSpot(CampTaskActivityKind kind)
        {
            if (_spotRoot == null)
                return;

            _spotRoot.gameObject.SetActive(true);
            var x = CampTaskActivityCatalog.AnchorX(kind);
            _spotRoot.anchoredPosition = new Vector2(x, 30f);

            if (_bubble != null)
            {
                _bubble.SetParent(_spotRoot, false);
                _bubble.anchorMin = _bubble.anchorMax = new Vector2(0.5f, 1f);
                _bubble.pivot = new Vector2(0.5f, 0f);
                _bubble.anchoredPosition = new Vector2(0f, 8f);
            }

            BuildSpotVisual(kind);
        }

        void BuildSpotVisual(CampTaskActivityKind kind)
        {
            if (_spotRoot == null)
                return;

            for (var i = _spotRoot.childCount - 1; i >= 0; i--)
            {
                var child = _spotRoot.GetChild(i);
                if (child.name == "Bubble")
                    continue;
                if (Application.isPlaying)
                    Destroy(child.gameObject);
            }

            var white = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
            var accent = CampTaskActivityCatalog.Accent(kind);

            switch (kind)
            {
                case CampTaskActivityKind.Fishing:
                    _core = CreatePart(_spotRoot, "Pool", new Vector2(0.5f, 0f), new Vector2(0f, 18f),
                        new Vector2(56f, 22f), accent, white);
                    CreatePart(_spotRoot, "Rod", new Vector2(0.5f, 0f), new Vector2(18f, 36f),
                        new Vector2(4f, 34f), new Color(0.45f, 0.32f, 0.18f, 1f), white);
                    break;

                case CampTaskActivityKind.Farming:
                    _core = CreatePart(_spotRoot, "Bed", new Vector2(0.5f, 0f), new Vector2(0f, 14f),
                        new Vector2(64f, 18f), Darken(accent, 0.12f), white);
                    CreatePart(_spotRoot, "SproutA", new Vector2(0.5f, 0f), new Vector2(-16f, 30f),
                        new Vector2(10f, 16f), accent, white);
                    CreatePart(_spotRoot, "SproutB", new Vector2(0.5f, 0f), new Vector2(12f, 34f),
                        new Vector2(10f, 20f), accent, white);
                    break;

                default:
                    _core = CreatePart(_spotRoot, "Mat", new Vector2(0.5f, 0f), new Vector2(0f, 12f),
                        new Vector2(52f, 16f), new Color(0.55f, 0.38f, 0.22f, 1f), white);
                    CreatePart(_spotRoot, "Aura", new Vector2(0.5f, 0f), new Vector2(0f, 38f),
                        new Vector2(28f, 28f), accent, white);
                    break;
            }

            _glow = CreatePart(_spotRoot, "Glow", new Vector2(0.5f, 0f), new Vector2(0f, 24f),
                new Vector2(78f, 78f), accent, white);
            _glow.transform.SetAsFirstSibling();
        }

        void SetRestVisualActive(bool on)
        {
            if (_restGlow != null)
                _restGlow.gameObject.SetActive(on);
        }

        void SetVisible(bool on)
        {
            _visible = on;
            if (_root != null)
                _root.gameObject.SetActive(on);
        }

        bool TryAttachToCamp()
        {
            var content = ShellBootstrap.Instance?.CampMapContent;
            if (content == null)
                return false;

            if (_root != null)
                return true;

            BuildUi(content);
            SetVisible(false);
            return true;
        }

        void BuildUi(RectTransform campContent)
        {
            var white = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");

            var rootGo = new GameObject("TaskActivityRoot", typeof(RectTransform));
            rootGo.transform.SetParent(campContent, false);
            _root = rootGo.GetComponent<RectTransform>();
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.zero;
            _root.pivot = Vector2.zero;
            _root.anchoredPosition = Vector2.zero;
            _root.sizeDelta = Vector2.zero;

            var spotGo = new GameObject("Spot", typeof(RectTransform));
            spotGo.transform.SetParent(_root, false);
            _spotRoot = spotGo.GetComponent<RectTransform>();
            _spotRoot.anchorMin = _spotRoot.anchorMax = Vector2.zero;
            _spotRoot.pivot = new Vector2(0.5f, 0f);
            _spotRoot.sizeDelta = new Vector2(80f, 80f);

            var bubbleGo = new GameObject("Bubble", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bubbleGo.transform.SetParent(_spotRoot, false);
            _bubble = bubbleGo.GetComponent<RectTransform>();
            _bubble.sizeDelta = new Vector2(92f, 40f);
            bubbleGo.GetComponent<Image>().sprite = white;
            bubbleGo.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.12f, 0.88f);
            bubbleGo.GetComponent<Image>().raycastTarget = false;

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelGo.transform.SetParent(_bubble, false);
            StretchFill(labelGo.GetComponent<RectTransform>(), 4f);
            _bubbleLabel = labelGo.GetComponent<Text>();
            _bubbleLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _bubbleLabel.fontSize = 11;
            _bubbleLabel.fontStyle = FontStyle.Bold;
            _bubbleLabel.alignment = TextAnchor.MiddleCenter;
            _bubbleLabel.color = new Color(0.94f, 0.96f, 0.92f, 1f);
            _bubbleLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            _bubbleLabel.raycastTarget = false;

            var restGo = new GameObject("RestFire", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            restGo.transform.SetParent(_root, false);
            var restRt = restGo.GetComponent<RectTransform>();
            restRt.anchorMin = restRt.anchorMax = Vector2.zero;
            restRt.pivot = new Vector2(0.5f, 0f);
            restRt.anchoredPosition = new Vector2(380f, 32f);
            restRt.sizeDelta = new Vector2(36f, 36f);
            _restGlow = restGo.GetComponent<Image>();
            _restGlow.sprite = white;
            _restGlow.color = new Color(1f, 0.55f, 0.18f, 0.5f);
            _restGlow.raycastTarget = false;
            restGo.SetActive(false);
        }

        static Image CreatePart(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size,
            Color color, Sprite white)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = white;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Color Darken(Color c, float amount) =>
            new Color(
                Mathf.Clamp01(c.r - amount),
                Mathf.Clamp01(c.g - amount),
                Mathf.Clamp01(c.b - amount),
                c.a);

        static string FormatClock(float seconds)
        {
            var total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            var m = total / 60;
            var s = total % 60;
            return $"{m}:{s:00}";
        }

        static void StretchFill(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
