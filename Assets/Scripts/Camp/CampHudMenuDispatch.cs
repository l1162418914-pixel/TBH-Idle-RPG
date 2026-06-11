using TBH.CQ.Gameplay;
using TBH.CQ.Gameplay.CampTask;
using TBH.CQ.Interaction;
using TBH.CQ.Shell;
using TBH.CQ.UI;

namespace TBH.CQ.Camp
{
    /// <summary>
    /// Hud 菜单统一分发（对标 Godot main.gd _on_menu_picked → _toggle_popup）。
    /// 同一按钮第二次点击：关闭当前由该按钮打开的 UI。
    /// </summary>
    public static class CampHudMenuDispatch
    {
        static CqHudMenuId? _activeMenu;

        public static CqHudMenuId? ActiveMenu => _activeMenu;

        public static void Handle(CqHudMenuId menuId)
        {
            CqStandaloneDiag.Write($"[HudDock] menu {menuId}");

            if (TryToggleClose(menuId))
                return;

            CloseAllHudUi();

            switch (menuId)
            {
                case CqHudMenuId.Build:
                    if (!CqModules.BuildingPlacement)
                        return;
                    if (CqHudDockMenu.Instance != null &&
                        CqHudDockMenu.Instance.TryGetMenuButtonClientRect(CqHudMenuId.Build, out var buildBtnRect))
                        CqBuildSession.EnsureInstance().OpenPanelAtClientRect(buildBtnRect);
                    else
                        CqBuildSession.EnsureInstance().OpenPanel();
                    _activeMenu = menuId;
                    return;

                case CqHudMenuId.Map:
                    if (CampBuildingFocus.TryFocusMenu(menuId))
                    {
                        _activeMenu = menuId;
                        return;
                    }
                    if (MapService.Instance != null && MapService.Instance.TryOpenFromHud())
                    {
                        _activeMenu = menuId;
                        return;
                    }
                    break;

                case CqHudMenuId.Bag:
                    if (CampBuildingFocus.TryFocusMenu(menuId))
                    {
                        _activeMenu = menuId;
                        return;
                    }
                    if (InventoryService.Instance != null && InventoryService.Instance.TryOpenFromHud())
                    {
                        _activeMenu = menuId;
                        return;
                    }
                    break;

                case CqHudMenuId.Expedition:
                    ExpeditionService.Instance?.ToggleRunLoop();
                    return;

                case CqHudMenuId.Focus:
                    if (CqHudDockMenu.Instance != null &&
                        CqHudDockMenu.Instance.TryGetMenuButtonClientRect(CqHudMenuId.Focus, out var focusBtnRect))
                    {
                        CampTaskSessionService.Instance?.OpenPlanPanelAtClientRect(focusBtnRect);
                    }
                    else
                    {
                        CampTaskSessionService.Instance?.OpenPlanPanel();
                    }
                    _activeMenu = menuId;
                    return;

                case CqHudMenuId.Settings:
                    if (CampBuildingFocus.TryFocusMenu(menuId))
                    {
                        _activeMenu = menuId;
                        return;
                    }
                    if (SettingsService.Instance != null && SettingsService.Instance.TryOpenFromHud())
                    {
                        _activeMenu = menuId;
                        return;
                    }
                    break;
            }

            if (CqHudDockMenu.Instance != null &&
                CqHudDockMenu.Instance.TryGetMenuButtonClientRect(menuId, out var menuBtnRect))
                CqHudPanelStub.EnsureInstance().OpenAtClientRect(menuId, menuBtnRect);
            else
                CqHudPanelStub.EnsureInstance().Open(menuId);
            _activeMenu = menuId;
        }

        /// <summary>Esc / × / 外部关闭时清掉活跃菜单标记。</summary>
        public static void ClearActiveMenu() => _activeMenu = null;

        static bool TryToggleClose(CqHudMenuId menuId)
        {
            if (_activeMenu != menuId || !IsMenuUiOpen(menuId))
                return false;

            CloseAllHudUi();
            _activeMenu = null;
            CqStandaloneDiag.Write($"[HudDock] toggle close {menuId}");
            return true;
        }

        static bool IsMenuUiOpen(CqHudMenuId menuId)
        {
            switch (menuId)
            {
                case CqHudMenuId.Build:
                    return CqBuildSession.Instance != null && CqBuildSession.Instance.IsPanelOpen;

                case CqHudMenuId.Focus:
                    return CqCampTaskPanel.Instance != null && CqCampTaskPanel.Instance.IsOpen;

                case CqHudMenuId.Settings:
                    if (CqSettingsPanel.Instance != null && CqSettingsPanel.Instance.IsOpen)
                        return true;
                    goto case CqHudMenuId.Map;

                case CqHudMenuId.Map:
                case CqHudMenuId.Bag:
                    if (CqHudPanelStub.Instance != null && CqHudPanelStub.Instance.IsOpen &&
                        CqHudPanelStub.Instance.CurrentMenu == menuId)
                        return true;

                    if (CqPopupService.Instance == null || !CqPopupService.Instance.IsOpen)
                        return false;

                    if (!CampHudBuildingLinks.TryGetBuildingId(menuId, out var buildingId))
                        return false;

                    var src = CqPopupService.Instance.CurrentSource;
                    return src != null && src.ContentId == buildingId;

                default:
                    return false;
            }
        }

        static void CloseAllHudUi()
        {
            CqBuildSession.Instance?.CloseAll();
            CqSettingsPanel.Instance?.Close();
            CqHudPanelStub.Instance?.Close();
            CqCampTaskPanel.Instance?.Close();
            CqPopupService.Instance?.Close();
            CqOverlayPassthrough.Refresh();
        }
    }
}
