using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>旧散键 PlayerPrefs；仅 <see cref="Save.GameSaveService"/> 迁移时读取。</summary>
    public static class CqSaveStore
    {
        const string GoldKey = "cq_gold";
        const string QuestKillsKey = "cq_quest_kills";
        const string BuildingLevelPrefix = "cq_bld_";

        public static long LoadGold(long defaultValue)
        {
            var raw = PlayerPrefs.GetString(GoldKey, defaultValue.ToString());
            return long.TryParse(raw, out var v) ? v : defaultValue;
        }

        public static void SaveGold(long gold) =>
            PlayerPrefs.SetString(GoldKey, gold.ToString());

        public static int LoadQuestKills(int defaultValue) =>
            PlayerPrefs.GetInt(QuestKillsKey, defaultValue);

        public static void SaveQuestKills(int kills) =>
            PlayerPrefs.SetInt(QuestKillsKey, kills);

        public static int LoadBuildingLevel(string buildingId, int defaultValue = 1) =>
            PlayerPrefs.GetInt(BuildingLevelPrefix + buildingId, defaultValue);

        public static void SaveBuildingLevel(string buildingId, int level) =>
            PlayerPrefs.SetInt(BuildingLevelPrefix + buildingId, level);

        public static void Flush() => PlayerPrefs.Save();
    }
}
