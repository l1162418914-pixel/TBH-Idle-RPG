using TBH.CQ.Platform;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>基础版任务面板占位。CqModules.Quests=false 时由 QuestService 弹出。</summary>
    public sealed class CqQuestPanelStub : MonoBehaviour
    {
        public static CqQuestPanelStub Instance { get; private set; }

        RectTransform _panel;
        RectTransform _closeRt;
        RectTransform _titleRt;
        Button _closeBtn;
        Text _bodyLabel;
        bool _open;
        bool _dragging;
        Vector2 _dragLastClient;
        Vector2 _panelDragOffset;

        public bool IsOpen => _open;

        public static CqQuestPanelStub EnsureInstance()
        {
            if (Instance != null)
                return Instance;

            var go = new GameObject(nameof(CqQuestPanelStub));
            DontDestroyOnLoad(go);
            return go.AddComponent<CqQuestPanelStub>();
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

        public void Toggle()
        {
            if (_open)
                Close();
            else
                Open();
        }

        public void Open()
        {
            _open = true;
            _dragging = false;
            gameObject.SetActive(true);
            LayoutPanel();
            CqOverlayPassthrough.Refresh();
            CqStandaloneDiag.Write("[QuestPanel] open (stub)");
        }

        public void SetBodyText(string text)
        {
            if (_bodyLabel != null && !string.IsNullOrEmpty(text))
                _bodyLabel.text = text;
        }

        public void Close()
        {
            _open = false;
            _dragging = false;
            gameObject.SetActive(false);
            CqOverlayPassthrough.Refresh();
            CqStandaloneDiag.Write("[QuestPanel] close");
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

        void BuildUi()
        {
            var canvasGo = new GameObject("QuestPanelCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 310;
            canvasGo.AddComponent<GraphicRaycaster>();
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            canvasGo.AddComponent<CqCanvasRootFix>();

            var white = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");

            var rootGo = new GameObject("Root", typeof(RectTransform));
            rootGo.transform.SetParent(canvasGo.transform, false);
            var root = rootGo.GetComponent<RectTransform>();
            StretchFill(root);

            var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelGo.transform.SetParent(root, false);
            _panel = panelGo.GetComponent<RectTransform>();
            _panel.anchorMin = _panel.anchorMax = new Vector2(1f, 1f);
            _panel.pivot = new Vector2(1f, 1f);
            _panel.sizeDelta = new Vector2(320f, 168f);

            var panelImg = panelGo.GetComponent<Image>();
            panelImg.sprite = white;
            panelImg.color = new Color(0.1f, 0.1f, 0.13f, 0.98f);
            panelGo.AddComponent<ShellForceInteractive>();

            var outline = panelGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.45f, 0.75f, 1f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);

            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            titleGo.transform.SetParent(_panel, false);
            _titleRt = titleGo.GetComponent<RectTransform>();
            _titleRt.anchorMin = new Vector2(0f, 1f);
            _titleRt.anchorMax = new Vector2(1f, 1f);
            _titleRt.pivot = new Vector2(0.5f, 1f);
            _titleRt.anchoredPosition = Vector2.zero;
            _titleRt.sizeDelta = new Vector2(-24f, 32f);
            _titleRt.offsetMin = new Vector2(12f, -36f);
            _titleRt.offsetMax = new Vector2(-12f, -4f);
            var title = titleGo.GetComponent<Text>();
            title.text = "任务";
            title.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            title.fontSize = 17;
            title.fontStyle = FontStyle.Bold;
            title.alignment = TextAnchor.MiddleLeft;
            title.color = Color.white;
            title.raycastTarget = false;

            var bodyGo = new GameObject("Body", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            bodyGo.transform.SetParent(_panel, false);
            var bodyRt = bodyGo.GetComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(14f, 14f);
            bodyRt.offsetMax = new Vector2(-14f, -44f);
            var body = bodyGo.GetComponent<Text>();
            _bodyLabel = body;
            body.text = "击败怪物 (254/500)\n\n（任务系统待实现）";
            body.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            body.fontSize = 14;
            body.alignment = TextAnchor.UpperLeft;
            body.color = new Color(0.88f, 0.88f, 0.92f, 1f);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.raycastTarget = false;

            var closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(_panel, false);
            _closeRt = closeGo.GetComponent<RectTransform>();
            _closeRt.anchorMin = _closeRt.anchorMax = new Vector2(1f, 1f);
            _closeRt.pivot = new Vector2(1f, 1f);
            _closeRt.anchoredPosition = new Vector2(-8f, -8f);
            _closeRt.sizeDelta = new Vector2(26f, 26f);
            closeGo.GetComponent<Image>().sprite = white;
            closeGo.GetComponent<Image>().color = new Color(0.75f, 0.28f, 0.28f, 1f);
            _closeBtn = closeGo.GetComponent<Button>();
            _closeBtn.onClick.AddListener(Close);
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

            var margin = ShellLayout.QuestHudMargin;
            var hudH = ShellLayout.QuestHudHeight;
            _panel.anchoredPosition = new Vector2(-margin, -(margin + hudH + 8f)) + _panelDragOffset;
        }

        static void StretchFill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
