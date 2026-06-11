namespace TBH.CQ.Gameplay.Idle
{
    /// <summary>慢链配置（Melvor 式：长时段、低频率产金）。</summary>
    public static class IdleChainCatalog
    {
        public const string TrainingSlow = "training_slow";

        /// <summary>单条慢链时长（秒）。正式 8h；联调可改小。</summary>
        public const float TrainingDurationSeconds = 8f * 3600f;

        /// <summary>满时长总产出金币。</summary>
        public const long TrainingTotalGold = 480;
    }
}
