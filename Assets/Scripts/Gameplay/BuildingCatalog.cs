using System.Collections.Generic;
using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>内置建筑表（无 ScriptableObject 也能跑）。后续可改为读 BuildingDef 资产。</summary>
    public static class BuildingCatalog
    {
        public readonly struct Entry
        {
            public string Id { get; }
            public int MaxLevel { get; }
            public int BaseCost { get; }

            public Entry(string id, int maxLevel, int baseCost)
            {
                Id = id;
                MaxLevel = maxLevel;
                BaseCost = baseCost;
            }
        }

        static readonly Dictionary<string, Entry> Table = new()
        {
            ["blacksmith"] = new("blacksmith", 10, 100),
            ["training"] = new("training", 10, 120),
            ["warehouse"] = new("warehouse", 8, 80),
        };

        public static IReadOnlyCollection<string> AllIds => Table.Keys;

        public static bool TryGet(string buildingId, out Entry entry) =>
            Table.TryGetValue(buildingId, out entry);

        public static int GetUpgradeCost(string buildingId, int currentLevel)
        {
            if (!TryGet(buildingId, out var entry))
                return currentLevel * 100;
            return entry.BaseCost * currentLevel;
        }
    }
}
