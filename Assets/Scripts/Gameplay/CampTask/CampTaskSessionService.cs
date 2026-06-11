using System;
using TBH.CQ.Gameplay.Save;
using TBH.CQ.Presentation;
using TBH.CQ.Presentation.Notification;
using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Gameplay.CampTask
{
    /// <summary>
    /// 左营任务循环：定计划 → 任务倒计时 → 收获 → 休息 5 分 → 点一下继续下一项。
    /// </summary>
    public sealed class CampTaskSessionService : MonoBehaviour
    {
        public static CampTaskSessionService Instance { get; private set; }

        CampTaskPhase _phase = CampTaskPhase.Idle;
        int _currentTaskIndex;
        float[] _taskDurationSeconds = Array.Empty<float>();
        float _restSeconds = CampTaskCatalog.DefaultRestSeconds;
        bool _autoAdvance = true;
        DateTime _phaseStartedAtUtc;
        float _saveTimer;

        public event Action Changed;

        public bool SessionActive => _phase != CampTaskPhase.Idle && _phase != CampTaskPhase.AllDone;
        public bool HasPlan => _taskDurationSeconds.Length > 0;
        public CampTaskPhase Phase => _phase;
        public bool AutoAdvance => _autoAdvance;
        public int RestDurationMinutes => Mathf.RoundToInt(_restSeconds / 60f);

        public CampTaskSessionSnapshot Snapshot => BuildSnapshot();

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

        void Start()
        {
            if (!CqModules.CampTaskQueue)
                return;

            ImportFromSave();
            CqCampTaskStrip.EnsureInstance();
            CqCampTaskActivityView.EnsureInstance();
            RefreshStrip();
            CqStandaloneDiag.Write($"[CampTask] ready phase={_phase} tasks={_taskDurationSeconds.Length}");
        }

        void Update()
        {
            if (!CqModules.CampTaskQueue || _phase == CampTaskPhase.Idle)
                return;

            var prevPhase = _phase;
            TickPhaseTransitions();

            if (_phase != prevPhase)
            {
                RefreshStrip();
                Changed?.Invoke();
            }
            else if (_phase == CampTaskPhase.TaskRunning || _phase == CampTaskPhase.Rest)
            {
                RefreshStrip();
            }

            _saveTimer += Time.deltaTime;
            if (_saveTimer >= 15f && SessionActive)
            {
                _saveTimer = 0f;
                GameSaveService.Instance?.Persist();
            }
        }

        void OnApplicationQuit() => GameSaveService.Instance?.Persist();

        public void OpenPlanPanel()
        {
            if (!CqModules.CampTaskQueue)
                return;

            if (SessionActive)
            {
                CqStandaloneDiag.Write("[CampTask] plan blocked — session active");
                return;
            }

            if (_phase == CampTaskPhase.AllDone)
                ResetSession();

            CqCampTaskPanel.EnsureInstance().Open();
        }

        public void OpenPlanPanelAtClientRect(RectInt anchorClientRect)
        {
            if (!CqModules.CampTaskQueue)
                return;

            if (SessionActive)
            {
                CqStandaloneDiag.Write("[CampTask] plan blocked — session active");
                return;
            }

            if (_phase == CampTaskPhase.AllDone)
                ResetSession();

            CqCampTaskPanel.EnsureInstance().OpenAtClientRect(anchorClientRect);
        }

        public bool TryStartSession(int[] durationMinutes, int restMinutes, bool autoAdvance)
        {
            if (!CqModules.CampTaskQueue || durationMinutes == null)
                return false;

            if (durationMinutes.Length < CampTaskCatalog.MinTaskCount ||
                durationMinutes.Length > CampTaskCatalog.MaxTaskCount)
                return false;

            if (SessionActive)
                return false;

            _taskDurationSeconds = new float[durationMinutes.Length];
            for (var i = 0; i < durationMinutes.Length; i++)
            {
                var minutes = durationMinutes[i];
                if (minutes <= 0)
                    return false;
                _taskDurationSeconds[i] = minutes * 60f;
            }

            _currentTaskIndex = 0;
            _phase = CampTaskPhase.TaskRunning;
            _restSeconds = Mathf.Max(60f, restMinutes * 60f);
            _autoAdvance = autoAdvance;
            _phaseStartedAtUtc = DateTime.UtcNow;

            FocusCampQuiet();
            NotifyHint($"任务 1/{_taskDurationSeconds.Length} 开始");
            CqCampTaskPanel.EnsureInstance().Close();
            RefreshStrip();
            Changed?.Invoke();
            GameSaveService.Instance?.Persist();
            CqStandaloneDiag.Write($"[CampTask] started {_taskDurationSeconds.Length} task(s)");
            return true;
        }

        public void TryHarvest()
        {
            if (_phase != CampTaskPhase.ReadyToHarvest)
                return;

            GameStateService.Instance?.AddGold(CampTaskCatalog.HarvestGold, "camp_task");
            Notify(new NotificationRequest(
                NotificationTopic.GoldGained,
                NotificationChannel.VisualFirst,
                $"+{CampTaskCatalog.HarvestGold} 金",
                forceQuiet: true));

            var isLast = _currentTaskIndex >= _taskDurationSeconds.Length - 1;
            if (isLast)
            {
                _phase = CampTaskPhase.AllDone;
                NotifyHint("今日任务全部完成");
            }
            else
            {
                _phase = CampTaskPhase.Rest;
                _phaseStartedAtUtc = DateTime.UtcNow;
                NotifyHint($"休息 {RestDurationMinutes} 分钟");
            }

            RefreshStrip();
            Changed?.Invoke();
            GameSaveService.Instance?.Persist();
        }

        public void TryContinueAfterRest()
        {
            if (_phase != CampTaskPhase.RestDone)
                return;

            _currentTaskIndex++;
            _phase = CampTaskPhase.TaskRunning;
            _phaseStartedAtUtc = DateTime.UtcNow;

            NotifyHint($"任务 {_currentTaskIndex + 1}/{_taskDurationSeconds.Length} 开始");
            RefreshStrip();
            Changed?.Invoke();
            GameSaveService.Instance?.Persist();
        }

        public void EndRestEarly()
        {
            if (_phase != CampTaskPhase.Rest)
                return;

            if (_autoAdvance)
            {
                if (_currentTaskIndex >= _taskDurationSeconds.Length - 1)
                {
                    _phase = CampTaskPhase.AllDone;
                    _phaseStartedAtUtc = DateTime.UtcNow;
                    NotifyHint("今日任务全部完成");
                    RefreshStrip();
                    Changed?.Invoke();
                    GameSaveService.Instance?.Persist();
                    return;
                }

                _currentTaskIndex++;
                _phase = CampTaskPhase.TaskRunning;
                _phaseStartedAtUtc = DateTime.UtcNow;
                NotifyHint($"休息结束 · 自动开始任务 {_currentTaskIndex + 1}/{_taskDurationSeconds.Length}");
            }
            else
            {
                _phase = CampTaskPhase.RestDone;
                _phaseStartedAtUtc = DateTime.UtcNow;
                var next = _currentTaskIndex + 2;
                NotifyHint($"休息结束 · 点一下开始任务 {next}");
            }

            RefreshStrip();
            Changed?.Invoke();
            GameSaveService.Instance?.Persist();
        }

        public void DismissAllDone()
        {
            if (_phase != CampTaskPhase.AllDone)
                return;

            ResetSession();
        }

        public void CancelSession()
        {
            if (_phase == CampTaskPhase.Idle)
                return;

            ResetSession();
            NotifyHint("任务计划已取消");
        }

        public CampTaskSessionSaveSection ExportForSave()
        {
            if (_phase == CampTaskPhase.Idle)
                return new CampTaskSessionSaveSection();

            var durations = new int[_taskDurationSeconds.Length];
            for (var i = 0; i < _taskDurationSeconds.Length; i++)
                durations[i] = Mathf.RoundToInt(_taskDurationSeconds[i]);

            return new CampTaskSessionSaveSection
            {
                active = SessionActive || _phase == CampTaskPhase.AllDone,
                phase = (int)_phase,
                currentTaskIndex = _currentTaskIndex,
                taskDurationSeconds = durations,
                phaseStartedAtUtc = _phaseStartedAtUtc.ToString("o"),
                restSeconds = Mathf.RoundToInt(_restSeconds),
                autoAdvance = _autoAdvance
            };
        }

        void ImportFromSave()
        {
            var section = GameSaveService.Instance?.Current?.campTaskSession;
            if (section == null || !section.active || section.taskDurationSeconds == null ||
                section.taskDurationSeconds.Length == 0)
                return;

            if (!DateTime.TryParse(section.phaseStartedAtUtc, out var started))
                return;

            _taskDurationSeconds = new float[section.taskDurationSeconds.Length];
            for (var i = 0; i < section.taskDurationSeconds.Length; i++)
                _taskDurationSeconds[i] = Mathf.Max(1f, section.taskDurationSeconds[i]);

            _currentTaskIndex = Mathf.Clamp(section.currentTaskIndex, 0, _taskDurationSeconds.Length - 1);
            _phase = (CampTaskPhase)Mathf.Clamp(section.phase, 0, (int)CampTaskPhase.AllDone);
            _restSeconds = section.restSeconds > 0 ? section.restSeconds : CampTaskCatalog.DefaultRestSeconds;
            _autoAdvance = section.autoAdvance || section.restSeconds <= 0;
            _phaseStartedAtUtc = started.ToUniversalTime();

            AdvancePhaseForOfflineElapsed();
            RefreshStrip();
        }

        void AdvancePhaseForOfflineElapsed()
        {
            while (true)
            {
                var total = GetPhaseTotalSeconds();
                var elapsed = (float)(DateTime.UtcNow - _phaseStartedAtUtc).TotalSeconds;
                if (elapsed < total - 0.001f)
                    return;

                switch (_phase)
                {
                    case CampTaskPhase.TaskRunning:
                        _phase = CampTaskPhase.ReadyToHarvest;
                        _phaseStartedAtUtc = DateTime.UtcNow;
                        return;

                    case CampTaskPhase.Rest:
                        if (_autoAdvance)
                        {
                            if (_currentTaskIndex >= _taskDurationSeconds.Length - 1)
                            {
                                _phase = CampTaskPhase.AllDone;
                                _phaseStartedAtUtc = DateTime.UtcNow;
                                return;
                            }

                            _currentTaskIndex++;
                            _phase = CampTaskPhase.TaskRunning;
                            _phaseStartedAtUtc = DateTime.UtcNow;
                            continue;
                        }
                        _phase = CampTaskPhase.RestDone;
                        _phaseStartedAtUtc = DateTime.UtcNow;
                        return;

                    default:
                        return;
                }
            }
        }

        void TickPhaseTransitions()
        {
            if (_phase != CampTaskPhase.TaskRunning && _phase != CampTaskPhase.Rest)
                return;

            var total = GetPhaseTotalSeconds();
            var elapsed = (float)(DateTime.UtcNow - _phaseStartedAtUtc).TotalSeconds;
            if (elapsed < total - 0.001f)
                return;

            if (_phase == CampTaskPhase.TaskRunning)
            {
                _phase = CampTaskPhase.ReadyToHarvest;
                _phaseStartedAtUtc = DateTime.UtcNow;
                NotifyHint("可以收获了 · 点一下收");
            }
            else if (_phase == CampTaskPhase.Rest)
            {
                if (_autoAdvance)
                {
                    if (_currentTaskIndex >= _taskDurationSeconds.Length - 1)
                    {
                        _phase = CampTaskPhase.AllDone;
                        _phaseStartedAtUtc = DateTime.UtcNow;
                        NotifyHint("今日任务全部完成");
                        GameSaveService.Instance?.Persist();
                        return;
                    }

                    _currentTaskIndex++;
                    _phase = CampTaskPhase.TaskRunning;
                    _phaseStartedAtUtc = DateTime.UtcNow;
                    NotifyHint($"休息结束 · 自动开始任务 {_currentTaskIndex + 1}/{_taskDurationSeconds.Length}");
                }
                else
                {
                    _phase = CampTaskPhase.RestDone;
                    _phaseStartedAtUtc = DateTime.UtcNow;
                    var next = _currentTaskIndex + 2;
                    NotifyHint($"准备好了 · 点一下开始任务 {next}");
                }
            }

            GameSaveService.Instance?.Persist();
        }

        void ResetSession()
        {
            _phase = CampTaskPhase.Idle;
            _currentTaskIndex = 0;
            _taskDurationSeconds = Array.Empty<float>();
            _phaseStartedAtUtc = default;
            CqCampTaskStrip.Instance?.Hide();
            CqCampTaskActivityView.Instance?.Sync(Snapshot);
            Changed?.Invoke();
            GameSaveService.Instance?.Persist();
        }

        float GetPhaseTotalSeconds()
        {
            switch (_phase)
            {
                case CampTaskPhase.TaskRunning:
                    return _taskDurationSeconds[_currentTaskIndex];
                case CampTaskPhase.Rest:
                    return _restSeconds;
                default:
                    return 0f;
            }
        }

        float GetPhaseElapsedSeconds()
        {
            if (_phase == CampTaskPhase.Idle || _phase == CampTaskPhase.AllDone)
                return 0f;
            if (_phase == CampTaskPhase.ReadyToHarvest || _phase == CampTaskPhase.RestDone)
                return 0f;

            return (float)(DateTime.UtcNow - _phaseStartedAtUtc).TotalSeconds;
        }

        int GetCurrentTaskDurationMinutes()
        {
            if (_taskDurationSeconds.Length == 0 || _currentTaskIndex < 0 ||
                _currentTaskIndex >= _taskDurationSeconds.Length)
                return 0;
            return Mathf.RoundToInt(_taskDurationSeconds[_currentTaskIndex] / 60f);
        }

        CampTaskSessionSnapshot BuildSnapshot()
        {
            var total = GetPhaseTotalSeconds();
            var elapsed = GetPhaseElapsedSeconds();
            return new CampTaskSessionSnapshot(
                _phase != CampTaskPhase.Idle,
                _phase,
                _currentTaskIndex,
                _taskDurationSeconds.Length,
                elapsed,
                total,
                GetCurrentTaskDurationMinutes(),
                RestDurationMinutes,
                _autoAdvance);
        }

        void RefreshStrip()
        {
            var strip = CqCampTaskStrip.EnsureInstance();
            if (_phase == CampTaskPhase.Idle)
            {
                strip.Hide();
                return;
            }

            strip.Show(BuildStripText(), NeedsStripAction());
            CqCampTaskActivityView.Instance?.Sync(Snapshot);
        }

        string ActivityPrefix()
        {
            if (_phase != CampTaskPhase.TaskRunning && _phase != CampTaskPhase.ReadyToHarvest)
                return string.Empty;

            var kind = CampTaskActivityCatalog.KindForTaskIndex(_currentTaskIndex);
            return _phase == CampTaskPhase.ReadyToHarvest
                ? CampTaskActivityCatalog.HarvestVerb(kind)
                : CampTaskActivityCatalog.RunningVerb(kind);
        }

        string BuildStripText()
        {
            var snap = Snapshot;
            var prefix = ActivityPrefix();
            var lead = string.IsNullOrEmpty(prefix) ? string.Empty : $"{prefix} · ";
            switch (_phase)
            {
                case CampTaskPhase.TaskRunning:
                    return $"{lead}任务 {snap.CurrentTaskIndex + 1}/{snap.TaskCount} · 还剩 {FormatClock(snap.PhaseRemainingSeconds)}";

                case CampTaskPhase.ReadyToHarvest:
                    return $"{lead} · 点运行条收获";

                case CampTaskPhase.Rest:
                    return snap.AutoAdvance
                        ? $"休息 {snap.RestDurationMinutes} 分钟 · {FormatClock(snap.PhaseRemainingSeconds)} · 点一下提前结束"
                        : $"休息 {snap.RestDurationMinutes} 分钟 · {FormatClock(snap.PhaseRemainingSeconds)} · 点一下结束休息";

                case CampTaskPhase.RestDone:
                    var nextTask = Mathf.Min(snap.CurrentTaskIndex + 2, snap.TaskCount);
                    return snap.AutoAdvance
                        ? $"准备好了 · 自动开始任务 {nextTask}"
                        : $"准备好了 · 点一下开始任务 {nextTask}";

                case CampTaskPhase.AllDone:
                    return "今日任务全部完成 · 点一下关闭";

                default:
                    return string.Empty;
            }
        }

        static bool NeedsStripAction()
        {
            var phase = Instance?._phase ?? CampTaskPhase.Idle;
            if (phase == CampTaskPhase.Rest)
                return true;
            return phase is CampTaskPhase.ReadyToHarvest or CampTaskPhase.RestDone or CampTaskPhase.AllDone;
        }

        public void HandleStripClick()
        {
            switch (_phase)
            {
                case CampTaskPhase.ReadyToHarvest:
                    TryHarvest();
                    break;
                case CampTaskPhase.RestDone:
                    TryContinueAfterRest();
                    break;
                case CampTaskPhase.Rest:
                    EndRestEarly();
                    break;
                case CampTaskPhase.AllDone:
                    DismissAllDone();
                    break;
            }
        }

        static void FocusCampQuiet()
        {
            if (!CqModules.StageBandPresentation)
                return;
            StageBandPresentationService.Instance?.NotifyClick(StageBandClickZone.Camp);
        }

        static string FormatClock(float seconds)
        {
            var total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            var m = total / 60;
            var s = total % 60;
            return $"{m}:{s:00}";
        }

        static void NotifyHint(string message) =>
            Notify(new NotificationRequest(
                NotificationTopic.Hint,
                NotificationChannel.VisualFirst,
                message,
                forceQuiet: true));

        static void Notify(in NotificationRequest request) =>
            NotificationService.Instance?.Notify(in request);
    }
}
