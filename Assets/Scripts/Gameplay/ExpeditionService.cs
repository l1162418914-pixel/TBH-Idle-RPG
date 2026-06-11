using System.Collections.Generic;
using TBH.CQ.Gameplay.CampTask;
using TBH.CQ.Gameplay.Expedition;
using TBH.CQ.Presentation;
using TBH.CQ.Presentation.Notification;
using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>
    /// 远征挂机门面：Presentation 开/关、绑定 lane/view、音频反馈。
    /// 循环逻辑在 <see cref="ExpeditionRunController"/>；UI 提示走 <see cref="NotificationService"/>。
    /// </summary>
    public sealed class ExpeditionService : MonoBehaviour
    {
        public static ExpeditionService Instance { get; private set; }

        readonly ExpeditionRunController _run = new();
        readonly List<IExpeditionRunListener> _listeners = new();
        ICombatView _combatView;
        IExpeditionLaneVisuals _laneVisuals = ExpeditionLaneVisualsStub.Instance;
        IExpeditionEncounterProvider _encounterProvider = ExpeditionEncounterStub.Instance;
        ExpeditionRunRuntimeProfile _runtimeProfile = ExpeditionRunRuntimeProfile.Default;
        bool _bound;
        bool _presentationHooked;
        bool _bridgeBound;

        public bool RunLoopActive => _run.LoopActive;
        public ExpeditionRunSnapshot RunSnapshot => _run.Snapshot;

        public event System.Action<ExpeditionRunSnapshot> RunPhaseChanged;
        public event System.Action<int, long> WaveRewarded;

        public void AddListener(IExpeditionRunListener listener)
        {
            if (listener != null && !_listeners.Contains(listener))
                _listeners.Add(listener);
        }

        public void RemoveListener(IExpeditionRunListener listener)
        {
            if (listener != null)
                _listeners.Remove(listener);
        }

        public void BindCombatView(ICombatView combatView)
        {
            _combatView = combatView;
            if (MapSegmentScrollController.Instance != null)
                _run.Bind(MapSegmentScrollController.Instance, _combatView);
        }

        /// <summary>替换远征带装饰（路径、敌人占位等）。</summary>
        public void SetLaneVisuals(IExpeditionLaneVisuals visuals) =>
            _laneVisuals = visuals ?? ExpeditionLaneVisualsStub.Instance;

        /// <summary>替换遭遇表（波次奖励、接战 tick 等）；接好后需扩展 RunController。</summary>
        public void SetEncounterProvider(IExpeditionEncounterProvider provider) =>
            _encounterProvider = provider ?? ExpeditionEncounterStub.Instance;

        public IExpeditionEncounterProvider EncounterProvider => _encounterProvider;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            _run.PhaseChanged += OnRunPhaseChanged;
            _run.WaveCleared += OnWaveCleared;
            _run.RunSettled += OnRunSettled;
        }

        void OnDestroy()
        {
            _run.PhaseChanged -= OnRunPhaseChanged;
            _run.WaveCleared -= OnWaveCleared;
            _run.RunSettled -= OnRunSettled;

            if (StageBandPresentationService.Instance != null)
                StageBandPresentationService.Instance.Changed -= OnPresentationChanged;
            if (Instance == this)
                Instance = null;
        }

        void Start()
        {
            TryBindViews();
            TryHookPresentation();
            TryBindLeftDomainBridge();
            RefreshRuntimeProfileFromBridge();
            if (CqModules.ExpeditionDemo)
            {
                CqStandaloneDiag.Write("[Expedition] idle loop ready — 点右栏或 Hud「战」");
                Notify(new NotificationRequest(
                    NotificationTopic.Hint,
                    NotificationChannel.Toast,
                    "点右栏 / 「战」开启挂机",
                    duration: 4f));
            }
        }

        void Update()
        {
            if (!CqModules.ExpeditionDemo)
                return;

            if (!_presentationHooked)
                TryHookPresentation();
            if (!_bridgeBound && LeftDomainStateBridgeService.Instance != null)
                TryBindLeftDomainBridge();

            if (!_bound)
                TryBindViews();

            if (Input.GetKeyDown(KeyCode.F5))
                ToggleRunLoop();

            _run.Tick(Time.deltaTime);
        }

        void TryHookPresentation()
        {
            var svc = StageBandPresentationService.Instance;
            if (svc == null)
                return;
            svc.Changed -= OnPresentationChanged;
            svc.Changed += OnPresentationChanged;
            _presentationHooked = true;
        }

        void OnPresentationChanged(StageBandPresentationSnapshot snap)
        {
            if (!CqModules.ExpeditionDemo)
                return;

            switch (snap.LastClickZone)
            {
                case StageBandClickZone.Map:
                    StartRunLoop();
                    break;
                case StageBandClickZone.Camp:
                    StopRunLoop();
                    break;
            }
        }

        void TryBindViews()
        {
            var shell = ShellBootstrap.Instance;
            if (shell == null || shell.MapSegmentContent == null)
                return;

            var lane = MapSegmentScrollController.Instance;
            if (lane == null)
                return;

            _combatView = CombatViewStub.EnsureInstance();
            _combatView.EnsureBuilt(shell.MapSegmentContent);
            _run.Bind(lane, _combatView);
            _laneVisuals.Bind(shell.MapSegmentContent);
            _bound = true;
        }

        public void TriggerDemo() => ToggleRunLoop();

        public void ToggleRunLoop()
        {
            if (_run.LoopActive)
                StopRunLoop();
            else
                StartRunLoop();
        }

        public void StartRunLoop()
        {
            if (!CqModules.ExpeditionDemo || _run.LoopActive)
                return;

            var pres = StageBandPresentationService.Instance;
            if (pres != null && pres.Focus != StageBandFocus.Map)
                pres.NotifyClick(StageBandClickZone.Map);

            RefreshRuntimeProfileFromBridge();
            _run.ApplyRuntimeProfile(in _runtimeProfile);
            _run.StartLoop();
        }

        public void StopRunLoop()
        {
            if (!_run.LoopActive && _run.Snapshot.Phase == ExpeditionRunPhase.Idle)
                return;

            _run.StopLoop();

            StageBandPresentationService.Instance?.SetCombatEngaged(false);
            if (CqModules.ExpeditionLaneVisuals)
                _laneVisuals.Clear();
            Notify(new NotificationRequest(
                NotificationTopic.RunLoopStopped,
                NotificationChannel.Toast,
                "挂机已停 · 回营 Quiet",
                duration: 2.5f));
        }

        void OnRunPhaseChanged(ExpeditionRunSnapshot snap)
        {
            StageBandPresentationService.Instance?.SetCombatEngaged(snap.Phase == ExpeditionRunPhase.EncounterCycle);

            if (CqModules.ExpeditionLaneVisuals)
            {
                var scrollX = MapSegmentScrollController.Instance?.ScrollX ?? 0f;
                _laneVisuals.Sync(in snap, scrollX);
            }

            if (snap.LoopActive)
            {
                Notify(new NotificationRequest(
                    NotificationTopic.ExpeditionPhase,
                    NotificationChannel.StatusLine,
                    $"挂机 · 第 {snap.Wave} 波 · {snap.PhaseLabel}"));
            }

            RunPhaseChanged?.Invoke(snap);
            for (var i = 0; i < _listeners.Count; i++)
                _listeners[i].OnRunPhaseChanged(snap);
        }

        void TryBindLeftDomainBridge()
        {
            var bridge = LeftDomainStateBridgeService.Instance;
            if (bridge == null)
                return;
            bridge.StateEventRaised -= OnLeftDomainStateEvent;
            bridge.StateEventRaised += OnLeftDomainStateEvent;
            _bridgeBound = true;
        }

        void OnLeftDomainStateEvent(LeftDomainStateEvent evt)
        {
            var bridge = LeftDomainStateBridgeService.Instance;
            if (bridge != null &&
                bridge.TryReadLong(LeftDomainStateKeys.Gold, out var gold) &&
                bridge.TryReadInt(LeftDomainStateKeys.BuildingTotalLevels, out var totalLevels) &&
                bridge.TryReadInt(LeftDomainStateKeys.CampTaskPhase, out var phaseCode))
            {
                _runtimeProfile = ExpeditionBridgeRuntimeAdapter.BuildProfile(bridge);
                _run.ApplyRuntimeProfile(in _runtimeProfile);
                CqStandaloneDiag.Write(
                    $"[Expedition] left-bridge v{bridge.InterfaceVersion} {evt.Reason} " +
                    $"gold={gold} task={(CampTaskPhase)phaseCode} bLv={totalLevels} " +
                    $"pace={_runtimeProfile.PaceMultiplier:F2} reward={_runtimeProfile.RewardMultiplier:F2}");
                return;
            }

            CqStandaloneDiag.Write(
                $"[Expedition] left-bridge {evt.Reason} gold={evt.Snapshot.Gold} " +
                $"task={evt.Snapshot.CampTaskPhase} bLv={evt.Snapshot.TotalBuildingLevels}");
        }

        void OnWaveCleared(int wave, long gold)
        {
            WaveRewarded?.Invoke(wave, gold);
            for (var i = 0; i < _listeners.Count; i++)
                _listeners[i].OnWaveRewarded(wave, gold);

            GameStateService.Instance?.AddGold(gold, "expedition_encounter_bonus");
            Notify(new NotificationRequest(
                NotificationTopic.GoldGained,
                NotificationChannel.VisualFirst,
                amount: gold,
                forceQuiet: true));
        }

        void OnRunSettled(int runIndex, long guaranteedReward, long performanceReward)
        {
            GameStateService.Instance?.AddGold(guaranteedReward, "expedition_run_base");
            Notify(new NotificationRequest(
                NotificationTopic.ExpeditionPhase,
                NotificationChannel.Toast,
                $"第 {runIndex} 轮结算 · 保底 {guaranteedReward:N0} · 遭遇 {performanceReward:N0}",
                duration: 3f));

            for (var i = 0; i < _listeners.Count; i++)
                _listeners[i].OnRunSettled(runIndex, guaranteedReward, performanceReward);
        }

        void RefreshRuntimeProfileFromBridge()
        {
            _runtimeProfile = ExpeditionBridgeRuntimeAdapter.BuildProfile(LeftDomainStateBridgeService.Instance);
            _run.ApplyRuntimeProfile(in _runtimeProfile);
        }

        static void Notify(in NotificationRequest request) =>
            NotificationService.Instance?.Notify(in request);

        void OnDisable()
        {
            var bridge = LeftDomainStateBridgeService.Instance;
            if (bridge != null)
                bridge.StateEventRaised -= OnLeftDomainStateEvent;
            _bridgeBound = false;
        }

        void OnEnable() => TryBindLeftDomainBridge();
    }
}
