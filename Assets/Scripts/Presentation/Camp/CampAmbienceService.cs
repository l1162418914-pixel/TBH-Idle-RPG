using TBH.CQ.Gameplay;
using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Presentation.Camp
{
    /// <summary>订阅 Presentation，驱动左营环境表现（L2 扩展口）。</summary>
    public sealed class CampAmbienceService : MonoBehaviour
    {
        public static CampAmbienceService Instance { get; private set; }

        ICampAmbiencePresenter _presenter = CampAmbienceStub.Instance;
        bool _hooked;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (CqModules.CampAmbience)
            {
                var presenter = GetComponent<CampAmbiencePresenter>();
                if (presenter == null)
                    presenter = gameObject.AddComponent<CampAmbiencePresenter>();
                _presenter = presenter;
            }
        }

        void OnDestroy()
        {
            if (StageBandPresentationService.Instance != null)
                StageBandPresentationService.Instance.Changed -= OnPresentationChanged;
            if (Instance == this)
                Instance = null;
        }

        void Start() => TryHookPresentation();

        void Update()
        {
            if (!_hooked)
                TryHookPresentation();

            if (CqModules.CampAmbience)
                _presenter.Tick(Time.deltaTime);
        }

        public void SetPresenter(ICampAmbiencePresenter presenter) =>
            _presenter = presenter ?? CampAmbienceStub.Instance;

        void TryHookPresentation()
        {
            var svc = StageBandPresentationService.Instance;
            if (svc == null)
                return;
            svc.Changed -= OnPresentationChanged;
            svc.Changed += OnPresentationChanged;
            _hooked = true;
            OnPresentationChanged(svc.Snapshot);
        }

        void OnPresentationChanged(StageBandPresentationSnapshot snapshot)
        {
            if (!CqModules.CampAmbience)
                return;
            _presenter.Sync(in snapshot);
        }
    }
}
