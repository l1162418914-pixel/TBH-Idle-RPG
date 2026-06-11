using TBH.CQ.Gameplay;
using TBH.CQ.Gameplay.Save;
using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Camp
{
    /// <summary>玩家放置建筑：读档还原 + 写档同步（统一 cq_save_v1）。</summary>
    public sealed class CampPlacementService : MonoBehaviour
    {
        public static CampPlacementService Instance { get; private set; }

        int _restoredContentId = -1;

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

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void OnApplicationQuit() => SyncSaveFromRegistry();

        /// <summary>地图 Content 就绪且静态建筑占格登记后调用。</summary>
        public void RestorePlacements(RectTransform mapContent, float mapWidth)
        {
            if (!ShouldPersist() || mapContent == null)
                return;

            var contentId = mapContent.GetInstanceID();
            if (_restoredContentId == contentId)
                return;
            _restoredContentId = contentId;

            var saved = GameSaveService.Instance != null
                ? GameSaveService.Instance.GetPlacements()
                : System.Array.Empty<PlacementSaveEntry>();
            if (saved.Length == 0)
                return;

            var restored = 0;
            foreach (var record in saved)
            {
                if (string.IsNullOrEmpty(record.defId))
                    continue;
                if (!PlaceableBuildingCatalog.TryGet(record.defId, out var def))
                {
                    CqStandaloneDiag.Write($"[CampPlacement] skip unknown def {record.defId}");
                    continue;
                }
                if (!CqCampBuildingRegistry.CanPlace(record.gridLeft, def.GridWidth, mapWidth))
                {
                    CqStandaloneDiag.Write($"[CampPlacement] skip blocked {record.defId}@{record.gridLeft}");
                    continue;
                }

                CqCampBuilding.Spawn(mapContent, def, record.gridLeft);
                restored++;
            }

            if (restored > 0)
            {
                CqOverlayPassthrough.Refresh();
                CqStandaloneDiag.Write($"[CampPlacement] restored {restored}/{saved.Length}");
            }
        }

        /// <summary>从当前注册表重写布局档（仅玩家放置项）。</summary>
        public void SyncSaveFromRegistry()
        {
            if (!ShouldPersist())
                return;

            var list = new System.Collections.Generic.List<CqCampPlacementSave.Entry>();
            foreach (var b in CqCampBuildingRegistry.All)
            {
                if (b == null || !b.isActiveAndEnabled || !b.IsPlayerPlaced)
                    continue;
                list.Add(new CqCampPlacementSave.Entry
                {
                    defId = b.DefId,
                    gridLeft = b.GridLeft
                });
            }

            if (GameSaveService.Instance != null)
            {
                GameSaveService.Instance.Persist();
                CqStandaloneDiag.Write($"[CampPlacement] saved {list.Count} placements (unified)");
                return;
            }

            CqCampPlacementSave.Save(list.ToArray());
            CqCampPlacementSave.Flush();
            CqStandaloneDiag.Write($"[CampPlacement] saved {list.Count} placements");
        }

        public void ClearSave()
        {
            if (GameSaveService.Instance?.Current?.camp != null)
                GameSaveService.Instance.Current.camp.placements = System.Array.Empty<PlacementSaveEntry>();
            GameSaveService.Instance?.Persist();
            CqCampPlacementSave.DeleteAll();
            _restoredContentId = -1;
            CqStandaloneDiag.Write("[CampPlacement] cleared save");
        }

        static bool ShouldPersist() =>
            CqModules.SaveLoad && CqModules.BuildingPlacement;
    }
}
