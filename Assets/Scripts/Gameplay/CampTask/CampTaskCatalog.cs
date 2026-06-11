namespace TBH.CQ.Gameplay.CampTask
{
    public static class CampTaskCatalog
    {
        public const int MinTaskCount = 1;
        public const int MaxTaskCount = 5;
        public const float DefaultRestSeconds = 300f;
        public static readonly int[] RestOptionsMinutes = { 3, 5, 10 };

        /// <summary>可选任务时长（分钟）。</summary>
        public static readonly int[] DurationOptionsMinutes = { 5, 10, 15, 25 };

        public const long HarvestGold = 30;
    }
}
