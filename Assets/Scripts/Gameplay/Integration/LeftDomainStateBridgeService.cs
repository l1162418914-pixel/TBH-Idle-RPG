using System;
using TBH.CQ.Gameplay.CampTask;
using UnityEngine;

namespace TBH.CQ.Gameplay
{
    public static class LeftDomainStateKeys
    {
        public const string Gold = "gold";
        public const string QuestKills = "quest.kills";
        public const string QuestTarget = "quest.target";
        public const string BuildingBlacksmithLevel = "building.blacksmith.level";
        public const string BuildingTrainingLevel = "building.training.level";
        public const string BuildingWarehouseLevel = "building.warehouse.level";
        public const string BuildingTotalLevels = "building.total_levels";
        public const string CampTaskActive = "camp_task.active";
        public const string CampTaskPhase = "camp_task.phase";
        public const string CampTaskTaskCount = "camp_task.task_count";
        public const string CampTaskCurrentTaskIndex = "camp_task.current_task_index";
        public const string CampTaskPhaseRemainingSeconds = "camp_task.phase_remaining_seconds";
        public const string CampTaskRestMinutes = "camp_task.rest_minutes";
        public const string CampTaskAutoAdvance = "camp_task.auto_advance";
        public const string CapturedAtUtcTicks = "meta.captured_at_utc_ticks";
    }

    public readonly struct LeftDomainStateSnapshot
    {
        public const int InterfaceVersion = 1;

        public long CapturedAtUtcTicks { get; }
        public long Gold { get; }
        public int QuestKills { get; }
        public int QuestTarget { get; }
        public int BlacksmithLevel { get; }
        public int TrainingLevel { get; }
        public int WarehouseLevel { get; }
        public int TotalBuildingLevels { get; }
        public bool CampTaskActive { get; }
        public CampTaskPhase CampTaskPhase { get; }
        public int CampTaskTaskCount { get; }
        public int CampTaskCurrentTaskIndex { get; }
        public float CampTaskPhaseRemainingSeconds { get; }
        public int CampTaskRestMinutes { get; }
        public bool CampTaskAutoAdvance { get; }

        public LeftDomainStateSnapshot(
            long capturedAtUtcTicks,
            long gold,
            int questKills,
            int questTarget,
            int blacksmithLevel,
            int trainingLevel,
            int warehouseLevel,
            int totalBuildingLevels,
            bool campTaskActive,
            CampTaskPhase campTaskPhase,
            int campTaskTaskCount,
            int campTaskCurrentTaskIndex,
            float campTaskPhaseRemainingSeconds,
            int campTaskRestMinutes,
            bool campTaskAutoAdvance)
        {
            CapturedAtUtcTicks = capturedAtUtcTicks;
            Gold = gold;
            QuestKills = questKills;
            QuestTarget = questTarget;
            BlacksmithLevel = blacksmithLevel;
            TrainingLevel = trainingLevel;
            WarehouseLevel = warehouseLevel;
            TotalBuildingLevels = totalBuildingLevels;
            CampTaskActive = campTaskActive;
            CampTaskPhase = campTaskPhase;
            CampTaskTaskCount = campTaskTaskCount;
            CampTaskCurrentTaskIndex = campTaskCurrentTaskIndex;
            CampTaskPhaseRemainingSeconds = campTaskPhaseRemainingSeconds;
            CampTaskRestMinutes = campTaskRestMinutes;
            CampTaskAutoAdvance = campTaskAutoAdvance;
        }

        public bool TryGetLong(string key, out long value)
        {
            switch (key)
            {
                case LeftDomainStateKeys.Gold:
                    value = Gold;
                    return true;
                case LeftDomainStateKeys.CapturedAtUtcTicks:
                    value = CapturedAtUtcTicks;
                    return true;
                default:
                    value = default;
                    return false;
            }
        }

        public bool TryGetInt(string key, out int value)
        {
            switch (key)
            {
                case LeftDomainStateKeys.QuestKills:
                    value = QuestKills;
                    return true;
                case LeftDomainStateKeys.QuestTarget:
                    value = QuestTarget;
                    return true;
                case LeftDomainStateKeys.BuildingBlacksmithLevel:
                    value = BlacksmithLevel;
                    return true;
                case LeftDomainStateKeys.BuildingTrainingLevel:
                    value = TrainingLevel;
                    return true;
                case LeftDomainStateKeys.BuildingWarehouseLevel:
                    value = WarehouseLevel;
                    return true;
                case LeftDomainStateKeys.BuildingTotalLevels:
                    value = TotalBuildingLevels;
                    return true;
                case LeftDomainStateKeys.CampTaskTaskCount:
                    value = CampTaskTaskCount;
                    return true;
                case LeftDomainStateKeys.CampTaskCurrentTaskIndex:
                    value = CampTaskCurrentTaskIndex;
                    return true;
                case LeftDomainStateKeys.CampTaskRestMinutes:
                    value = CampTaskRestMinutes;
                    return true;
                case LeftDomainStateKeys.CampTaskPhase:
                    value = (int)CampTaskPhase;
                    return true;
                default:
                    value = default;
                    return false;
            }
        }

        public bool TryGetFloat(string key, out float value)
        {
            switch (key)
            {
                case LeftDomainStateKeys.CampTaskPhaseRemainingSeconds:
                    value = CampTaskPhaseRemainingSeconds;
                    return true;
                default:
                    value = default;
                    return false;
            }
        }

        public bool TryGetBool(string key, out bool value)
        {
            switch (key)
            {
                case LeftDomainStateKeys.CampTaskActive:
                    value = CampTaskActive;
                    return true;
                case LeftDomainStateKeys.CampTaskAutoAdvance:
                    value = CampTaskAutoAdvance;
                    return true;
                default:
                    value = default;
                    return false;
            }
        }
    }

