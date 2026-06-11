using TBH.CQ.Camp;
using TBH.CQ.Gameplay;
using TBH.CQ.Gameplay.CampTask;
using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Presentation
{
    /// <summary>点击 Camp/Map → 比例 lerp、Quiet/Normal、广播布局与音频。</summary>
    public sealed class StageBandPresentationService : MonoBehaviour, IStageBandPresentation
    {
        public static StageBandPresentationService Instance { get; private set; }

        const float ShareSmoothTime = 0.38f;
        const float CampLockMinShare = 0.6f;

        StageBandFocus _focus = StageBandFocus.Neutral;
        StageBandClickZone _lastClick = StageBandClickZone.None;
        float _campShare = StageBandPresentationLayout.NeutralCampShare;
        float _targetCampShare = StageBandPresentationLayout.NeutralCampShare;
        float _campShareVel;
        AudioIntrusionProfile _intrusion = AudioIntrusionProfile.Quiet;

        IStageBandAudioPresentation _audio;

        public StageBandFocus Focus => _focus;
        public StageBandClickZone LastClickZone => _lastClick;
        public float CampShare => _campShare;
        public float TargetCampShare => _targetCampShare;
        public AudioIntrusionProfile IntrusionProfile => _intrusion;

        public IStageBandAudioPresentation Audio => _audio;

        public StageBandPresentationSnapshot Snapshot =>
            new(_focus, _lastClick, _campShare, _targetCampShare, _intrusion);

        public event System.Action<StageBandPresentationSnapshot> Changed;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (CqModules.StageBandPresentation)
            {
                var existing = GetComponent<StageBandAudioPresentationStub>();
                if (existing != null)
                    Destroy(existing);
                _audio = GetComponent<StageBandAudioPresentation>();
                if (_audio == null)
                    _audio = gameObject.AddComponent<StageBandAudioPresentation>();
            }
            else
            {
                _audio = GetComponent<StageBandAudioPresentationStub>();
                if (_audio == null)
                    _audio = gameObject.AddComponent<StageBandAudioPresentationStub>();
            }

            Publish(initial: true);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            if (!CqModules.StageBandPresentation)
                return;

            ApplyCampWidthLocks();

            var prev = _campShare;
            _campShare = Mathf.SmoothDamp(
                _campShare,
                _targetCampShare,
                ref _campShareVel,
                ShareSmoothTime);

            if (!Mathf.Approximately(prev, _campShare))
                Publish(initial: false);

            var snap = Snapshot;
            _audio?.Sync(in snap);
        }

        public void NotifyClick(StageBandClickZone zone)
        {
            if (!CqModules.StageBandPresentation)
                return;

            _lastClick = zone;

            switch (zone)
            {
                case StageBandClickZone.Camp:
                    ApplyCampFocus();
                    break;
                case StageBandClickZone.Map:
                    ApplyMapFocus();
                    break;
                default:
                    return;
            }

            ApplyCampWidthLocks();

            CqStandaloneDiag.Write(
                $"[Presentation] click={zone} focus={_focus} targetShare={_targetCampShare:F2} audio={_intrusion}");
            Publish(initial: false);
        }

        public void NotifyClickAtScreen(Vector2 screenPos)
        {
            NotifyClick(StageBandClickZoneResolver.Resolve(screenPos));
        }

        void ApplyCampFocus()
        {
            var pref = SettingsService.Instance?.AudioAttentionPreference ?? AudioAttentionPreference.Auto;
            _targetCampShare = pref switch
            {
                AudioAttentionPreference.PreferMap => StageBandPresentationLayout.FocusMapCampShare,
                _ => StageBandPresentationLayout.FocusCampShare,
            };
            _focus = StageBandFocus.Camp;
            _intrusion = AudioIntrusionProfile.Quiet;
        }

        void ApplyMapFocus()
        {
            var pref = SettingsService.Instance?.AudioAttentionPreference ?? AudioAttentionPreference.Auto;
            _targetCampShare = pref switch
            {
                AudioAttentionPreference.PreferCamp => StageBandPresentationLayout.FocusCampShare,
                _ => StageBandPresentationLayout.FocusMapCampShare,
            };
            _focus = StageBandFocus.Map;
            _intrusion = AudioIntrusionProfile.Normal;
        }

        void ApplyCampWidthLocks()
        {
            if (!ShouldLockCampWide())
                return;
            if (_targetCampShare < CampLockMinShare)
                _targetCampShare = CampLockMinShare;
        }

        static bool ShouldLockCampWide()
        {
            if (CqBuildSession.Instance != null && CqBuildSession.Instance.IsActive)
                return true;
            var buildPanel = CqBuildPanel.Instance;
            if (buildPanel != null && buildPanel.IsOpen)
                return true;
            if (CqModules.CampTaskQueue &&
                CampTaskSessionService.Instance != null &&
                CampTaskSessionService.Instance.SessionActive)
                return true;
            return false;
        }

        public void SetCombatEngaged(bool engaged)
        {
            _audio?.SetCombatEngaged(engaged);
        }

        void Publish(bool initial)
        {
            var snap = Snapshot;
            Changed?.Invoke(snap);
            if (initial)
                _audio?.Sync(in snap);
        }
    }
}
