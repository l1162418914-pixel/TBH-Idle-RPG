namespace TBH.CQ.Gameplay.Expedition
{
    /// <summary>挂机 V1 主循环：准备→遭遇循环→结算→返回。</summary>
    public enum ExpeditionRunPhase
    {
        Idle,
        Prepare,
        Marching,
        EncounterCycle,
        RewardSettle,
        Return,
    }
}
