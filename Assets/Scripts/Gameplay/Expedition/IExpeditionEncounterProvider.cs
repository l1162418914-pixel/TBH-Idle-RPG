namespace TBH.CQ.Gameplay.Expedition
{
    /// <summary>单波遭遇描述；将来接 SO / 遭遇表。</summary>
    public readonly struct ExpeditionEncounterDescriptor
    {
        public string EncounterId { get; }
        public long GoldReward { get; }
        public int CombatTicks { get; }
        public float CombatTickInterval { get; }

        public ExpeditionEncounterDescriptor(
            string encounterId,
            long goldReward,
            int combatTicks,
            float combatTickInterval)
        {
            EncounterId = encounterId;
            GoldReward = goldReward;
            CombatTicks = combatTicks;
            CombatTickInterval = combatTickInterval;
        }

        public static ExpeditionEncounterDescriptor DemoDefault(int wave) => new(
            encounterId: $"demo_wave_{wave}",
            goldReward: ExpeditionRunConfig.EncounterGoldReward,
            combatTicks: ExpeditionRunConfig.CombatTicksToWin,
            combatTickInterval: ExpeditionRunConfig.CombatTickInterval);
    }

    /// <summary>按波次提供遭遇参数；false 时 RunController 仍用 <see cref="ExpeditionRunConfig"/>。</summary>
    public interface IExpeditionEncounterProvider
    {
        bool TryGetForWave(int wave, out ExpeditionEncounterDescriptor encounter);
    }
}
