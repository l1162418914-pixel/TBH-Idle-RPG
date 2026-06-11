using TBH.CQ.Gameplay;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Shell
{
    /// <summary>营地 Content 内建筑 / 地面锚点。父布局变更后重钉静态实体。</summary>
    public static class CqCampMapLayout
    {
        public static float ContentWidth =>
            CqModules.Reel1a ? ShellLayout.CampContentWidth : MapPanController.DefaultContentWidth;

        public static void RepinStaticEntities(RectTransform mapContent)
        {
            if (mapContent == null)
                return;

            var w = ContentWidth;
            Repin(mapContent, "Ground", 0f, 0f, w, ShellLayout.GroundHeight, stretchGround: true);

            if (CqModules.Reel1a)
            {
                Repin(mapContent, "Building_A", 120f, 24f, 80f, 90f);
                Repin(mapContent, "Building_B", 480f, 20f, 90f, 100f);
                Repin(mapContent, "Building_C", 840f, 28f, 85f, 95f);
            }
            else
            {
                Repin(mapContent, "Building_A", 120f, 24f, 80f, 90f);
                Repin(mapContent, "Building_B", 920f, 20f, 90f, 100f);
                Repin(mapContent, "Building_C", 1680f, 28f, 85f, 95f);
            }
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

        /// <summary>滚动 Content 内地面条宽度（视口大于逻辑宽时填满，避免透明缝）。</summary>
        public static void StretchScrollGround(RectTransform content, string groundName, float width)
        {
            if (content == null)
                return;
            var ground = content.Find(groundName) as RectTransform;
            if (ground == null)
                return;
            PinBottomStretch(ground, 0f, 0f, width, ShellLayout.GroundHeight);
        }
    }
}
