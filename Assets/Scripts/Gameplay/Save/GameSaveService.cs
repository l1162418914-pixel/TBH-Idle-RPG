using System;
using System.Collections.Generic;
using TBH.CQ.Camp;
using TBH.CQ.Gameplay.CampTask;
using TBH.CQ.Gameplay.Expedition;
using TBH.CQ.Gameplay.Idle;
using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Gameplay.Save
{
    /// <summary>统一存档：读档 / 写档 / 旧 PlayerPrefs 迁移。</summary>
    public sealed class GameSaveService : MonoBehaviour
    {
        public static GameSaveService Instance { get; private set; }

        const long DefaultGold = 12345;
        const int DefaultQuestKills = 254;

        readonly IGameSaveStore _store = new PlayerPrefsGameSaveStore();

        public GameSaveDocument Current { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (CqModules.SaveLoad)
                Current = LoadOrMigrate();
            else
                Current = CreateDefault();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public GameSaveDocument LoadOrMigrate()
        {
            var doc = _store.LoadOrCreate();
            if (doc != null)
            {
                CqStandaloneDiag.Write("[GameSave] load unified cq_save_v1");
                return doc;
            }

            doc = MigrateLegacy();
            _store.Write(doc);
            _store.Flush();
            CqStandaloneDiag.Write("[GameSave] migrated legacy → cq_save_v1");
            return doc;
        }

        public void Persist()
        {
            if (!CqModules.SaveLoad)
                return;

            Current ??= CreateDefault();
            CollectRuntime(Current);
            Current.savedAtUtc = DateTime.UtcNow.ToString("o");
            _store.Write(Current);
            _store.Flush();
            CqStandaloneDiag.Write("[GameSave] persist");
        }

        public PlacementSaveEntry[] GetPlacements()
        {
            if (Current?.camp?.placements != null && Current.camp.placements.Length > 0)
                return Current.camp.placements;
            return Array.Empty<PlacementSaveEntry>();
        }

        public void ApplyCampToGameState(GameStateService gameState)
        {
            if (gameState == null || Current?.camp == null)
                return;

            gameState.ApplyFromSave(
                ParseGold(Current.camp.gold, DefaultGold),
                Current.camp.questKills > 0 ? Current.camp.questKills : DefaultQuestKills);
        }

        public void ApplyBuildingLevels(BuildingService buildings)
        {
            if (buildings == null || Current?.camp?.buildingLevels == null)
                return;

            foreach (var entry in Current.camp.buildingLevels)
            {
                if (string.IsNullOrEmpty(entry.id))
                    continue;
                buildings.SetLevel(entry.id, Mathf.Max(1, entry.level));
            }
        }

        static GameSaveDocument MigrateLegacy()
        {
            var doc = CreateDefault();
            doc.camp.gold = CqSaveStore.LoadGold(DefaultGold).ToString();
            doc.camp.questKills = CqSaveStore.LoadQuestKills(DefaultQuestKills);

            var levels = new List<BuildingLevelSaveEntry>();
            foreach (var id in BuildingCatalog.AllIds)
            {
                levels.Add(new BuildingLevelSaveEntry
                {
                    id = id,
                    level = CqSaveStore.LoadBuildingLevel(id)
                });
            }
            doc.camp.buildingLevels = levels.ToArray();

            var legacyPlacements = CqCampPlacementSave.Load();
            if (legacyPlacements.Length > 0)
            {
                var placements = new PlacementSaveEntry[legacyPlacements.Length];
                for (var i = 0; i < legacyPlacements.Length; i++)
                {
                    placements[i] = new PlacementSaveEntry
                    {
                        defId = legacyPlacements[i].defId,
                        gridLeft = legacyPlacements[i].gridLeft
                    };
                }
                doc.camp.placements = placements;
            }

            return doc;
        }

        static GameSaveDocument CreateDefault()
        {
            return new GameSaveDocument
            {
                version = GameSaveSchema.CurrentVersion,
                camp = new CampSaveSection
                {
                    gold = DefaultGold.ToString(),
                    questKills = DefaultQuestKills
                },
                expedition = new ExpeditionSaveSection(),
                idleChains = Array.Empty<IdleChainSaveEntry>(),
                campTaskSession = new CampTaskSessionSaveSection(),
                dailyCheckin = new DailyCheckinSaveSection()
            };
        }

        void CollectRuntime(GameSaveDocument doc)
        {
            doc.camp ??= new CampSaveSection();
            doc.expedition ??= new ExpeditionSaveSection();
            doc.campTaskSession ??= new CampTaskSessionSaveSection();
            doc.dailyCheckin ??= new DailyCheckinSaveSection();

            var gs = GameStateService.Instance;
            if (gs != null)
            {
                doc.camp.gold = gs.Gold.ToString();
                doc.camp.questKills = gs.QuestKills;
            }

            var buildings = BuildingService.Instance;
            if (buildings != null)
                doc.camp.buildingLevels = buildings.ExportLevelsForSave();

            doc.camp.placements = ExportPlacementsFromRegistry();
            doc.expedition = ExportExpedition();
            doc.idleChains = IdleChainService.Instance != null
                ? IdleChainService.Instance.ExportForSave()
                : doc.idleChains ?? Array.Empty<IdleChainSaveEntry>();
            doc.campTaskSession = CampTaskSessionService.Instance != null
                ? CampTaskSessionService.Instance.ExportForSave()
                : doc.campTaskSession ?? new CampTaskSessionSaveSection();
        }

        static PlacementSaveEntry[] ExportPlacementsFromRegistry()
        {
            var list = new List<PlacementSaveEntry>();
            foreach (var b in CqCampBuildingRegistry.All)
            {
                if (b == null || !b.isActiveAndEnabled || !b.IsPlayerPlaced)
                    continue;
                list.Add(new PlacementSaveEntry
                {
                    defId = b.DefId,
                    gridLeft = b.GridLeft
                });
            }
            return list.ToArray();
        }

        static ExpeditionSaveSection ExportExpedition()
        {
            var exp = ExpeditionService.Instance;
            if (exp == null)
                return new ExpeditionSaveSection();

            var snap = exp.RunSnapshot;
            return new ExpeditionSaveSection
            {
                loopActive = exp.RunLoopActive,
                phase = (int)snap.Phase,
                wave = snap.Wave
            };
        }

        static long ParseGold(string raw, long fallback)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return fallback;
            return long.TryParse(raw, out var v) ? v : fallback;
        }
    }
}
