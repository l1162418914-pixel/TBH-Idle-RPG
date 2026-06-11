using TBH.CQ.UI;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.Camp
{
    /// <summary>脚下绿/红占格预览。</summary>
    public sealed class CqBuildGridOverlay : MonoBehaviour
    {
        const float TileHeight = 14f;

        static readonly Color Ok = new(0.18f, 0.92f, 0.32f, 0.55f);
        static readonly Color Bad = new(0.92f, 0.22f, 0.18f, 0.55f);

        readonly System.Collections.Generic.List<Image> _pool = new();

        public static CqBuildGridOverlay EnsureUnder(RectTransform mapContent)
        {
            var existing = mapContent.Find("BuildGridOverlay");
            if (existing != null)
                return existing.GetComponent<CqBuildGridOverlay>();

            var go = new GameObject("BuildGridOverlay", typeof(RectTransform));
            go.transform.SetParent(mapContent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            return go.AddComponent<CqBuildGridOverlay>();
        }

        public void ShowFootprint(int gridLeft, int gridWidth, bool canPlace)
        {
            EnsurePool(gridWidth);
            var color = canPlace ? Ok : Bad;
            for (var i = 0; i < gridWidth; i++)
            {
                var img = _pool[i];
                img.gameObject.SetActive(true);
                img.color = color;
                var rt = img.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2((gridLeft + i) * CqCampGrid.CellWidth, CqCampGrid.GroundY);
                rt.sizeDelta = new Vector2(CqCampGrid.CellWidth - 2f, TileHeight);
            }

            for (var i = gridWidth; i < _pool.Count; i++)
                _pool[i].gameObject.SetActive(false);
        }

        public void Hide()
        {
            foreach (var img in _pool)
            {
                if (img != null)
                    img.gameObject.SetActive(false);
            }
        }

        void EnsurePool(int count)
        {
            CqMapVisualFactory.EnsureSprite();
            var white = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
            while (_pool.Count < count)
            {
                var go = new GameObject($"Tile_{_pool.Count}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(transform, false);
                var img = go.GetComponent<Image>();
                img.sprite = white;
                img.raycastTarget = false;
                _pool.Add(img);
            }
        }
    }
}
