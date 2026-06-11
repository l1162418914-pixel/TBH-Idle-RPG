namespace TBH.CQ.Presentation
{
    /// <summary>底栏 StageBand 内点击分区（REEL-1a 后 Camp/Map 由 collider 精确命中）。</summary>
    public enum StageBandClickZone
    {
        None = 0,
        /// <summary>条外 PassZone / 桌面穿透区。</summary>
        Pass,
        /// <summary>QuestHud / HudDock / 功能面板。</summary>
        Hud,
        /// <summary>Sky 带（非 Stage 地面）。</summary>
        Sky,
        /// <summary>StageBand 左半 — 营地（CampSegment）。</summary>
        Camp,
        /// <summary>StageBand 右半 — 远征/接战（MapSegment）。</summary>
        Map,
    }

    /// <summary>由最后一次 Camp/Map 点击推导的用户侧焦点。</summary>
    public enum StageBandFocus
    {
        Neutral = 0,
        Camp,
        Map,
    }

    /// <summary>
    /// 音频打扰预算：Camp=伴侣/办公（Quiet）；Map=看戏/接战（Normal）。
    /// </summary>
    public enum AudioIntrusionProfile
    {
        Quiet = 0,
        Normal,
    }

    /// <summary>设置面板：是否用点击自动推断 Camp/Map 音频与比例。</summary>
    public enum AudioAttentionPreference
    {
        Auto = 0,
        PreferCamp,
        PreferMap,
    }

    /// <summary>StageBand 水平比例常量（Camp 占 StageBand 宽度份额 0～1）。</summary>
    public static class StageBandPresentationLayout
    {
        public const float NeutralCampShare = 0.5f;
        public const float FocusCampShare = 0.7f;
        public const float FocusMapCampShare = 0.3f;
        public const float MinCampShare = 0.3f;
        public const float MaxCampShare = 0.7f;
    }

    /// <summary>表现层只读快照；布局/音频/动效订阅 <see cref="IStageBandPresentation.Changed"/>。</summary>
    public readonly struct StageBandPresentationSnapshot
    {
        public StageBandFocus Focus { get; }
        public StageBandClickZone LastClickZone { get; }
        public float CampShare { get; }
        public float TargetCampShare { get; }
        public AudioIntrusionProfile IntrusionProfile { get; }

        public StageBandPresentationSnapshot(
            StageBandFocus focus,
            StageBandClickZone lastClickZone,
            float campShare,
            float targetCampShare,
            AudioIntrusionProfile intrusionProfile)
        {
            Focus = focus;
            LastClickZone = lastClickZone;
            CampShare = campShare;
            TargetCampShare = targetCampShare;
            IntrusionProfile = intrusionProfile;
        }
    }
}
