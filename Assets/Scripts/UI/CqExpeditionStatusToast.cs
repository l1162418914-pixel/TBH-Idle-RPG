using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>远征挂机状态（Hud 上方，循环中常驻）。</summary>
    public static class CqExpeditionStatusToast
    {
        static Text _label;
        static float _hideTimer;
        static bool _sticky;

        public static void Show(string message, float duration = 2.5f)
        {
            if (string.IsNullOrEmpty(message))
                return;

            _sticky = false;
            EnsureLabel();
            if (_label == null)
                return;

            _label.text = message;
            _label.gameObject.SetActive(true);
            _hideTimer = duration;
        }

        /// <summary>挂机循环中持续显示，直到 ClearSticky。</summary>
        public static void ShowSticky(string message)
        {
            if (string.IsNullOrEmpty(message))
                return;

            _sticky = true;
            EnsureLabel();
            if (_label == null)
                return;

            _label.text = message;
            _label.gameObject.SetActive(true);
        }

        public static void ClearSticky()
        {
            _sticky = false;
            _hideTimer = 0f;
            if (_label != null)
                _label.gameObject.SetActive(false);
        }

        public static void Tick()
        {
            if (_label == null || !_label.gameObject.activeInHierarchy || _sticky)
                return;

            _hideTimer -= Time.deltaTime;
            if (_hideTimer <= 0f)
                _label.gameObject.SetActive(false);
        }

        static void EnsureLabel()
        {
            if (_label != null)
                return;

            var dock = CqHudDockMenu.Instance;
            if (dock == null)
                return;

            var parent = dock.MapSide != null ? dock.MapSide : dock.transform;
            var go = new GameObject("ExpeditionStatus", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(0f, 6f);
            rt.sizeDelta = new Vector2(240f, 22f);

            _label = go.GetComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = 13;
            _label.fontStyle = FontStyle.Bold;
            _label.alignment = TextAnchor.MiddleRight;
            _label.color = new Color(0.98f, 0.9f, 0.55f, 1f);
            _label.raycastTarget = false;
            go.SetActive(false);
        }
    }
}
