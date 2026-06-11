using System;
using TBH.CQ.Shell;

namespace TBH.CQ.Gameplay.Expedition
{
    /// <summary>远征挂机状态机：出征 → 接战 → 养伤 → 循环。不含 UI / 存档。</summary>
    public sealed class ExpeditionRunController
    {
        IRunMarchLane _lane;
        ICombatView _combatView;
        ExpeditionRunRuntimeProfile _runtimeProfile = ExpeditionRunRuntimeProfile.Default;

        ExpeditionRunPhase _phase = ExpeditionRunPhase.Idle;
        float _combatTickTimer;
        int _combatTicksLeft;
        float _phaseTimer;
        float _marchTimer;
        int _wave;
        bool _loopActive;
        int _runIndex;
        int _encounterInRun;
        int _encounterCountInRun;
        long _performanceRewardInRun;
        long _pendingGuaranteedReward;
        float _phaseTargetSeconds;

        public ExpeditionRunSnapshot Snapshot => new(
            _phase,
            _wave,
            _loopActive,
            _runIndex,
            _encounterInRun,
            _encounterCountInRun,
            _phaseTimer,
            _phaseTargetSeconds);
        public bool LoopActive => _loopActive;

        public event Action<ExpeditionRunSnapshot> PhaseChanged;
        public event Action<int, long> WaveCleared;
        public event Action<int, long, long> RunSettled;

        public void Bind(IRunMarchLane lane, ICombatView combatView)
        {
            _lane = lane;
            _combatView = combatView;
        }

        public void ApplyRuntimeProfile(in ExpeditionRunRuntimeProfile profile)
        {
            _runtimeProfile = profile;
            CqStandaloneDiag.Write(
                $"[Expedition] runtime pace={profile.PaceMultiplier:F2} " +
                $"reward={profile.RewardMultiplier:F2} count+={profile.EncounterCountBonus}");
        }

        public void StartLoop()
        {
            if (_loopActive)
                return;

            _loopActive = true;

            if (_phase == ExpeditionRunPhase.Idle)
                BeginPrepare();
            else
                PublishPhase();

            CqStandaloneDiag.Write("[Expedition] run loop ON");
        }

        public void StopLoop()
        {
            if (!_loopActive && _phase == ExpeditionRunPhase.Idle)
                return;

            _loopActive = false;
            _phase = ExpeditionRunPhase.Idle;
            _phaseTimer = 0f;
            _marchTimer = 0f;
            _phaseTargetSeconds = 0f;

            _lane?.SetAutoMarch(false);
            _combatView?.Hide();

            PublishPhase();
            CqStandaloneDiag.Write("[Expedition] run loop OFF");
        }

        public void Tick(float deltaTime)
        {
            if (!_loopActive)
                return;

            switch (_phase)
            {
                case ExpeditionRunPhase.Prepare:
                    TickPrepare(deltaTime);
                    break;
                case ExpeditionRunPhase.Marching:
                    TickMarching(deltaTime);
                    break;
                case ExpeditionRunPhase.EncounterCycle:
                    TickCombat(deltaTime);
                    break;
                case ExpeditionRunPhase.RewardSettle:
                    TickRewardSettle(deltaTime);
                    break;
                case ExpeditionRunPhase.Return:
                    TickReturn(deltaTime);
                    break;
            }
        }

        void BeginPrepare()
        {
            _runIndex++;
            _encounterInRun = 0;
            _performanceRewardInRun = 0;
            _pendingGuaranteedReward = ExpeditionRunConfig.ResolveSettleReward(
                ExpeditionRunConfig.BaseRunGoldReward,
                0,
                runFailed: false);
            _encounterCountInRun = ExpeditionRunConfig.ResolveEncounterCount(in _runtimeProfile);
            _phase = ExpeditionRunPhase.Prepare;
            _phaseTimer = 0f;
            _phaseTargetSeconds = ExpeditionRunConfig.PrepareSeconds / ExpeditionRunConfig.ResolvePaceMultiplier(in _runtimeProfile);
            _lane?.SetAutoMarch(false);
            _combatView?.Hide();
            PublishPhase();
            CqStandaloneDiag.Write($"[Expedition] run {_runIndex} prepare");
        }

        void TickPrepare(float deltaTime)
        {
            _phaseTimer += deltaTime;
            if (_phaseTimer < _phaseTargetSeconds)
                return;
            BeginMarching();
        }

