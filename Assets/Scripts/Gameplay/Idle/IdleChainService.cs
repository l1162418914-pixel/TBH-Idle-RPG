using System;
using System.Collections.Generic;
using TBH.CQ.Gameplay.Save;
using TBH.CQ.Presentation.Notification;
using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Gameplay.Idle
{
    /// <summary>
    /// 左营 Melvor 慢链：训练场等长时间低频率产金；离线续算；写入 cq_save_v1.idleChains。
    /// </summary>
    public sealed class IdleChainService : MonoBehaviour
    {
        public static IdleChainService Instance { get; private set; }

        readonly List<IdleChainRuntime> _active = new();
        float _saveTimer;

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
            if (!CqModules.IdleSlowChain)
                return;

            ImportFromSave();
            AccrueAll(forcePersist: true);
            CqStandaloneDiag.Write($"[IdleChain] ready active={_active.Count}");
        }

        void Update()
        {
            if (!CqModules.IdleSlowChain || _active.Count == 0)
                return;

            AccrueAll(forcePersist: false);

            _saveTimer += Time.deltaTime;
            if (_saveTimer >= 30f)
            {
                _saveTimer = 0f;
                GameSaveService.Instance?.Persist();
            }
        }

        void OnApplicationQuit() => GameSaveService.Instance?.Persist();

        public bool HasActive(string chainId)
        {
            foreach (var chain in _active)
            {
                if (chain.ChainId == chainId)
                    return true;
            }
            return false;
        }

        public bool TryStartTrainingSlow()
        {
            if (!CqModules.IdleSlowChain)
                return false;

            if (HasActive(IdleChainCatalog.TrainingSlow))
            {
                CqStandaloneDiag.Write("[IdleChain] training_slow already active");
                return false;
            }

            _active.Add(new IdleChainRuntime
            {
                ChainId = IdleChainCatalog.TrainingSlow,
                StartedAtUtc = DateTime.UtcNow,
                DurationSeconds = IdleChainCatalog.TrainingDurationSeconds,
                TotalGold = IdleChainCatalog.TrainingTotalGold,
            });

            GameSaveService.Instance?.Persist();
            CqStandaloneDiag.Write("[IdleChain] started training_slow");
            return true;
        }

        public string FormatTrainingStatus()
        {
            foreach (var chain in _active)
            {
                if (chain.ChainId != IdleChainCatalog.TrainingSlow)
                    continue;

                var elapsed = chain.ElapsedSeconds;
                var pct = Mathf.Clamp01(elapsed / chain.DurationSeconds);
                var remain = Mathf.Max(0f, chain.DurationSeconds - elapsed);
                return $"慢训练进行中\n已产 {chain.AccruedGold}/{chain.TotalGold} 金\n" +
                       $"进度 {pct * 100f:F0}% · 剩余 {FormatDuration(remain)}";
            }

            return "慢训练（Melvor 式）\n点「慢训」槽开启 · 8 小时慢产金\n离线可续";
        }

        public IdleChainSaveEntry[] ExportForSave()
        {
            if (_active.Count == 0)
                return Array.Empty<IdleChainSaveEntry>();

            var entries = new IdleChainSaveEntry[_active.Count];
            for (var i = 0; i < _active.Count; i++)
            {
                var c = _active[i];
                entries[i] = new IdleChainSaveEntry
                {
                    chainId = c.ChainId,
                    startedAtUtc = c.StartedAtUtc.ToString("o"),
                    durationSeconds = c.DurationSeconds,
                    accruedGold = c.AccruedGold,
                };
            }
            return entries;
        }

        void ImportFromSave()
        {
            _active.Clear();
            var doc = GameSaveService.Instance?.Current;
            if (doc?.idleChains == null)
                return;

            foreach (var entry in doc.idleChains)
            {
                if (string.IsNullOrEmpty(entry.chainId))
                    continue;
                if (!TryResolveConfig(entry.chainId, out var totalGold, out var duration))
                    continue;
                if (!DateTime.TryParse(entry.startedAtUtc, out var started))
                    continue;

                _active.Add(new IdleChainRuntime
                {
                    ChainId = entry.chainId,
                    StartedAtUtc = started.ToUniversalTime(),
                    DurationSeconds = entry.durationSeconds > 0f ? entry.durationSeconds : duration,
                    TotalGold = totalGold,
                    AccruedGold = Math.Max(0, entry.accruedGold),
                });
            }
        }

        void AccrueAll(bool forcePersist)
        {
            long totalDelta;
            var completed = AccrueChains(out totalDelta);
            if (totalDelta > 0)
                GameStateService.Instance?.AddGold(totalDelta, "idle_chain");

            if (completed > 0)
            {
                Notify(new NotificationRequest(
                    NotificationTopic.Hint,
                    NotificationChannel.VisualFirst,
                    "慢训练完成",
                    forceQuiet: true));
                CqStandaloneDiag.Write($"[IdleChain] completed {completed} chain(s)");
            }

            if (forcePersist || totalDelta > 0 || completed > 0)
                GameSaveService.Instance?.Persist();
        }

        int AccrueChains(out long totalDelta)
        {
            totalDelta = 0;
            var completed = 0;

            for (var i = _active.Count - 1; i >= 0; i--)
            {
                var chain = _active[i];
                var delta = chain.AccruePending();
                if (delta > 0)
                {
                    totalDelta += delta;
                    chain.AccruedGold += delta;
                }

                if (!chain.IsComplete)
                    continue;

                completed++;
                _active.RemoveAt(i);
            }

            return completed;
        }

        static bool TryResolveConfig(string chainId, out long totalGold, out float duration)
        {
            if (chainId == IdleChainCatalog.TrainingSlow)
            {
                totalGold = IdleChainCatalog.TrainingTotalGold;
                duration = IdleChainCatalog.TrainingDurationSeconds;
                return true;
            }

            totalGold = 0;
            duration = 0f;
            return false;
        }

        static string FormatDuration(float seconds)
        {
            if (seconds >= 3600f)
                return $"{seconds / 3600f:F1}h";
            if (seconds >= 60f)
                return $"{seconds / 60f:F0}m";
            return $"{seconds:F0}s";
        }

        static void Notify(in NotificationRequest request) =>
            NotificationService.Instance?.Notify(in request);

        sealed class IdleChainRuntime
        {
            public string ChainId;
            public DateTime StartedAtUtc;
            public float DurationSeconds;
            public long TotalGold;
            public long AccruedGold;

            public float ElapsedSeconds =>
                (float)Math.Min((DateTime.UtcNow - StartedAtUtc).TotalSeconds, DurationSeconds);

            public bool IsComplete => ElapsedSeconds >= DurationSeconds - 0.001f;

            public long AccruePending()
            {
                if (DurationSeconds <= 0f || TotalGold <= 0)
                    return 0;

                var expected = (long)Math.Floor(TotalGold * (ElapsedSeconds / DurationSeconds));
                expected = Math.Min(expected, TotalGold);
                return Math.Max(0, expected - AccruedGold);
            }
        }
    }
}
