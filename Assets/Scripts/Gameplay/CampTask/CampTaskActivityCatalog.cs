using UnityEngine;

namespace TBH.CQ.Gameplay.CampTask
{
    public enum CampTaskActivityKind
    {
        Fishing = 0,
        Farming = 1,
        Training = 2,
    }

    /// <summary>任务序号 → 左营轻量表现（无用户配置）。</summary>
    public static class CampTaskActivityCatalog
    {
        public static CampTaskActivityKind KindForTaskIndex(int taskIndex) =>
            (CampTaskActivityKind)(Mathf.Max(0, taskIndex) % 3);

        public static float AnchorX(CampTaskActivityKind kind) =>
            kind switch
            {
                CampTaskActivityKind.Fishing => 260f,
                CampTaskActivityKind.Farming => 660f,
                _ => 500f,
            };

        public static Color Accent(CampTaskActivityKind kind) =>
            kind switch
            {
                CampTaskActivityKind.Fishing => new Color(0.35f, 0.62f, 0.92f, 1f),
                CampTaskActivityKind.Farming => new Color(0.42f, 0.72f, 0.38f, 1f),
                _ => new Color(0.92f, 0.62f, 0.28f, 1f),
            };

        public static string RunningVerb(CampTaskActivityKind kind) =>
            kind switch
            {
                CampTaskActivityKind.Fishing => "垂钓中",
                CampTaskActivityKind.Farming => "浇地中",
                _ => "修炼中",
            };

        public static string HarvestVerb(CampTaskActivityKind kind) =>
            kind switch
            {
                CampTaskActivityKind.Fishing => "可收网",
                CampTaskActivityKind.Farming => "可收菜",
                _ => "可出关",
            };
    }
}
