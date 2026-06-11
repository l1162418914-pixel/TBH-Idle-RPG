namespace TBH.CQ.Presentation.Camp
{
    /// <summary>默认空实现；换皮时替换 <see cref="CampAmbienceService.SetPresenter"/>。</summary>
    public sealed class CampAmbienceStub : ICampAmbiencePresenter
    {
        public static readonly CampAmbienceStub Instance = new();

        CampAmbienceStub() { }

        public void Sync(in StageBandPresentationSnapshot snapshot) { }

        public void Tick(float deltaTime) { }
    }
}
