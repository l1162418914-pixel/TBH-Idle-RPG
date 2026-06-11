namespace TBH.CQ.Presentation.Camp
{
    /// <summary>L2 左营共处表现：营火、慢粒子、环境动效（Quiet 态为主）。</summary>
    public interface ICampAmbiencePresenter
    {
        void Sync(in StageBandPresentationSnapshot snapshot);
        void Tick(float deltaTime);
    }
}
