using TBH.CQ.Camp;
using TBH.CQ.Platform;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>HudDock 菜单占位面板（地图 / 背包 / 设置）。</summary>
    public sealed class CqHudPanelStub : MonoBehaviour
    {
        public static CqHudPanelStub Instance { get; private set; }

        RectTransform _panel;
        RectTransform _closeRt;
        RectTransform _titleRt;
        Text _titleLabel;
        Text _bodyLabel;
        CqHudMenuId? _current;
        bool _hasOpenAnchor;
        RectInt _openAnchorClientRect;
        bool _open;
        bool _dragging;
        Vector2 _dragLastClient;
        Vector2 _panelDragOffset;
        CqWindowSpawnGroup _spawnGroup = CqWindowSpawnGroup.AutoByAnchor;

        public bool IsOpen => _open;
        public CqHudMenuId? CurrentMenu => _current;

        public static CqHudPanelStub EnsureInstance()
        {
            if (Instance != null)
                return Instance;

            var go = new GameObject(nameof(CqHudPanelStub));
            DontDestroyOnLoad(go);
            return go.AddComponent<CqHudPanelStub>();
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

        public void Toggle(CqHudMenuId menuId)
        {
            if (_open && _current == menuId)
                Close();
            else
                Open(menuId);
        }

        public void Open(CqHudMenuId menuId)
        {
            OpenAtClientRect(menuId, default);
        }

        public void OpenAtClientRect(CqHudMenuId menuId, RectInt anchorClientRect)
        {
            if (menuId == CqHudMenuId.Build)
                return;
            CqBuildSession.Instance?.CloseAll();
            _openAnchorClientRect = anchorClientRect;
            _hasOpenAnchor = anchorClientRect.width > 0 && anchorClientRect.height > 0;
            _current = menuId;
            _spawnGroup = CqWindowSpawnConfig.ResolveHudStubGroup(menuId);
            _open = true;
            _dragging = false;
            _panelDragOffset = Vector2.zero;
            ApplyContent(menuId);
            gameObject.SetActive(true);
            LayoutPanel();
            CqOverlayPassthrough.Refresh();
            CqStandaloneDiag.Write($"[HudPanel] open {menuId} (stub)");
        }

        public void Close()
        {
            _open = false;
            _hasOpenAnchor = false;
            _dragging = false;
            _current = null;
            gameObject.SetActive(false);
            CampHudMenuDispatch.ClearActiveMenu();
            CqOverlayPassthrough.Refresh();
            CqStandaloneDiag.Write("[HudPanel] close");
        }

        void Update()
        {
            if (!_open)
                return;

            if (_dragging)
            {
                if (!WinMouseInput.IsLeftHeld())
                    _dragging = false;
                else
                {
                    var client = WinMouseInput.ClientPosition;
                    var delta = client - _dragLastClient;
                    _dragLastClient = client;
                    _panelDragOffset += new Vector2(delta.x, -delta.y);
                }
            }
            else if (WinMouseInput.LeftDown)
            {
                var screen = WinMouseInput.ScreenPosition;
                if (_titleRt != null &&
                    RectTransformUtility.RectangleContainsScreenPoint(_titleRt, screen, null) &&
                    (_closeRt == null || !RectTransformUtility.RectangleContainsScreenPoint(_closeRt, screen, null)))
                {
                    _dragging = true;
                    _dragLastClient = WinMouseInput.ClientPosition;
                }
            }

            LayoutPanel();
        }

        public bool TryCloseOnEsc()
        {
            if (!_open)
                return false;
            Close();
            return true;
        }

        public bool ContainsScreenPoint(Vector2 screenPos)
        {
            if (!_open || _panel == null)
                return false;
            return RectTransformUtility.RectangleContainsScreenPoint(_panel, screenPos, null);
        }

        public bool TryGetPanelClientRect(out RectInt rect)
        {
            if (!_open || _panel == null)
            {
                rect = default;
                return false;
            }

            rect = ShellUiUtil.RectTransformToScreenRect(_panel);
            return rect.width > 0 && rect.height > 0;
        }

        public bool TryHandleDesktopClick(Vector2 screenPos)
        {
            if (!_open || !WinMouseInput.LeftDown || _closeRt == null)
                return false;
            if (!RectTransformUtility.RectangleContainsScreenPoint(_closeRt, screenPos, null))
                return false;
            Close();
            return true;
        }

        void ApplyContent(CqHudMenuId menuId)
        {
            switch (menuId)
            {
                case CqHudMenuId.Map:
                    _titleLabel.text = "出征地图";
                    _bodyLabel.text =
                        "草原 · 可出征（占位）\n" +
                        "森林 · 未解锁\n\n" +
                        "（MapService / ExpeditionService 待接）";
                    break;
                case CqHudMenuId.Bag:
                    _titleLabel.text = "大营背包";
                    _bodyLabel.text =
                        "26 / 50 格（占位）\n\n" +
                        "安全箱 / 外露格\n" +
                        "（InventoryService 待接）";
                    break;
                default:
                    _titleLabel.text = "设置";
                    _bodyLabel.text =
                        "音量 · 占位\n" +
                        "语言 · 占位\n\n" +
                        "（SettingsService 待接）\n" +
                        "桌面模式：Esc 关闭面板";
                    break;
            }
        }

        void BuildUi()
        {
            var canvasGo = new GameObject("HudMenuPanelCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 315;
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
            _panel.sizeDelta = new Vector2(300f, 200f);

            var panelImg = panelGo.GetComponent<Image>();
            panelImg.sprite = white;
            panelImg.color = new Color(0.09f, 0.09f, 0.12f, 0.98f);
            panelGo.AddComponent<ShellForceInteractive>();

            var outline = panelGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.55f, 0.65f, 0.75f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);

            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            titleGo.transform.SetParent(_panel, false);
            _titleRt = titleGo.GetComponent<RectTransform>();
            _titleRt.anchorMin = new Vector2(0f, 1f);
            _titleRt.anchorMax = new Vector2(1f, 1f);
            _titleRt.pivot = new Vector2(0.5f, 1f);
            _titleRt.offsetMin = new Vector2(12f, -36f);
            _titleRt.offsetMax = new Vector2(-12f, -4f);
            _titleLabel = titleGo.GetComponent<Text>();
            _titleLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _titleLabel.fontSize = 17;
            _titleLabel.fontStyle = FontStyle.Bold;
            _titleLabel.alignment = TextAnchor.MiddleLeft;
            _titleLabel.color = Color.white;
            _titleLabel.raycastTarget = false;

            var bodyGo = new GameObject("Body", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            bodyGo.transform.SetParent(_panel, false);
            var bodyRt = bodyGo.GetComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(14f, 14f);
            bodyRt.offsetMax = new Vector2(-14f, -44f);
            _bodyLabel = bodyGo.GetComponent<Text>();
            _bodyLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _bodyLabel.fontSize = 14;
            _bodyLabel.alignment = TextAnchor.UpperLeft;
            _bodyLabel.color = new Color(0.88f, 0.88f, 0.92f, 1f);
            _bodyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            _bodyLabel.raycastTarget = false;

            var closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(_panel, false);
            _closeRt = closeGo.GetComponent<RectTransform>();
            _closeRt.anchorMin = _closeRt.anchorMax = new Vector2(1f, 1f);
            _closeRt.pivot = new Vector2(1f, 1f);
            _closeRt.anchoredPosition = new Vector2(-8f, -8f);
            _closeRt.sizeDelta = new Vector2(26f, 26f);
            closeGo.GetComponent<Image>().sprite = white;
            closeGo.GetComponent<Image>().color = new Color(0.75f, 0.28f, 0.28f, 1f);
            closeGo.GetComponent<Button>().onClick.AddListener(Close);
            closeGo.AddComponent<ShellForceInteractive>();

            var xGo = new GameObject("X", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            xGo.transform.SetParent(closeGo.transform, false);
            StretchFill(xGo.GetComponent<RectTransform>());
            var xLabel = xGo.GetComponent<Text>();
            xLabel.text = "×";
            xLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            xLabel.fontSize = 20;
            xLabel.alignment = TextAnchor.MiddleCenter;
            xLabel.color = Color.white;
            xLabel.raycastTarget = false;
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

            _panel.anchoredPosition = anchored + _panelDragOffset;
        }

        static void StretchFill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
