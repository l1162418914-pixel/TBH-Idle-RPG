namespace TBH.CQ.Gameplay.Expedition
{
    /// <summary>右栏远征带：进军 / 停滚 / 回撤 scroll。</summary>
    public interface IRunMarchLane
    {
        float ScrollX { get; }
        bool AutoMarchActive { get; }
        bool MarchFrozen { get; }

        void SnapScroll(float x);
        void SetAutoMarch(bool active, int direction = -1);
        void FreezeMarch();
        void ResumeMarch(int direction = -1);
    }
}
