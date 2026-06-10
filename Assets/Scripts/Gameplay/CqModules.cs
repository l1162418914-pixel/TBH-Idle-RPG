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
        public const bool Quests = false;
        public const bool Achievements = false;
        public const bool SaveLoad = true;
    }
}
