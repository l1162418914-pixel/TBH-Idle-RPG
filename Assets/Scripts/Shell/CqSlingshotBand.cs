using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.Shell
{
    /// <summary>
    /// 弹弓拖拽时的棕色瞄准线（Shell 级 FX，与单位 Presenter 分离）。
    /// 后续可替换为 ICqSlingshotBandPresenter 或粒子轨迹，逻辑仍在 CqShellController。
    /// </summary>
    public sealed class CqSlingshotBand
    {
        Image _line;
        RectTransform _lineRt;

        public void Ensure(Transform overlayRoot)
        {
            if (_line != null)
                return;

            var go = new GameObject("SlingshotBand", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(overlayRoot, false);
            _lineRt = go.GetComponent<RectTransform>();
            _line = go.GetComponent<Image>();
            _line.color = new Color(0.42f, 0.28f, 0.14f, 0.9f);
            _line.raycastTarget = false;
            var sprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
            if (sprite != null)
                _line.sprite = sprite;
            Hide();
        }

        public void UpdateBand(Vector2 anchor, Vector2 unitBottom, float width = 4f)
        {
            if (_lineRt == null)
                return;

            var from = anchor + new Vector2(0f, -4f);
            var to = unitBottom + new Vector2(0f, -4f);
            var delta = to - from;
            var len = delta.magnitude;
            if (len < 2f)
            {
                Hide();
                return;
            }

            _lineRt.gameObject.SetActive(true);
            _lineRt.anchorMin = new Vector2(0f, 1f);
            _lineRt.anchorMax = new Vector2(0f, 1f);
            _lineRt.pivot = new Vector2(0.5f, 0.5f);
            _lineRt.sizeDelta = new Vector2(len, width);
            _lineRt.anchoredPosition = (from + to) * 0.5f;
            var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            _lineRt.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void Hide()
        {
            if (_lineRt != null)
                _lineRt.gameObject.SetActive(false);
        }
    }
}
