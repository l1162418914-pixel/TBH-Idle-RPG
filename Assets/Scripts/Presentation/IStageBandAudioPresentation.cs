namespace TBH.CQ.Presentation
{
    /// <summary>
    /// 双轨音频：Camp=Lo-fi/ambient（Quiet）；Map=行军/接战（Normal）。
    /// 实现类负责 crossfade、接战 stem、SFX 打扰策略。
    /// </summary>
    public interface IStageBandAudioPresentation
    {
        void Sync(in StageBandPresentationSnapshot snapshot);
        void SetCombatEngaged(bool engaged);

        string CampTrackLabel { get; }
        string MapTrackLabel { get; }
        bool IsCampPlaying { get; }
        bool IsMapPlaying { get; }
        void ToggleCampPlayback();
        void ToggleMapPlayback();
    }
}
