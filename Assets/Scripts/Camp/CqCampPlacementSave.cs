using System;
using UnityEngine;

namespace TBH.CQ.Camp
{
    /// <summary>
    /// 营地布局独立存档（PlayerPrefs JSON）。
    /// 与 <see cref="Gameplay.CqSaveStore"/> 的金币 / 建筑等级（cq_gold、cq_bld_*）分离，对标 CQ 营地摆放档。
    /// </summary>
    public static class CqCampPlacementSave
    {
        const string LayoutKey = "cq_camp_layout_v1";
        const int CurrentVersion = 1;

        [Serializable]
        public struct Entry
        {
            public string defId;
            public int gridLeft;
        }

        [Serializable]
        sealed class LayoutDto
        {
            public int version = CurrentVersion;
            public Entry[] entries = Array.Empty<Entry>();
        }

        public static Entry[] Load()
        {
            if (!PlayerPrefs.HasKey(LayoutKey))
                return Array.Empty<Entry>();

            var json = PlayerPrefs.GetString(LayoutKey, string.Empty);
            if (string.IsNullOrWhiteSpace(json))
                return Array.Empty<Entry>();

            try
            {
                var dto = JsonUtility.FromJson<LayoutDto>(json);
                if (dto == null || dto.version != CurrentVersion || dto.entries == null)
                    return Array.Empty<Entry>();
                return dto.entries;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CqCampPlacementSave] load failed: {ex.Message}");
                return Array.Empty<Entry>();
            }
        }

        public static void Save(Entry[] entries)
        {
            var dto = new LayoutDto
            {
                version = CurrentVersion,
                entries = entries ?? Array.Empty<Entry>()
            };
            PlayerPrefs.SetString(LayoutKey, JsonUtility.ToJson(dto));
        }

        public static void Flush() => PlayerPrefs.Save();

        public static void DeleteAll()
        {
            PlayerPrefs.DeleteKey(LayoutKey);
            PlayerPrefs.Save();
        }

        public static bool HasSave() => PlayerPrefs.HasKey(LayoutKey);
    }
}
