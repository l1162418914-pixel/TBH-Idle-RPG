using UnityEngine;

namespace TBH.CQ.UI
{
    public enum CqWindowSpawnGroup
    {
        AutoByAnchor = 0,
        TopLeft = 1,
        TopRight = 2
    }

    /// <summary>窗口分组参数：集中改这里即可调整全部窗口出场侧别。</summary>
    public static class CqWindowSpawnConfig
    {
        public static CqWindowSpawnGroup BuildPanelGroup => CqWindowSpawnGroup.TopRight;
        public static CqWindowSpawnGroup SettingsPanelGroup => CqWindowSpawnGroup.TopRight;
        public static CqWindowSpawnGroup CampTaskPanelGroup => CqWindowSpawnGroup.TopLeft;

        public static CqWindowSpawnGroup ResolveHudStubGroup(CqHudMenuId menuId)
        {
            switch (menuId)
            {
                case CqHudMenuId.Map:
                    return CqWindowSpawnGroup.TopLeft;
                case CqHudMenuId.Bag:
                    return CqWindowSpawnGroup.TopRight;
                case CqHudMenuId.Settings:
                    return CqWindowSpawnGroup.TopRight;
                default:
                    return CqWindowSpawnGroup.AutoByAnchor;
            }
        }
    }

    /// <summary>子窗口统一出场策略：顶部左/右角。</summary>
    public static class CqPanelSpawnUtil
    {
        public const float CornerMargin = 12f;
        public const float TopGap = 10f;

        public static bool PreferTopLeft(
            RectInt anchorClientRect,
            bool hasAnchor,
            float windowWidth,
            CqWindowSpawnGroup group)
        {
            switch (group)
            {
                case CqWindowSpawnGroup.TopLeft:
                    return true;
                case CqWindowSpawnGroup.TopRight:
                    return false;
                default:
                    if (!hasAnchor)
                        return false;
                    var anchorCenterX = anchorClientRect.x + anchorClientRect.width * 0.5f;
                    return anchorCenterX < windowWidth * 0.5f;
            }
        }

        public static Vector2 ResolveTopCornerClientTopLeft(
            float panelWidth,
            RectInt anchorClientRect,
            bool hasAnchor,
            float windowWidth,
            CqWindowSpawnGroup group)
        {
            var preferLeft = PreferTopLeft(anchorClientRect, hasAnchor, windowWidth, group);
            var x = preferLeft
                ? CornerMargin
                : windowWidth - panelWidth - CornerMargin;
            var y = CqPopupBuilder.VisibleTopMinClientY() + TopGap;
            return new Vector2(x, y);
        }
    }
}
