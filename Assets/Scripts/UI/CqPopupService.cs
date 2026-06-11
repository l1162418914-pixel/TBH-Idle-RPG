using TBH.CQ.Camp;
using TBH.CQ.Interaction;
using TBH.CQ.Platform;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>弹窗开关。对标 Godot main.gd _toggle_popup / cq_popup.gd。</summary>
    public sealed class CqPopupService : MonoBehaviour
    {
        public static CqPopupService Instance { get; private set; }

        CqPopupController _popup;
        CqPickable _source;
        int _lastToggleFrame = -1;
        int _lastToggleId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null)
                return;
            var go = new GameObject(nameof(CqPopupService));
            DontDestroyOnLoad(go);
            go.AddComponent<CqPopupService>();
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
            if (Instance == this)
                Instance = null;
        }

        public bool IsOpen => _popup != null && _popup.IsOpen;

        public bool IsPointerOverPopup(Vector2 screenPos) =>
            _popup != null && _popup.ContainsScreenPoint(screenPos);

        public bool TryHandleDesktopClick(Vector2 screenPos) =>
            _popup != null && _popup.TryHandleDesktopClick(screenPos);

        public bool TryGetPanelClientRect(out RectInt rect)
        {
            if (_popup != null)
                return _popup.TryGetPanelClientRect(out rect);

            rect = default;
            return false;
        }

        public CqPickable CurrentSource => _source;

        public void SetBodyText(string text) => _popup?.SetBodyText(text);

        public void EnsureBuilt()
        {
            if (_popup != null)
                return;

            var overlayGo = new GameObject("PopupCanvas");
            DontDestroyOnLoad(overlayGo);
            var canvas = overlayGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            overlayGo.AddComponent<GraphicRaycaster>();
            var scaler = overlayGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            overlayGo.AddComponent<CqCanvasRootFix>();

            var built = CqPopupBuilder.Build(canvas.transform, canvas);
            _popup = built.Root.gameObject.AddComponent<CqPopupController>();
            _popup.Initialize(built, canvas);
        }

        public void ToggleFrom(CqPickable pickable)
        {
            ToggleFrom(pickable, BuildCursorAnchorClientRect());
        }

        public void ToggleFrom(CqPickable pickable, RectInt anchorClientRect)
        {
            if (pickable == null)
                return;

            EnsureBuilt();

            var frame = Time.frameCount;
            var id = pickable.GetInstanceID();
            if (_lastToggleFrame == frame && _lastToggleId == id)
                return;
            _lastToggleFrame = frame;
            _lastToggleId = id;

            if (_source == pickable && IsOpen)
            {
                Close();
                return;
            }

            _source = pickable;
            pickable.SetHovered(false);

            if (CqShellController.Instance != null &&
                CqShellController.Instance.IsTrackingPickable(pickable))
            {
                CqStandaloneDiag.Write($"[Popup] blocked drag {pickable.name}");
                return;
            }

            _popup?.OpenFor(pickable, anchorClientRect);
        }

        /// <summary>始终打开（滚屏 / Hud 链建筑用，非 toggle）。</summary>
        public void OpenFrom(CqPickable pickable)
        {
            OpenFrom(pickable, default);
        }

        public void OpenFrom(CqPickable pickable, RectInt anchorClientRect)
        {
            if (pickable == null)
                return;

            EnsureBuilt();

            if (_source == pickable && IsOpen)
                return;

            if (IsOpen)
                Close();

            _source = pickable;
            pickable.SetHovered(false);

            if (CqShellController.Instance != null &&
                CqShellController.Instance.IsTrackingPickable(pickable))
            {
                CqStandaloneDiag.Write($"[Popup] blocked drag {pickable.name}");
                return;
            }

            _popup?.OpenFor(pickable, anchorClientRect);
        }

        public void Close()
        {
            _popup?.Close();
            _source = null;
            CampHudMenuDispatch.ClearActiveMenu();
        }

        public bool TryCloseOnEsc()
        {
            if (!IsOpen)
                return false;
            Close();
            return true;
        }

        static RectInt BuildCursorAnchorClientRect()
        {
            var client = WinMouseInput.ClientPosition;
            const int size = 6;
            var x = Mathf.RoundToInt(client.x) - size / 2;
            var y = Mathf.RoundToInt(client.y) - size / 2;
            return new RectInt(x, y, size, size);
        }
    }
}
