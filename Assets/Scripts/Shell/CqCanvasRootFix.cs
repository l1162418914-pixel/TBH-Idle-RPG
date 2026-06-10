using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.Shell
{
    /// <summary>每帧确保 Overlay Canvas 铺满屏幕（Edit / Play 均生效）。</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Canvas))]
    public sealed class CqCanvasRootFix : MonoBehaviour
    {
        RectTransform _rt;

        void OnEnable() => Apply();

        void LateUpdate() => Apply();

        void Apply()
        {
            if (_rt == null)
                _rt = GetComponent<RectTransform>();
            if (_rt == null)
                return;

            var canvas = GetComponent<Canvas>();
            if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                // Overlay Canvas 由 Unity 自动匹配屏幕，只拉满锚点即可
            }

            _rt.localScale = Vector3.one;
            _rt.anchorMin = Vector2.zero;
            _rt.anchorMax = Vector2.one;
            _rt.pivot = new Vector2(0.5f, 0.5f);
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
