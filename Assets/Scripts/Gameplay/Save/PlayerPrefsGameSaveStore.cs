using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Gameplay.Save
{
    /// <summary>PlayerPrefs 单键 JSON 存档。</summary>
    public sealed class PlayerPrefsGameSaveStore : IGameSaveStore
    {
        public bool HasSave => PlayerPrefs.HasKey(GameSaveSchema.PlayerPrefsKey);

        public GameSaveDocument LoadOrCreate()
        {
            if (!HasSave)
                return null;

            var json = PlayerPrefs.GetString(GameSaveSchema.PlayerPrefsKey, string.Empty);
            if (string.IsNullOrWhiteSpace(json))
                return null;

            try
            {
                var doc = JsonUtility.FromJson<GameSaveDocument>(json);
                if (doc == null || doc.version != GameSaveSchema.CurrentVersion)
                    return null;
                doc.camp ??= new CampSaveSection();
                doc.expedition ??= new ExpeditionSaveSection();
                doc.idleChains ??= System.Array.Empty<IdleChainSaveEntry>();
                doc.campTaskSession ??= new CampTaskSessionSaveSection();
                doc.dailyCheckin ??= new DailyCheckinSaveSection();
                return doc;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[GameSave] load failed: {ex.Message}");
                return null;
            }
        }

        public void Write(GameSaveDocument document)
        {
            if (document == null)
                return;
            PlayerPrefs.SetString(GameSaveSchema.PlayerPrefsKey, JsonUtility.ToJson(document));
        }

        public void Flush() => PlayerPrefs.Save();
    }
}
