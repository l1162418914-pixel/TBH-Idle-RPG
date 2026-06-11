namespace TBH.CQ.Gameplay.Expedition
{
    public readonly struct ExpeditionRunSnapshot
    {
        public ExpeditionRunPhase Phase { get; }
        public int Wave { get; }
        public bool LoopActive { get; }
        public int RunIndex { get; }
        public int EncounterInRun { get; }
        public int EncounterCountInRun { get; }
        public float PhaseElapsedSeconds { get; }
        public float PhaseTargetSeconds { get; }

        public ExpeditionRunSnapshot(
            ExpeditionRunPhase phase,
            int wave,
            bool loopActive,
            int runIndex = 0,
            int encounterInRun = 0,
            int encounterCountInRun = 0,
            float phaseElapsedSeconds = 0f,
            float phaseTargetSeconds = 0f)
        {
            Phase = phase;
            Wave = wave;
            LoopActive = loopActive;
            RunIndex = runIndex;
            EncounterInRun = encounterInRun;
            EncounterCountInRun = encounterCountInRun;
            PhaseElapsedSeconds = phaseElapsedSeconds;
            PhaseTargetSeconds = phaseTargetSeconds;
        }

        public string PhaseLabel => Phase switch
        {
            ExpeditionRunPhase.Prepare => "整备",
            ExpeditionRunPhase.Marching => "出征",
            ExpeditionRunPhase.EncounterCycle => "遭遇",
            ExpeditionRunPhase.RewardSettle => "结算",
            ExpeditionRunPhase.Return => "返回",
            _ => "待机",
        };
    }
}
