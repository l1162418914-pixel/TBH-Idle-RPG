using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>金币 / 任务进度 / 存档。</summary>
    public sealed class GameStateService : MonoBehaviour
    {
        public static GameStateService Instance { get; private set; }

        const long DefaultGold = 12345;
        const int DefaultQuestKills = 254;
        const int DefaultQuestTarget = 500;

        public long Gold { get; private set; } = DefaultGold;
        public int QuestKills { get; private set; } = DefaultQuestKills;
        public int QuestTarget { get; private set; } = DefaultQuestTarget;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void Start()
        {
            if (CqModules.GameState)
                LoadOrCreate();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void OnApplicationQuit()
        {
            if (CqModules.SaveLoad)
                Save();
        }

        public string FormatGold() => Gold.ToString("N0");

        public string FormatQuestHud() => $"击败怪物 ({QuestKills}/{QuestTarget})";

        public string FormatQuestPanelBody()
        {
            if (CqModules.Quests)
                return FormatQuestHud();
            return $"{FormatQuestHud()}\n\n奖励：金币 ×500（占位）\n（任务领奖待 CqModules.Quests）";
        }

        public bool CanAfford(long cost) => Gold >= cost;

        public bool TrySpendGold(long amount, string reason = null)
        {
            if (!CqModules.GameState)
                return false;
            if (amount <= 0)
                return true;
            if (Gold < amount)
            {
                if (!string.IsNullOrEmpty(reason))
                    CqStandaloneDiag.Write($"[Gold] spend fail {amount} ({reason}) have={Gold}");
                return false;
            }

            Gold -= amount;
            RefreshHudLabels();
            PersistIfNeeded();
            if (!string.IsNullOrEmpty(reason))
                CqStandaloneDiag.Write($"[Gold] -{amount} ({reason}) left={Gold}");
            return true;
        }

        public void AddGold(long amount, string reason = null)
        {
            if (!CqModules.GameState || amount <= 0)
                return;
            Gold += amount;
            RefreshHudLabels();
            PersistIfNeeded();
            if (!string.IsNullOrEmpty(reason))
                CqStandaloneDiag.Write($"[Gold] +{amount} ({reason}) total={Gold}");
        }

        public void RefreshHudLabels()
        {
            foreach (var label in FindObjectsOfType<CqHudGoldLabel>())
                label.Refresh();
            foreach (var label in FindObjectsOfType<CqQuestProgressLabel>())
                label.Refresh();
        }

        public void LoadOrCreate()
        {
            if (!CqModules.GameState)
                return;

            if (CqModules.SaveLoad)
            {
                Gold = CqSaveStore.LoadGold(DefaultGold);
                QuestKills = CqSaveStore.LoadQuestKills(DefaultQuestKills);
            }

            BuildingService.Instance?.LoadFromSave();
            RefreshHudLabels();
            CqStandaloneDiag.Write($"[GameState] load gold={Gold} quest={QuestKills}/{QuestTarget}");
        }

        public void Save()
        {
            if (!CqModules.SaveLoad)
                return;

            CqSaveStore.SaveGold(Gold);
            CqSaveStore.SaveQuestKills(QuestKills);
            BuildingService.Instance?.SaveLevels();
            CqSaveStore.Flush();
            CqStandaloneDiag.Write("[GameState] save");
        }

        void PersistIfNeeded()
        {
            if (CqModules.SaveLoad)
                Save();
        }
    }
}
