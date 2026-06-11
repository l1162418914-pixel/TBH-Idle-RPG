using TBH.CQ.Gameplay.CampTask;
using TBH.CQ.Platform;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>左营任务运行条：进行中 / 收获 / 休息 / 继续下一项。</summary>
    public sealed class CqCampTaskStrip : MonoBehaviour
    {
        public static CqCampTaskStrip Instance { get; private set; }

        RectTransform _strip;
        Text _label;
        Image _actionBg;
        RectTransform _cancelBtn;
        bool _visible;
        bool _actionReady;
        bool _dragging;
        bool _userMoved;
        Vector2 _dragLocalOffset;
        bool _pendingActionClick;
        Vector2 _pressClient;

        const float DragThreshold = 6f;

        public bool IsVisible => _visible;

        public static CqCampTaskStrip EnsureInstance()
        {
            if (Instance != null)
                return Instance;

            var go = new GameObject(nameof(CqCampTaskStrip));
            DontDestroyOnLoad(go);
            return go.AddComponent<CqCampTaskStrip>();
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
            _visible = false;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Show(string message, bool actionReady)
        {
            _visible = true;
            _actionReady = actionReady;
            gameObject.SetActive(true);
            if (_label != null)
                _label.text = message;
            if (_actionBg != null)
            {
                _actionBg.color = actionReady
                    ? new Color(0.22f, 0.42f, 0.32f, 0.95f)
                    : new Color(0.12f, 0.14f, 0.18f, 0.92f);
            }

            LayoutStrip();
            CqOverlayPassthrough.Refresh();
        }

        public void Hide()
        {
            _visible = false;
            gameObject.SetActive(false);
            CqOverlayPassthrough.Refresh();
        }

        public bool ContainsScreenPoint(Vector2 screenPos)
        {
            if (!_visible || _strip == null)
                return false;
            return RectTransformUtility.RectangleContainsScreenPoint(_strip, screenPos, null);
        }

        public bool HandleInput()
        {
            if (!_visible)
                return false;

            if (WinMouseInput.LeftDown)
            {
                var screen = WinMouseInput.ScreenPosition;
                if (Contains(_cancelBtn, screen))
                {
                    CampTaskSessionService.Instance?.CancelSession();
                    _pendingActionClick = false;
                    _dragging = false;
                    return true;
                }

                if (!ContainsScreenPoint(screen))
                    return false;

                _pendingActionClick = _actionReady;
                _pressClient = WinMouseInput.ClientPosition;
                BeginDrag(_pressClient);
                return true;
            }

            if (WinMouseInput.LeftUp && _pendingActionClick)
            {
                var didDrag = Vector2.Distance(WinMouseInput.ClientPosition, _pressClient) > DragThreshold;
                _pendingActionClick = false;
                _dragging = false;
                if (!didDrag && _actionReady)
                    CampTaskSessionService.Instance?.HandleStripClick();
                return true;
            }

            return _dragging;
        }

        void Update()
        {
            if (!WinMouseInput.IsLeftHeld())
            {
                _dragging = false;
                return;
            }

            if (!_dragging)
                return;

            var client = WinMouseInput.ClientPosition;
            if (_pendingActionClick && Vector2.Distance(client, _pressClient) > DragThreshold)
                _pendingActionClick = false;

            UpdateDrag(client);
        }

        void BuildUi()
        {
            var canvasGo = new GameObject("CampTaskStripCanvas");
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

            var stripGo = new GameObject("Strip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            stripGo.transform.SetParent(canvasGo.transform, false);
            _strip = stripGo.GetComponent<RectTransform>();
            _strip.anchorMin = _strip.anchorMax = new Vector2(0f, 1f);
            _strip.pivot = new Vector2(0f, 1f);
            _strip.sizeDelta = new Vector2(392f, 40f);

            _actionBg = stripGo.GetComponent<Image>();
            _actionBg.sprite = white;
            _actionBg.color = new Color(0.12f, 0.14f, 0.18f, 0.92f);
            stripGo.AddComponent<ShellForceInteractive>();

            var outline = stripGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.45f, 0.72f, 0.55f, 0.85f);
            outline.effectDistance = new Vector2(1f, -1f);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelGo.transform.SetParent(_strip, false);
            var labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = new Vector2(10f, 4f);
            labelRt.offsetMax = new Vector2(-98f, -4f);
            _label = labelGo.GetComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = 13;
            _label.fontStyle = FontStyle.Bold;
            _label.alignment = TextAnchor.MiddleLeft;
            _label.color = new Color(0.92f, 0.96f, 0.9f, 1f);
            _label.raycastTarget = false;

            _cancelBtn = CreateControlButton(_strip, white, "X", new Vector2(-8f, -8f), new Color(0.55f, 0.22f, 0.22f, 0.95f));
        }

        void LayoutStrip()
        {
            if (_strip == null)
                return;
            if (_userMoved)
                return;

            var metrics = ShellBootstrap.Instance != null
                ? ShellBootstrap.Instance.Metrics
                : new ShellMetrics(Screen.width, Screen.height);
            var y = metrics.StripTopY + metrics.SkyHeight + 12f;
            _strip.anchoredPosition = new Vector2(ShellLayout.QuestHudMargin, -y);
        }

        void BeginDrag(Vector2 clientPos)
        {
            if (_strip == null)
                return;

            var rect = ShellUiUtil.RectTransformToScreenRect(_strip);
            _dragLocalOffset = new Vector2(clientPos.x - rect.x, clientPos.y - rect.y);
            _dragging = true;
            _userMoved = true;
        }

        void UpdateDrag(Vector2 client)
        {
            if (_strip == null)
                return;

            var metrics = ShellBootstrap.Instance != null
                ? ShellBootstrap.Instance.Metrics
                : new ShellMetrics(Screen.width, Screen.height);

            var topX = client.x - _dragLocalOffset.x;
            var topY = client.y - _dragLocalOffset.y;
            var maxX = Mathf.Max(0f, metrics.WindowWidth - _strip.sizeDelta.x);
            var maxY = Mathf.Max(0f, metrics.WindowHeight - _strip.sizeDelta.y);
            topX = Mathf.Clamp(topX, 0f, maxX);
            topY = Mathf.Clamp(topY, 0f, maxY);
            _strip.anchoredPosition = new Vector2(topX, -topY);
        }

        static bool Contains(RectTransform rt, Vector2 screenPos) =>
            rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null);

        static RectTransform CreateControlButton(RectTransform parent, Sprite sprite, string text, Vector2 anchoredPos, Color bg)
        {
            var go = new GameObject($"Btn_{text}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(40f, 24f);

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = bg;
            go.AddComponent<ShellForceInteractive>();

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            var labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;
            var label = labelGo.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 12;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.92f, 0.95f, 0.98f, 1f);
            label.text = text;
            label.raycastTarget = false;
            return rt;
        }
    }
}
