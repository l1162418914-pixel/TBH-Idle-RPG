using TBH.CQ.UI;

namespace TBH.CQ.Camp
{
    /// <summary>
    /// CQ 式 Hud 快捷钮 ↔ 营地建筑 ContentId 映射。
    /// 改关联只改此表；玩法 Service 接管时可在 CampHudMenuDispatch 调整优先级。
    /// </summary>
    public static class CampHudBuildingLinks
    {
        public static bool TryGetBuildingId(CqHudMenuId menu, out string buildingId)
        {
            switch (menu)
            {
                case CqHudMenuId.Map:
                    buildingId = "training";
                    return true;
                case CqHudMenuId.Bag:
                    buildingId = "warehouse";
                    return true;
                case CqHudMenuId.Settings:
                    buildingId = "blacksmith";
                    return true;
                default:
                    buildingId = null;
                    return false;
            }
        }
    }
}