    public readonly struct LeftDomainStateEvent
    {
        public string Reason { get; }
        public LeftDomainStateSnapshot Snapshot { get; }

        public LeftDomainStateEvent(string reason, LeftDomainStateSnapshot snapshot)
        {
            Reason = reason ?? "unknown";
            Snapshot = snapshot;
        }
    }

    /// <summary>左侧营地聚合快照：给右侧系统订阅消费，不承载数值逻辑。</summary>
    public sealed class LeftDomainStateBridgeService : MonoBehaviour
    {
        public static LeftDomainStateBridgeService Instance { get; private set; }

        public event Action<LeftDomainStateSnapshot> SnapshotChanged;
        public event Action<LeftDomainStateEvent> StateEventRaised;

        LeftDomainStateSnapshot _lastSnapshot;

        public LeftDomainStateSnapshot Snapshot => _lastSnapshot;
        public int InterfaceVersion => LeftDomainStateSnapshot.InterfaceVersion;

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
            BindSources();
            Publish("bridge.ready");
        }

        void OnDestroy()
        {
            UnbindSources();
            if (Instance == this)
                Instance = null;
        }

        public LeftDomainStateSnapshot CaptureSnapshot() => BuildSnapshot();
        public bool TryReadLong(string key, out long value) => _lastSnapshot.TryGetLong(key, out value);
        public bool TryReadInt(string key, out int value) => _lastSnapshot.TryGetInt(key, out value);
        public bool TryReadFloat(string key, out float value) => _lastSnapshot.TryGetFloat(key, out value);
        public bool TryReadBool(string key, out bool value) => _lastSnapshot.TryGetBool(key, out value);

        void BindSources()
        {
            if (GameStateService.Instance != null)
                GameStateService.Instance.StateChanged += OnGameStateChanged;
            if (BuildingService.Instance != null)
                BuildingService.Instance.StateChanged += OnBuildingStateChanged;
            if (CampTaskSessionService.Instance != null)
                CampTaskSessionService.Instance.Changed += OnCampTaskChanged;
        }

        void UnbindSources()
        {
            if (GameStateService.Instance != null)
                GameStateService.Instance.StateChanged -= OnGameStateChanged;
            if (BuildingService.Instance != null)
                BuildingService.Instance.StateChanged -= OnBuildingStateChanged;
            if (CampTaskSessionService.Instance != null)
                CampTaskSessionService.Instance.Changed -= OnCampTaskChanged;
        }

        void OnGameStateChanged(string reason) => Publish($"game_state.{reason}");
        void OnBuildingStateChanged(string reason) => Publish($"building.{reason}");
        void OnCampTaskChanged() => Publish("camp_task.changed");

        void Publish(string reason)
        {
            _lastSnapshot = BuildSnapshot();
            SnapshotChanged?.Invoke(_lastSnapshot);
            StateEventRaised?.Invoke(new LeftDomainStateEvent(reason, _lastSnapshot));
        }

        static LeftDomainStateSnapshot BuildSnapshot()
        {
            var gs = GameStateService.Instance;
            var bs = BuildingService.Instance;
            var taskSvc = CampTaskSessionService.Instance;
            var task = taskSvc != null ? taskSvc.Snapshot : default;

            var blacksmith = bs != null ? bs.GetLevel("blacksmith") : 1;
            var training = bs != null ? bs.GetLevel("training") : 1;
            var warehouse = bs != null ? bs.GetLevel("warehouse") : 1;

            return new LeftDomainStateSnapshot(
                DateTime.UtcNow.Ticks,
                gs?.Gold ?? 0,
                gs?.QuestKills ?? 0,
                gs?.QuestTarget ?? 0,
                blacksmith,
                training,
                warehouse,
                blacksmith + training + warehouse,
                task.Active && task.Phase != CampTaskPhase.AllDone,
                task.Phase,
                task.TaskCount,
                task.CurrentTaskIndex,
                task.PhaseRemainingSeconds,
                task.RestDurationMinutes,
                task.AutoAdvance);
        }
    }
}
