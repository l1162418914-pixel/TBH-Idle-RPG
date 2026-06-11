using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Presentation.Notification
{
    /// <summary>玩法层发通知；按 Camp Quiet / Map Normal 自动路由表现。</summary>
    public sealed class NotificationService : MonoBehaviour
    {
        public static NotificationService Instance { get; private set; }

        INotificationPresenter _presenter = new StageBandNotificationPresenter();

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

        void Update() => _presenter.Tick();

        public void SetPresenter(INotificationPresenter presenter) =>
            _presenter = presenter ?? new StageBandNotificationPresenter();

        public void Notify(in NotificationRequest request)
        {
            var profile = ResolveProfile();
            _presenter.Present(in request, profile);
        }

        public void ClearStatusLine() => _presenter.ClearStatusLine();

        static AudioIntrusionProfile ResolveProfile()
        {
            var pres = StageBandPresentationService.Instance;
            if (pres != null)
                return pres.IntrusionProfile;
            return AudioIntrusionProfile.Quiet;
        }
    }
}
