using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>建筑配置占位。实现玩法时在 Project 里 Create → TBH/CQ/Building Def。</summary>
    [CreateAssetMenu(fileName = "BuildingDef", menuName = "TBH/CQ/Building Def")]
    public sealed class BuildingDef : ScriptableObject
    {
        public string buildingId;
        public string displayName;
        public int maxLevel = 10;
    }
}
