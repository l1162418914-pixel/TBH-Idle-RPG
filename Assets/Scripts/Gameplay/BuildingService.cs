using System.Collections.Generic;
using TBH.CQ.Gameplay.Idle;
using TBH.CQ.Gameplay.Save;
using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>建筑等级 / 升级（扣金币 + 存档）。</summary>
    public sealed class BuildingService : MonoBehaviour
    {
        public static BuildingService Instance { get; private set; }

        readonly Dictionary<string, int> _levels = new();
        public event System.Action<string> StateChanged;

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

        public int GetLevel(string buildingId) =>
            _levels.TryGetValue(buildingId, out var lv) ? lv : 1;

        public int GetMaxLevel(string buildingId) =>
            BuildingCatalog.TryGet(buildingId, out var entry) ? entry.MaxLevel : 10;

        public int GetUpgradeCost(string buildingId) =>
            BuildingCatalog.GetUpgradeCost(buildingId, GetLevel(buildingId));

        public bool IsMaxLevel(string buildingId) =>
            GetLevel(buildingId) >= GetMaxLevel(buildingId);

        public void SetLevel(string buildingId, int level)
        {
            _levels[buildingId] = Mathf.Max(1, level);
            RaiseStateChanged("set_level");
        }

        public void LoadFromSave()
        {
            if (!CqModules.SaveLoad)
                return;

            _levels.Clear();
            foreach (var id in BuildingCatalog.AllIds)
                _levels[id] = 1;

            if (GameSaveService.Instance != null)
                GameSaveService.Instance.ApplyBuildingLevels(this);
            else
            {
                foreach (var id in BuildingCatalog.AllIds)
                    _levels[id] = CqSaveStore.LoadBuildingLevel(id);
            }

            RaiseStateChanged("loaded");
        }

        public BuildingLevelSaveEntry[] ExportLevelsForSave()
        {
            var list = new List<BuildingLevelSaveEntry>();
            foreach (var id in BuildingCatalog.AllIds)
            {
                list.Add(new BuildingLevelSaveEntry
                {
                    id = id,
                    level = GetLevel(id)
                });
            }
            return list.ToArray();
        }

        public void SaveLevels()
        {
            if (!CqModules.SaveLoad)
                return;
            GameSaveService.Instance?.Persist();
        }

        public string BuildPopupBody(string buildingId, string fallbackBody)
        {
            var lv = GetLevel(buildingId);
            var max = GetMaxLevel(buildingId);
            var cost = GetUpgradeCost(buildingId);
            var gs = GameStateService.Instance;

            string upgradeLine;
            if (IsMaxLevel(buildingId))
                upgradeLine = "已满级";
            else if (gs != null && !gs.CanAfford(cost))
                upgradeLine = $"升级消耗：{cost:N0} 金币（不足，当前 {gs.FormatGold()}）";
            else
                upgradeLine = $"升级消耗：{cost:N0} 金币";

            return $"Lv.{lv}/{max}\n{fallbackBody}\n\n{upgradeLine}{BuildIdleChainSection(buildingId)}";
        }

        static string BuildIdleChainSection(string buildingId)
        {
            if (!CqModules.IdleSlowChain || buildingId != "training")
                return string.Empty;
            if (IdleChainService.Instance == null)
                return string.Empty;
            return "\n\n" + IdleChainService.Instance.FormatTrainingStatus();
        }

        public void OnBuildingPopupOpened(string buildingId, string fallbackBody)
        {
            var body = BuildPopupBody(buildingId, fallbackBody);
            CqPopupService.Instance?.SetBodyText(body);
            CqStandaloneDiag.Write($"[Building] open {buildingId} Lv.{GetLevel(buildingId)}");
        }

        public void OnSlotClicked(string buildingId, int slotIndex)
        {
            CqStandaloneDiag.Write($"[Building] slot {slotIndex} @ {buildingId}");
            if (!CqModules.Buildings)
                return;

            if (CqModules.IdleSlowChain && buildingId == "training" && slotIndex == 0)
            {
                if (IdleChainService.Instance?.TryStartTrainingSlow() == true)
                    RefreshOpenPopup(buildingId);
            }
        }

        public bool TryUpgrade(string buildingId)
        {
            if (!CqModules.Buildings)
            {
                CqStandaloneDiag.Write($"[Building] upgrade {buildingId} (module off)");
                return false;
            }

            if (IsMaxLevel(buildingId))
            {
                CqStandaloneDiag.Write($"[Building] upgrade {buildingId} max level");
                RefreshOpenPopup(buildingId);
                return false;
            }

            var cost = GetUpgradeCost(buildingId);
            var gs = GameStateService.Instance;
            if (gs == null || !gs.TrySpendGold(cost, $"upgrade:{buildingId}"))
            {
                RefreshOpenPopup(buildingId);
                return false;
            }

            _levels[buildingId] = GetLevel(buildingId) + 1;
            if (CqModules.SaveLoad)
                SaveLevels();
            RaiseStateChanged("upgraded");

            CqStandaloneDiag.Write($"[Building] upgraded {buildingId} → Lv.{GetLevel(buildingId)}");
            RefreshOpenPopup(buildingId);
            return true;
        }

        void RefreshOpenPopup(string buildingId)
        {
            var popup = CqPopupService.Instance;
            if (popup == null || !popup.IsOpen || popup.CurrentSource == null)
                return;
            if (popup.CurrentSource.ContentId != buildingId)
                return;
            OnBuildingPopupOpened(buildingId, popup.CurrentSource.PopupBody);
        }

        void RaiseStateChanged(string reason) => StateChanged?.Invoke(reason ?? "unknown");
    }
}
