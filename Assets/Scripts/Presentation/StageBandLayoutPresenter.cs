using TBH.CQ.Gameplay;
using TBH.CQ.Presentation;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Shell
{
    /// <summary>REEL-1a：CampSegment / MapSegment 水平 anchor；订阅 Presentation 的 lerp CampShare。</summary>
    public sealed class StageBandLayoutPresenter : MonoBehaviour, IStageBandLayoutPresentation
    {
        RectTransform _campSegment;
        RectTransform _mapSegment;
        float _campShare = StageBandPresentationLayout.NeutralCampShare;

        public float CampShare => _campShare;

        public static StageBandLayoutPresenter Instance { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void OnEnable() => SubscribePresentation();

        void Start() => SubscribePresentation();

        void OnDisable()
        {
            if (StageBandPresentationService.Instance != null)
                StageBandPresentationService.Instance.Changed -= OnPresentationChanged;
        }

        void SubscribePresentation()
        {
            var svc = StageBandPresentationService.Instance;
            if (svc == null)
                return;
            svc.Changed -= OnPresentationChanged;
            svc.Changed += OnPresentationChanged;
            OnPresentationChanged(svc.Snapshot);
        }

        public void Bind(RectTransform campSegment, RectTransform mapSegment)
        {
            _campSegment = campSegment;
            _mapSegment = mapSegment;
        }

        public void ApplyCampShare(float campShare01)
        {
            _campShare = Mathf.Clamp(
                campShare01,
                StageBandPresentationLayout.MinCampShare,
                StageBandPresentationLayout.MaxCampShare);

            if (_campSegment != null)
                StretchAnchors(_campSegment, 0f, 0f, _campShare, 1f);
            if (_mapSegment != null)
                StretchAnchors(_mapSegment, _campShare, 0f, 1f, 1f);

            MapPanController.Instance?.RefreshLayout();
            MapSegmentScrollController.Instance?.RefreshLayout();
        }

        void OnPresentationChanged(StageBandPresentationSnapshot snapshot)
        {
            if (CqModules.StageBandPresentation)
                ApplyCampShare(snapshot.CampShare);
            else
                ApplyCampShare(StageBandPresentationLayout.NeutralCampShare);
        }

        static void StretchAnchors(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
        }
    }
}
