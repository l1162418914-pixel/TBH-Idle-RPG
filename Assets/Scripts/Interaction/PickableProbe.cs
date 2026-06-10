using TBH.CQ.Platform;
using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Interaction
{
    /// <summary>每帧 polling hover。对标 pickable_probe.gd。</summary>
    [DefaultExecutionOrder(-20)]
    public sealed class PickableProbe : MonoBehaviour
    {
        public static PickableProbe Instance { get; private set; }

        CqPickable _hovered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null)
                return;
            var go = new GameObject(nameof(PickableProbe));
            DontDestroyOnLoad(go);
            go.AddComponent<PickableProbe>();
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

        void Update()
        {
            if (MapPanController.Instance != null && MapPanController.Instance.IsMapPanActive)
            {
                ClearHover();
                return;
            }

            if (CqShellController.Instance != null && CqShellController.Instance.IsGlobalDragActive())
            {
                ClearHover();
                return;
            }

            UpdateHover();
        }

        public CqPickable GetHovered() => _hovered;

        /// <summary>供 CqStripInput 在同一帧点击前刷新悬停。</summary>
        public void RefreshHoverNow()
        {
            if (CqShellController.Instance != null && CqShellController.Instance.IsGlobalDragActive())
            {
                ClearHover();
                return;
            }
            UpdateHover();
        }

        public RectInt? GetHoveredRect() =>
            _hovered != null ? _hovered.GetHitRectScreen() : null;

        void UpdateHover()
        {
            var client = WinMouseInput.ClientPosition;
            CqPickable best = null;
            var bestZ = int.MinValue;

            foreach (var pick in PickableRegistry.All)
            {
                if (pick == null || !pick.isActiveAndEnabled)
                    continue;
                var rect = pick.GetHitRectScreen();
                if (client.x < rect.x || client.x >= rect.xMax ||
                    client.y < rect.y || client.y >= rect.yMax)
                    continue;
                var z = pick.GetHoverPriority();
                if (z >= bestZ)
                {
                    bestZ = z;
                    best = pick;
                }
            }

            SetHovered(best);
        }

        void ClearHover() => SetHovered(null);

        void SetHovered(CqPickable node)
        {
            if (_hovered == node)
                return;
            _hovered?.SetHovered(false);
            _hovered = node;
            _hovered?.SetHovered(true);
        }
    }
}
