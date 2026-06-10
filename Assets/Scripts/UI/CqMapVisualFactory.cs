using TBH.CQ.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>营地建筑 / 单位占位造型（非正式美术，但避免纯色方块）。</summary>
    public static class CqMapVisualFactory
    {
        static Sprite _white;

        public struct UnitStyle
        {
            public Color Body;
            public Color Skin;
            public Color Accent;
            public bool Bow;
            public bool Cape;
        }

        public struct BuildingStyle
        {
            public Color Wall;
            public Color Roof;
            public Color Trim;
        }

        public static void EnsureSprite()
        {
            if (_white != null)
                return;
            _white = Resources.GetBuiltinResource<Sprite>("UI/Skin/Background.psd")
                     ?? Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
            if (_white == null)
            {
                var tex = Texture2D.whiteTexture;
                _white = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
        }

        public static RectTransform BuildUnit(Transform parent, string name, UnitStyle style, float w, float h)
        {
            EnsureSprite();
            var root = CreateRect(name, parent);
            var hit = root.gameObject.AddComponent<Image>();
            hit.sprite = _white;
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;

            var visual = CreateRect("Visual", root);
            StretchFill(visual);

            // 脚底阴影
            CreatePart(visual, "Shadow", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 2f), new Vector2(w * 0.72f, 8f), new Color(0f, 0f, 0f, 0.28f));

            // 腿
            CreatePart(visual, "LegL", new Vector2(0.38f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-6f, 10f), new Vector2(10f, 16f), Darken(style.Body, 0.15f));
            CreatePart(visual, "LegR", new Vector2(0.62f, 0f), new Vector2(0.5f, 0f),
                new Vector2(6f, 10f), new Vector2(10f, 16f), Darken(style.Body, 0.15f));

            // 身体（描边挂这里）
            var body = CreatePart(visual, "Body", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 22f), new Vector2(w * 0.62f, h * 0.38f), style.Body);
            body.gameObject.AddComponent<CqHoverOutline>();

            if (style.Cape)
            {
                CreatePart(visual, "Cape", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(-8f, 28f), new Vector2(14f, h * 0.34f), Darken(style.Accent, 0.1f));
            }

            // 头
            CreatePart(visual, "Head", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, h * 0.58f), new Vector2(w * 0.46f, w * 0.46f), style.Skin);

            // 帽 / 盔
            CreatePart(visual, "Hat", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, h * 0.78f), new Vector2(w * 0.52f, 12f), style.Accent);

            if (style.Bow)
            {
                CreatePart(visual, "Bow", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(w * 0.38f, 34f), new Vector2(6f, 28f), new Color(0.45f, 0.28f, 0.12f, 1f));
            }

            root.sizeDelta = new Vector2(w, h);
            return root;
        }

        public static RectTransform BuildBuilding(Transform parent, string name, BuildingStyle style, float w, float h)
        {
            EnsureSprite();
            var root = CreateRect(name, parent);
            var hit = root.gameObject.AddComponent<Image>();
            hit.sprite = _white;
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;

            var visual = CreateRect("Visual", root);
            StretchFill(visual);

            CreatePart(visual, "Shadow", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 2f), new Vector2(w * 0.9f, 10f), new Color(0f, 0f, 0f, 0.25f));

            var wallH = h * 0.56f;
            var roofSlopeH = h * 0.22f;
            var deckH = 10f;
            var deckW = w * 0.74f;

            var wall = CreatePart(visual, "Wall", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 12f), new Vector2(w * 0.82f, wallH), style.Wall);
            wall.gameObject.AddComponent<CqHoverOutline>();

            var roofBaseY = 12f + wallH - 6f;
            CreatePart(visual, "RoofL", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-w * 0.08f, roofBaseY), new Vector2(w * 0.56f, roofSlopeH), style.Roof);
            CreatePart(visual, "RoofR", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(w * 0.08f, roofBaseY), new Vector2(w * 0.56f, roofSlopeH), Darken(style.Roof, 0.08f));

            var deckY = roofBaseY + roofSlopeH - 2f;
            CreatePart(visual, "RoofDeck", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, deckY), new Vector2(deckW, deckH), Lighten(style.Roof, 0.12f));
            CreatePart(visual, "RoofCap", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, deckY + deckH - 2f), new Vector2(deckW * 0.55f, 6f), Lighten(style.Trim, 0.18f));

            CreatePart(visual, "Door", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(w * 0.28f, wallH * 0.55f), style.Trim);

            CreatePart(visual, "Trim", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, roofBaseY - 2f), new Vector2(w * 0.84f, 5f), Darken(style.Trim, 0.12f));

            var deckStandY = deckY + deckH;
            var platform = root.gameObject.AddComponent<CqRoofPlatform>();
            platform.Configure(deckW, deckStandY, edgeInset: 8f);

            root.sizeDelta = new Vector2(w, h);
            return root;
        }

        static RectTransform CreatePart(RectTransform parent, string name, Vector2 anchor, Vector2 pivot,
            Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = _white;
            img.type = Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        static void StretchFill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
        }

        static Color Darken(Color c, float amount) =>
            new Color(Mathf.Max(0f, c.r - amount), Mathf.Max(0f, c.g - amount), Mathf.Max(0f, c.b - amount), c.a);

        static Color Lighten(Color c, float amount) =>
            new Color(Mathf.Min(1f, c.r + amount), Mathf.Min(1f, c.g + amount), Mathf.Min(1f, c.b + amount), c.a);
    }
}
