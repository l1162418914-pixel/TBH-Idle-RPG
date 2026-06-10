using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Shell
{
    /// <summary>营地 Content 内建筑 / 地面锚点。父布局变更后重钉静态实体。</summary>
    public static class CqCampMapLayout
    {
        public static void RepinStaticEntities(RectTransform mapContent)
        {
            if (mapContent == null)
                return;

            Repin(mapContent, "Ground", 0f, 0f, MapPanController.DefaultContentWidth, 48f, stretchGround: true);
            Repin(mapContent, "Building_A", 120f, 24f, 80f, 90f);
            Repin(mapContent, "Building_B", 920f, 20f, 90f, 100f);
            Repin(mapContent, "Building_C", 1680f, 28f, 85f, 95f);
        }

        static void Repin(RectTransform mapContent, string name, float x, float y, float w, float h,
            bool stretchGround = false)
        {
            var t = mapContent.Find(name) as RectTransform;
            if (t == null)
                return;
            if (stretchGround)
                PinBottomStretch(t, x, y, w, h);
            else
                PinBottomLeft(t, x, y, w, h);
        }

        static void PinBottomLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void PinBottomStretch(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }
    }
}
