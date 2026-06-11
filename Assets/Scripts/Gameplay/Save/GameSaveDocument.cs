using System;

namespace TBH.CQ.Gameplay.Save
{
    [Serializable]
    public sealed class GameSaveDocument
    {
        public int version = GameSaveSchema.CurrentVersion;
        public string savedAtUtc = string.Empty;
        public CampSaveSection camp = new();
        public ExpeditionSaveSection expedition = new();
        public IdleChainSaveEntry[] idleChains = Array.Empty<IdleChainSaveEntry>();
        public CampTaskSessionSaveSection campTaskSession = new();
        public DailyCheckinSaveSection dailyCheckin = new();
    }

    [Serializable]
    public sealed class CampSaveSection
    {
        public string gold = string.Empty;
        public int questKills;
        public BuildingLevelSaveEntry[] buildingLevels = Array.Empty<BuildingLevelSaveEntry>();
        public PlacementSaveEntry[] placements = Array.Empty<PlacementSaveEntry>();
    }

    [Serializable]
    public sealed class BuildingLevelSaveEntry
    {
        public string id;
        public int level = 1;
    }

    [Serializable]
    public sealed class PlacementSaveEntry
    {
        public string defId;
        public int gridLeft;
    }

    [Serializable]
    public sealed class ExpeditionSaveSection
    {
        public bool loopActive;
        public int phase;
        public int wave;
    }

    /// <summary>Melvor 慢链等；v1 结构预留，默认空数组。</summary>
    [Serializable]
    public sealed class IdleChainSaveEntry
    {
        public string chainId;
        public string startedAtUtc;
        public float durationSeconds;
        public long accruedGold;
    }

    /// <summary>左营任务循环；进行中时写入，空闲时 active=false。</summary>
    [Serializable]
    public sealed class CampTaskSessionSaveSection
    {
        public bool active;
        public int phase;
        public int currentTaskIndex;
        public int[] taskDurationSeconds = Array.Empty<int>();
        public string phaseStartedAtUtc = string.Empty;
        public int restSeconds;
        public bool autoAdvance;
    }

    [Serializable]
    public sealed class DailyCheckinSaveSection
    {
        public string lastSignedDateUtc = string.Empty;
        public string[] pendingMissedDatesUtc = Array.Empty<string>();
        public int autoMakeupCount;
        public int cycleProgress;
        public int cycleCompletedCount;
    }

    public static class GameSaveSchema
    {
        public const int CurrentVersion = 1;
        public const string PlayerPrefsKey = "cq_save_v1";
    }
}
