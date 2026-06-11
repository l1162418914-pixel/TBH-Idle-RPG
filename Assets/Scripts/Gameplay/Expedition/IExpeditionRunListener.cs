namespace TBH.CQ.Gameplay.Expedition
{
    /// <summary>
    /// 订阅远征挂机阶段 / 波次奖励（存档、通知总线、统计等后续系统挂这里）。
    /// 默认 UI 反馈仍由 <see cref="ExpeditionService"/> 处理，监听器为附加扩展。
    /// </summary>
    public interface IExpeditionRunListener
    {
        void OnRunPhaseChanged(ExpeditionRunSnapshot snapshot);
        void OnWaveRewarded(int wave, long goldAmount);
        void OnRunSettled(int runIndex, long guaranteedReward, long performanceReward);
    }
}
