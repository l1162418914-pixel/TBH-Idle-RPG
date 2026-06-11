namespace TBH.CQ.Gameplay
{
    /// <summary>玩法模块开关。GameState/Buildings/SaveLoad 已启用；其余待实现。</summary>
    public static class CqModules
    {
        public const bool HeroWander = true;
        /// <summary>单位拖拽默认表现组件 CqPickableDragFx。</summary>
        public const bool PickableDragFx = true;
        public const bool GameState = true;
        public const bool Buildings = true;
        /// <summary>建造面板 + 占格放置（CQ 式营地扩建）。</summary>
        public const bool BuildingPlacement = true;
        public const bool Heroes = false;
        public const bool Combat = false;
        /// <summary>融合 MVP：右栏挂机循环 stub（出征→接战→养伤）；关后 Camp 壳仍完整。</summary>
        public const bool ExpeditionDemo = true;
        public const bool Quests = false;
        public const bool Achievements = false;
        public const bool SaveLoad = true;
        /// <summary>StageBand 拆 CampSegment | MapSegment（REEL-1a）。</summary>
        public const bool Reel1a = true;
        /// <summary>底栏 Camp/Map 点击 → 7:3 lerp + 双轨音频（Phase 2）。</summary>
        public const bool StageBandPresentation = true;
        /// <summary>融合 MVP L3：训练场 Melvor 慢链（8h 慢产金，存档 idleChains）。</summary>
        public const bool IdleSlowChain = true;
        /// <summary>左营任务循环：定计划 → 倒计时 → 收获 → 休息 → 下一项。</summary>
        public const bool CampTaskQueue = true;

        /// <summary>L2 营火/慢粒子；false=Stub，接口见 ICampAmbiencePresenter。</summary>
        public const bool CampAmbience = true;
        /// <summary>底栏左右音乐播放入口（Lo-fi / 行军）。</summary>
        public const bool MusicPlayerUi = true;
        /// <summary>R 远征带路径/遭遇美术；false=Stub，接口见 IExpeditionLaneVisuals。</summary>
        public const bool ExpeditionLaneVisuals = false;
        /// <summary>遭遇表驱动接战参数；false=Stub，仍用 ExpeditionRunConfig。</summary>
        public const bool ExpeditionEncounters = false;
    }
}
