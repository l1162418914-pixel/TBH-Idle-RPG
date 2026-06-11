using System;
using System.Collections.Generic;
using TBH.CQ.Gameplay.CampTask;
using TBH.CQ.Gameplay.Save;
using TBH.CQ.Presentation.Notification;
using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>每日签到：上线自动签到；完成番茄钟自动补最近漏签。</summary>
    public sealed class DailyCheckinService : MonoBehaviour
    {
        public static DailyCheckinService Instance { get; private set; }

        const long LoginSignGold = 80;
        const long MakeupSignGold = 50;
        const int SignCycleDays = 7;
        const long CycleGrandRewardGold = 1200;

        bool _campTaskHooked;
        CampTaskPhase _lastCampTaskPhase = CampTaskPhase.Idle;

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
            EnsureSection();
            AutoSignToday();
            TryHookCampTask();
        }

        void Update()
        {
            if (!_campTaskHooked)
                TryHookCampTask();
        }

        void OnDestroy()
        {
            if (CampTaskSessionService.Instance != null)
                CampTaskSessionService.Instance.Changed -= OnCampTaskChanged;

            if (Instance == this)
                Instance = null;
        }

        void TryHookCampTask()
        {
            var task = CampTaskSessionService.Instance;
            if (task == null)
                return;

            task.Changed -= OnCampTaskChanged;
            task.Changed += OnCampTaskChanged;
            _lastCampTaskPhase = task.Phase;
            _campTaskHooked = true;
        }

        void OnCampTaskChanged()
        {
            var task = CampTaskSessionService.Instance;
            if (task == null)
                return;

            var phase = task.Phase;
            if (_lastCampTaskPhase != CampTaskPhase.AllDone && phase == CampTaskPhase.AllDone)
                AutoMakeupOnPomodoroCompleted();

            _lastCampTaskPhase = phase;
        }

        void AutoSignToday()
        {
            var section = EnsureSection();
            var today = DateTime.UtcNow.Date;
            var todayKey = ToDayKey(today);

            if (string.Equals(section.lastSignedDateUtc, todayKey, StringComparison.Ordinal))
                return;

            if (TryParseDayKey(section.lastSignedDateUtc, out var lastSigned) && today > lastSigned)
            {
                var pending = BuildPendingSet(section.pendingMissedDatesUtc);
                for (var day = lastSigned.AddDays(1); day < today; day = day.AddDays(1))
                    pending.Add(ToDayKey(day));
                section.pendingMissedDatesUtc = ToSortedArray(pending);
            }

            section.lastSignedDateUtc = todayKey;
            GameStateService.Instance?.AddGold(LoginSignGold, "daily_checkin_login");
            var cycleReward = AdvanceCycleAndTryGrandReward(section, "daily_checkin_cycle");
            Notify(new NotificationRequest(
                NotificationTopic.Hint,
                NotificationChannel.Toast,
                cycleReward > 0
                    ? $"每日签到 +{LoginSignGold:N0} 金 · 满签大奖 +{cycleReward:N0} 金"
                    : $"每日签到 +{LoginSignGold:N0} 金 · 进度 {section.cycleProgress}/{SignCycleDays}",
                duration: 2.6f));
            GameSaveService.Instance?.Persist();
            CqStandaloneDiag.Write($"[Checkin] auto sign {todayKey}");
        }

        void AutoMakeupOnPomodoroCompleted()
        {
            var section = EnsureSection();
            var pending = new List<string>(section.pendingMissedDatesUtc ?? Array.Empty<string>());
            if (pending.Count == 0)
                return;

            pending.Sort(StringComparer.Ordinal);
            var target = pending[pending.Count - 1];
            pending.RemoveAt(pending.Count - 1);
            section.pendingMissedDatesUtc = pending.ToArray();
            section.autoMakeupCount++;

            GameStateService.Instance?.AddGold(MakeupSignGold, "daily_checkin_makeup");
            var cycleReward = AdvanceCycleAndTryGrandReward(section, "daily_checkin_cycle");
            Notify(new NotificationRequest(
                NotificationTopic.Hint,
                NotificationChannel.Toast,
                cycleReward > 0
                    ? $"番茄钟完成 · 自动补签 {target} +{MakeupSignGold:N0} 金 · 满签大奖 +{cycleReward:N0} 金"
                    : $"番茄钟完成 · 自动补签 {target} +{MakeupSignGold:N0} 金 · 进度 {section.cycleProgress}/{SignCycleDays}",
                duration: 3.2f));
            GameSaveService.Instance?.Persist();
            CqStandaloneDiag.Write($"[Checkin] auto makeup {target}");
        }

        static long AdvanceCycleAndTryGrandReward(DailyCheckinSaveSection section, string reason)
        {
            if (section == null)
                return 0;

            section.cycleProgress = Mathf.Max(0, section.cycleProgress) + 1;
            if (section.cycleProgress < SignCycleDays)
                return 0;

            section.cycleProgress = 0;
            section.cycleCompletedCount++;
            GameStateService.Instance?.AddGold(CycleGrandRewardGold, reason);
            CqStandaloneDiag.Write($"[Checkin] cycle complete #{section.cycleCompletedCount}");
            return CycleGrandRewardGold;
        }

        static DailyCheckinSaveSection EnsureSection()
        {
            var save = GameSaveService.Instance;
            if (save == null)
                return new DailyCheckinSaveSection();

            save.Current ??= new GameSaveDocument();
            save.Current.dailyCheckin ??= new DailyCheckinSaveSection();
            save.Current.dailyCheckin.pendingMissedDatesUtc ??= Array.Empty<string>();
            return save.Current.dailyCheckin;
        }

        static string ToDayKey(DateTime day) => day.ToString("yyyy-MM-dd");

        static bool TryParseDayKey(string key, out DateTime day)
        {
            day = default;
            if (string.IsNullOrWhiteSpace(key))
                return false;
            if (!DateTime.TryParse(key, out day))
                return false;
            day = day.Date;
            return true;
        }

        static HashSet<string> BuildPendingSet(string[] raw)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (raw == null)
                return set;
            for (var i = 0; i < raw.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(raw[i]))
                    continue;
                set.Add(raw[i]);
            }
            return set;
        }

        static string[] ToSortedArray(HashSet<string> set)
        {
            if (set == null || set.Count == 0)
                return Array.Empty<string>();

            var list = new List<string>(set);
            list.Sort(StringComparer.Ordinal);
            return list.ToArray();
        }

        static void Notify(in NotificationRequest request) =>
            NotificationService.Instance?.Notify(in request);
    }
}
