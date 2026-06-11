namespace TBH.CQ.Gameplay.Expedition
{
    public sealed class ExpeditionEncounterStub : IExpeditionEncounterProvider
    {
        public static readonly ExpeditionEncounterStub Instance = new();

        ExpeditionEncounterStub() { }

        public bool TryGetForWave(int wave, out ExpeditionEncounterDescriptor encounter)
        {
            encounter = ExpeditionEncounterDescriptor.DemoDefault(wave < 1 ? 1 : wave);
            return true;
        }
    }
}