        void BeginMarching()
        {
            _phase = ExpeditionRunPhase.Marching;
            _marchTimer = 0f;
            _phaseTimer = 0f;
            _phaseTargetSeconds = ExpeditionRunConfig.MarchSegmentSeconds / ExpeditionRunConfig.ResolvePaceMultiplier(in _runtimeProfile);
            _wave++;

            _lane?.SnapScroll(0f);
            _lane?.SetAutoMarch(true, -1);
            _lane?.ResumeMarch(-1);

            PublishPhase();
            CqStandaloneDiag.Write($"[Expedition] run {_runIndex} encounter {_encounterInRun + 1}/{_encounterCountInRun} marching");
        }

        void TickMarching(float deltaTime)
        {
            _marchTimer += deltaTime;
            _phaseTimer += deltaTime;
            if (_lane == null)
                return;

            var reachedEncounter = _lane.ScrollX <= ExpeditionRunConfig.EncounterScrollX;
            if (_marchTimer >= _phaseTargetSeconds || reachedEncounter)
                EnterEngaged();
        }

        void EnterEngaged()
        {
            _phase = ExpeditionRunPhase.EncounterCycle;
            _phaseTimer = 0f;

            _lane?.FreezeMarch();
            _combatView?.Show();
            _combatTickTimer = 0f;
            _combatTicksLeft = ExpeditionRunConfig.CombatTicksToWin;
            _phaseTargetSeconds = _combatTicksLeft * ExpeditionRunConfig.CombatTickInterval;

            PublishPhase();
            CqStandaloneDiag.Write($"[Expedition] wave {_wave} encounter");
        }

        void TickCombat(float deltaTime)
        {
            _phaseTimer += deltaTime;
            _combatTickTimer -= deltaTime;
            if (_combatTickTimer > 0f)
                return;

            _combatTickTimer = ExpeditionRunConfig.CombatTickInterval / ExpeditionRunConfig.ResolvePaceMultiplier(in _runtimeProfile);
            _combatTicksLeft--;
            _combatView?.PulseHit();

            if (_combatTicksLeft > 0)
                return;

            OnEncounterCleared();
        }

        void OnEncounterCleared()
        {
            _encounterInRun++;
            var reward = ExpeditionRunConfig.ResolveEncounterReward(_wave, in _runtimeProfile);
            _performanceRewardInRun += reward;
            WaveCleared?.Invoke(_wave, reward);

            if (_encounterInRun < _encounterCountInRun)
            {
                BeginMarching();
                return;
            }

            BeginRewardSettle();
        }

        void BeginRewardSettle()
        {
            _phase = ExpeditionRunPhase.RewardSettle;
            _phaseTimer = 0f;
            _phaseTargetSeconds = ExpeditionRunConfig.RewardSettleSeconds / ExpeditionRunConfig.ResolvePaceMultiplier(in _runtimeProfile);

            _combatView?.Hide();
            _pendingGuaranteedReward = ExpeditionRunConfig.ResolveSettleReward(
                (long)Math.Round(ExpeditionRunConfig.BaseRunGoldReward * ExpeditionRunConfig.ResolveRewardMultiplier(in _runtimeProfile)),
                _performanceRewardInRun,
                runFailed: false);
            RunSettled?.Invoke(_runIndex, _pendingGuaranteedReward, _performanceRewardInRun);

            _lane?.SetAutoMarch(false);

            PublishPhase();
            CqStandaloneDiag.Write(
                $"[Expedition] run {_runIndex} settle base={_pendingGuaranteedReward} perf={_performanceRewardInRun}");
        }

        void TickRewardSettle(float deltaTime)
        {
            _phaseTimer += deltaTime;
            if (_phaseTimer < _phaseTargetSeconds)
                return;
            BeginReturn();
        }

        void BeginReturn()
        {
            _phase = ExpeditionRunPhase.Return;
            _phaseTimer = 0f;
            _phaseTargetSeconds = ExpeditionRunConfig.ReturnSeconds / ExpeditionRunConfig.ResolvePaceMultiplier(in _runtimeProfile);
            _lane?.ResumeMarch(+1);
            _lane?.SetAutoMarch(true, +1);
            PublishPhase();
            CqStandaloneDiag.Write($"[Expedition] run {_runIndex} returning");
        }

        void TickReturn(float deltaTime)
        {
            _phaseTimer += deltaTime;
            if (_lane == null)
                return;

            var scrollDone = _lane.ScrollX >= ExpeditionRunConfig.ReturnScrollTarget;
            var timeDone = _phaseTimer >= _phaseTargetSeconds;
            if (!scrollDone && !timeDone)
                return;

            if (!_loopActive)
            {
                _lane.SetAutoMarch(false);
                _phase = ExpeditionRunPhase.Idle;
                _phaseTimer = 0f;
                _phaseTargetSeconds = 0f;
                PublishPhase();
                return;
            }

            BeginPrepare();
        }

        void PublishPhase() => PhaseChanged?.Invoke(Snapshot);
    }
}
