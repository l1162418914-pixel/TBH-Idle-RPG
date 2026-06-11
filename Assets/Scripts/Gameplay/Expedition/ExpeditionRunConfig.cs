namespace TBH.CQ.Gameplay.Expedition
{
    public enum ExpeditionFailurePolicy
    {
        Deferred = 0,
        NoLossPartialReward = 1,
        MinorLossRetry = 2,
        HardFailZeroReward = 3
    }

    public readonly struct ExpeditionRunRuntimeProfile
    {
        public float PaceMultiplier { get; }
        public float RewardMultiplier { get; }
        public int EncounterCountBonus { get; }

        public ExpeditionRunRuntimeProfile(float paceMultiplier, float rewardMultiplier, int encounterCountBonus)
        {
            PaceMultiplier = paceMultiplier;
            RewardMultiplier = rewardMultiplier;
            EncounterCountBonus = encounterCountBonus;
        }

        public static ExpeditionRunRuntimeProfile Default => new(1f, 1f, 0);
    }

    /// <summary>
    /// 右侧挂机 V1 节奏：3-5 分钟每轮（准备→跑图遭遇循环→结算→返回）。
    /// 扩展点：换 <see cref="ICombatView"/> 实现接战美术；
    /// 换 <see cref="IRunMarchLane"/> 实现 chunk 池 / 正式卷轴；
    /// 换 <see cref="IExpeditionLaneVisuals"/> 实现路径/遭遇占位；
    /// 换 <see cref="IExpeditionEncounterProvider"/> 实现遭遇表（需 RunController 接入）。
    /// </summary>
    public static class ExpeditionRunConfig
    {
        public const float PrepareSeconds = 12f;
        public const float MarchSegmentSeconds = 38f;
        public const float EncounterScrollX = -360f;
        public const float RewardSettleSeconds = 12f;
        public const float ReturnSeconds = 24f;
        public const float ReturnScrollTarget = -24f;
        public const int EncounterCountPerRun = 4;
        public const float CombatTickInterval = 0.72f;
        public const int CombatTicksToWin = 10;
        public const long BaseRunGoldReward = 120;
        public const long EncounterGoldReward = 35;
        public const float WaveRewardGrowth = 0.08f;

        public const ExpeditionFailurePolicy FailurePolicy = ExpeditionFailurePolicy.Deferred;

        public static int ResolveEncounterCount(in ExpeditionRunRuntimeProfile profile)
        {
            var count = EncounterCountPerRun + profile.EncounterCountBonus;
            return UnityEngine.Mathf.Clamp(count, 2, 8);
        }

        public static float ResolvePaceMultiplier(in ExpeditionRunRuntimeProfile profile) =>
            UnityEngine.Mathf.Clamp(profile.PaceMultiplier, 0.7f, 1.4f);

        public static float ResolveRewardMultiplier(in ExpeditionRunRuntimeProfile profile) =>
            UnityEngine.Mathf.Clamp(profile.RewardMultiplier, 0.7f, 1.8f);

        public static long ResolveEncounterReward(int wave, in ExpeditionRunRuntimeProfile profile)
        {
            var scaled = EncounterGoldReward * (1f + UnityEngine.Mathf.Max(0, wave - 1) * WaveRewardGrowth);
            return System.Math.Max(1L, (long)System.Math.Round(scaled * ResolveRewardMultiplier(in profile)));
        }

        public static long ResolveSettleReward(long guaranteedReward, long performanceReward, bool runFailed)
        {
            switch (FailurePolicy)
            {
                case ExpeditionFailurePolicy.NoLossPartialReward:
                    if (!runFailed)
                        return guaranteedReward;
                    return guaranteedReward / 2;
                case ExpeditionFailurePolicy.MinorLossRetry:
                    if (!runFailed)
                        return guaranteedReward;
                    return System.Math.Max(0, guaranteedReward - performanceReward / 4);
                case ExpeditionFailurePolicy.HardFailZeroReward:
                    return runFailed ? 0 : guaranteedReward;
                default:
                    // Deferred：暂不引入惩罚，先确保正向推进体验。
                    return guaranteedReward;
            }
        }
    }
}
