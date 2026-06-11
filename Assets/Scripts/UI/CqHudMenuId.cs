namespace TBH.CQ.UI
{
    /// <summary>HudDock 菜单项。后续 MapService / InventoryService / SettingsService 对接。</summary>
    public enum CqHudMenuId
    {
        Build = 0,
        Map = 1,
        Bag = 2,
        Settings = 3,
        /// <summary>融合 MVP：触发接战 demo（Hud「战」）。</summary>
        Expedition = 4,
        /// <summary>左营任务循环计划。</summary>
        Focus = 5,
    }
}
