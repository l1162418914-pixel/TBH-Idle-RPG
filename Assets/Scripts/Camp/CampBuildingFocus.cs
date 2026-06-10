using TBH.CQ.Interaction;
using TBH.CQ.Shell;
using TBH.CQ.UI;

namespace TBH.CQ.Camp
{
    /// <summary>快捷钮 / 聚焦：滚地图到建筑 + 打开弹窗（对标 CQ 点菜单跳建筑）。</summary>
    public static class CampBuildingFocus
    {
        public static bool TryFocusMenu(CqHudMenuId menu)
        {
            if (!CampHudBuildingLinks.TryGetBuildingId(menu, out var buildingId))
                return false;
            return TryFocusBuilding(buildingId);
        }

        public static bool TryFocusBuilding(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId))
                return false;

            CqPickable pick = null;
            foreach (var p in PickableRegistry.All)
            {
                if (p == null || !p.isActiveAndEnabled || !p.IsOnCampMap())
                    continue;
                if (p.ContentId != buildingId)
                    continue;
                pick = p;
                break;
            }

            if (pick == null)
                return false;

            CqBuildSession.Instance?.CloseAll();
            CqHudPanelStub.Instance?.Close();
            CqPopupService.Instance?.Close();

            var mapX = pick.RectTransform.anchoredPosition.x;
            MapPanController.Instance?.ScrollToMapCenterX(mapX);

            CqPopupService.Instance?.OpenFrom(pick);

            CqStandaloneDiag.Write($"[CampFocus] {buildingId} @ mapX={mapX:F0}");
            return true;
        }
    }
}
