using TBH.CQ.Camp;
using TBH.CQ.Gameplay;
using TBH.CQ.Platform;
using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>建造目录面板：选类型、看价格。</summary>
    public sealed class CqBuildPanel : MonoBehaviour
    {
        public static CqBuildPanel Instance { get; private set; }

        RectTransform _panel;
        RectTransform _closeRt;
        readonly System.Collections.Generic.List<RectTransform> _rowRts = new();
        bool _hasOpenAnchor;
        RectInt _openAnchorClientRect;
        CqWindowSpawnGroup _spawnGroup = CqWindowSpawnGroup.TopRight;
        bool _open;

        public bool IsOpen => _open;

        public static CqBuildPanel EnsureInstance()
        {
            if (Instance != null)
                return Instance;
            var go = new GameObject(nameof(CqBuildPanel));
            DontDestroyOnLoad(go);
            return go.AddComponent<CqBuildPanel>();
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
            BuildUi();
            gameObject.SetActive(false);
            _open = false;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Open()
        {
            _hasOpenAnchor = false;
            _spawnGroup = CqWindowSpawnConfig.BuildPanelGroup;
            _open = true;
            gameObject.SetActive(true);
            LayoutPanel();
            RefreshAffordability();
            CqOverlayPassthrough.Refresh();
        }

        public void OpenAtClientRect(RectInt anchorClientRect)
        {
            _openAnchorClientRect = anchorClientRect;
            _hasOpenAnchor = anchorClientRect.width > 0 && anchorClientRect.height > 0;
            _spawnGroup = CqWindowSpawnConfig.BuildPanelGroup;
            _open = true;
            gameObject.SetActive(true);
            LayoutPanel();
            RefreshAffordability();
            CqOverlayPassthrough.Refresh();
        }

        public void Close()
        {
            _open = false;
            _hasOpenAnchor = false;
            gameObject.SetActive(false);
            CqOverlayPassthrough.Refresh();
        }

        public bool ContainsScreenPoint(Vector2 screenPos)
        {
            if (!_open || _panel == null)
                return false;
            return RectTransformUtility.RectangleContainsScreenPoint(_panel, screenPos, null);
        }

        public bool HandleInput()
        {
            if (!_open)
                return false;

            var screen = WinMouseInput.ScreenPosition;
            if (!WinMouseInput.LeftDown)
                return false;

            if (TryCloseClick(screen))
                return true;

            for (var i = 0; i < PlaceableBuildingCatalog.All.Count && i < _rowRts.Count; i++)
            {
                var row = _rowRts[i];
                if (row == null)
                    continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(row, screen, null))
                    continue;
                var entry = PlaceableBuildingCatalog.All[i];
                CqBuildSession.EnsureInstance().SelectBuilding(entry.Id);
                return true;
            }

            if (!ContainsScreenPoint(screen))
            {
                CqBuildSession.EnsureInstance().CloseAll();
                return true;
            }

            return true;
        }

        bool TryCloseClick(Vector2 screenPos)
        {
            if (_closeRt == null || !WinMouseInput.LeftDown)
                return false;
            if (!RectTransformUtility.RectangleContainsScreenPoint(_closeRt, screenPos, null))
                return false;
            CqBuildSession.EnsureInstance().CloseAll();
            return true;
        }

        public void RefreshAffordability()
        {
            long gold = 0;
            if (CqModules.GameState)
            {
                var gs = Object.FindObjectOfType<GameStateService>();
                if (gs != null)
                    gold = gs.Gold;
            }

            for (var i = 0; i < PlaceableBuildingCatalog.All.Count && i < _rowRts.Count; i++)
            {
                var entry = PlaceableBuildingCatalog.All[i];
                var label = _rowRts[i].GetComponentInChildren<Text>();
                if (label == null)
                    continue;
                var afford = gold >= entry.PlaceCost;
                label.color = afford ? new Color(0.92f, 0.92f, 0.96f, 1f) : new Color(0.72f, 0.52f, 0.52f, 1f);
            }
        }

        /// <summary>Shell 布局变化时重锚（Hud 上移后建造面板跟随）。</summary>
        public void Relayout()
        {
            if (!_open)
                return;
            LayoutPanel();
        }

        void BuildUi()
        {
            var canvasGo = new GameObject("BuildPanelCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 305;
            canvasGo.AddComponent<GraphicRaycaster>();
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            canvasGo.AddComponent<CqCanvasRootFix>();

            var white = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");

            var rootGo = new GameObject("Root", typeof(RectTransform));
            rootGo.transform.SetParent(canvasGo.transform, false);
            StretchFill(rootGo.GetComponent<RectTransform>());

            var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelGo.transform.SetParent(rootGo.transform, false);
            _panel = panelGo.GetComponent<RectTransform>();
            _panel.anchorMin = _panel.anchorMax = new Vector2(1f, 0f);
            _panel.pivot = new Vector2(1f, 0f);
            _panel.sizeDelta = new Vector2(ShellLayout.HudWidth, 0f);

            var panelImg = panelGo.GetComponent<Image>();
            panelImg.sprite = white;
            panelImg.color = new Color(0.08f, 0.1f, 0.12f, 0.96f);
            panelGo.AddComponent<ShellForceInteractive>();

            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            titleGo.transform.SetParent(_panel, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = Vector2.zero;
            titleRt.sizeDelta = new Vector2(-16f, 34f);
            titleRt.offsetMin = new Vector2(8f, -38f);
            titleRt.offsetMax = new Vector2(-8f, -4f);
            var title = titleGo.GetComponent<Text>();
            title.text = "建造";
            title.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            title.fontSize = 18;
            title.fontStyle = FontStyle.Bold;
            title.alignment = TextAnchor.MiddleLeft;
            title.color = Color.white;
            title.raycastTarget = false;

            var hintGo = new GameObject("Hint", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            hintGo.transform.SetParent(_panel, false);
            var hintRt = hintGo.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0f, 1f);
            hintRt.anchorMax = new Vector2(1f, 1f);
            hintRt.pivot = new Vector2(0.5f, 1f);
            hintRt.anchoredPosition = new Vector2(0f, -38f);
            hintRt.sizeDelta = new Vector2(-16f, 18f);
            var hint = hintGo.GetComponent<Text>();
            hint.text = "左键放置 · 右键取消";
            hint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hint.fontSize = 11;
            hint.alignment = TextAnchor.MiddleLeft;
            hint.color = new Color(0.65f, 0.72f, 0.78f, 1f);
            hint.raycastTarget = false;

            var listGo = new GameObject("List", typeof(RectTransform));
            listGo.transform.SetParent(_panel, false);
            var listRt = listGo.GetComponent<RectTransform>();
            listRt.anchorMin = Vector2.zero;
            listRt.anchorMax = Vector2.one;
            listRt.offsetMin = new Vector2(8f, 8f);
            listRt.offsetMax = new Vector2(-8f, -62f);

            const float rowH = 44f;
            var y = 0f;
            foreach (var entry in PlaceableBuildingCatalog.All)
            {
                var row = CreateRow(listRt, white, entry, y, rowH);
                _rowRts.Add(row);
                y += rowH + 6f;
            }

            _panel.sizeDelta = new Vector2(ShellLayout.HudWidth, 62f + y + 8f);

            var closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(_panel, false);
            _closeRt = closeGo.GetComponent<RectTransform>();
            _closeRt.anchorMin = _closeRt.anchorMax = new Vector2(1f, 1f);
            _closeRt.pivot = new Vector2(1f, 1f);
            _closeRt.anchoredPosition = new Vector2(-6f, -6f);
            _closeRt.sizeDelta = new Vector2(24f, 24f);
            closeGo.GetComponent<Image>().sprite = white;
            closeGo.GetComponent<Image>().color = new Color(0.7f, 0.25f, 0.25f, 1f);
            closeGo.GetComponent<Button>().onClick.AddListener(() => CqBuildSession.EnsureInstance().CloseAll());
            closeGo.AddComponent<ShellForceInteractive>();
        }

        void LayoutPanel()
        {
            if (_panel == null)
                return;
            var panelW = _panel.sizeDelta.x;
            var panelH = _panel.sizeDelta.y;
            var topLeftClient = CqPanelSpawnUtil.ResolveTopCornerClientTopLeft(
                panelW,
                _openAnchorClientRect,
                _hasOpenAnchor,
                Screen.width,
                _spawnGroup);
            var topLeftScreen = WinClientArea.ClientToUnityScreen(topLeftClient);
            var anchored = new Vector2(
                topLeftScreen.x + panelW - Screen.width,
                topLeftScreen.y - panelH);
            _panel.anchoredPosition = anchored;
            RefreshAffordability();
        }

        static RectTransform CreateRow(RectTransform parent, Sprite white, PlaceableBuildingCatalog.Entry entry, float y, float h)
        {
            var go = new GameObject($"Row_{entry.Id}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -y);
            rt.sizeDelta = new Vector2(0f, h);
            go.GetComponent<Image>().sprite = white;
            go.GetComponent<Image>().color = new Color(0.14f, 0.16f, 0.2f, 1f);
            go.AddComponent<ShellForceInteractive>();

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            StretchFill(labelGo.GetComponent<RectTransform>(), 10f, 4f);
            var label = labelGo.GetComponent<Text>();
            label.text = $"{entry.Title}  ·  {entry.PlaceCost} 金\n占格 {entry.GridWidth}";
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 13;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = Color.white;
            label.raycastTarget = false;
            return rt;
        }

        static void StretchFill(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
