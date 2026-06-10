using TBH.CQ.Gameplay;
using TBH.CQ.UI;

namespace TBH.CQ.Camp
{
    /// <summary>
    /// Hud 菜单统一分发：营地建筑聚焦 → 玩法 Service → 占位面板。
    /// 后续 MapService / InventoryService 实现真实 UI 时，在 TryOpenFromHud 返回 true 即可接管。
    /// </summary>
    public static class CampHudMenuDispatch
    {
        public static void Handle(CqHudMenuId menuId)
        {
            switch (menuId)
            {
                case CqHudMenuId.Build:
                    if (!CqModules.BuildingPlacement)
                        return;
                    var session = CqBuildSession.EnsureInstance();
                    if (session.IsPanelOpen)
                        session.CloseAll();
                    else
                        session.OpenPanel();
                    return;

                case CqHudMenuId.Map:
                    if (CampBuildingFocus.TryFocusMenu(menuId))
                        return;
                    if (MapService.Instance != null && MapService.Instance.TryOpenFromHud())
                        return;
                    break;

                case CqHudMenuId.Bag:
                    if (CampBuildingFocus.TryFocusMenu(menuId))
                        return;
                    if (InventoryService.Instance != null && InventoryService.Instance.TryOpenFromHud())
                        return;
                    break;

                case CqHudMenuId.Settings:
                    if (CampBuildingFocus.TryFocusMenu(menuId))
                        return;
                    if (SettingsService.Instance != null && SettingsService.Instance.TryOpenFromHud())
                        return;
                    break;
            }

            CqHudPanelStub.EnsureInstance().Toggle(menuId);
        }
    }
}
