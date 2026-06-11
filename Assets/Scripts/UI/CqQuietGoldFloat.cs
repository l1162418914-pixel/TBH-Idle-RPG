using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>战后 Quiet 反馈：金币飘字（不弹 LargeLeft）。</summary>
    public sealed class CqQuietGoldFloat : MonoBehaviour
    {
        const float Duration = 1.1f;

        Text _label;
        float _timer;
        Vector2 _start;
        RectTransform _rt;

        public static void Show(long amount)
        {
            if (amount <= 0)
                return;

            var anchor = ResolveAnchor();
            var go = new GameObject("QuietGoldFloat", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(CqQuietGoldFloat));
            go.transform.SetParent(anchor.parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor.anchorMin;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchor.anchoredPosition + new Vector2(0f, 28f);
            rt.sizeDelta = new Vector2(120f, 28f);

            var label = go.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 16;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.98f, 0.88f, 0.35f, 1f);
            label.raycastTarget = false;
            label.text = $"+{amount}";

            var fx = go.GetComponent<CqQuietGoldFloat>();
            fx._label = label;
            fx._rt = rt;
            fx._start = rt.anchoredPosition;
            fx._timer = Duration;
        }

        static RectTransform ResolveAnchor()
        {
            var dock = CqHudDockMenu.Instance;
            if (dock != null)
            {
                if (dock.CampSide != null && dock.CampSide.gameObject.activeInHierarchy)
                    return dock.CampSide;
                if (dock.MapSide != null && dock.MapSide.gameObject.activeInHierarchy)
                    return dock.MapSide;
            }

            var canvas = Object.FindObjectOfType<Canvas>();
            if (canvas != null)
                return canvas.GetComponent<RectTransform>();

            var fallback = new GameObject("QuietGoldFloatFallback", typeof(RectTransform)).GetComponent<RectTransform>();
            return fallback;
        }

        void Update()
        {
            _timer -= Time.deltaTime;
            if (_rt != null)
                _rt.anchoredPosition = _start + new Vector2(0f, (1f - _timer / Duration) * 36f);

            if (_label != null)
            {
                var a = Mathf.Clamp01(_timer / (Duration * 0.35f));
                var c = _label.color;
                c.a = a;
                _label.color = c;
            }

            if (_timer <= 0f)
                Destroy(gameObject);
        }
    }
}
