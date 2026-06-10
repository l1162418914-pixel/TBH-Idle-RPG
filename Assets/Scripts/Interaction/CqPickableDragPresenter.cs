using UnityEngine;

namespace TBH.CQ.Interaction
{
    /// <summary>拖拽 / 弹射各阶段的可选视觉层。逻辑在 CqShellController，表现在此接口实现。</summary>
    public interface ICqPickableDragPresenter
    {
        void OnDragStarted(in CqPickableDragContext ctx);
        void OnSlingshotPull(in CqPickableDragContext ctx);
        void OnGroundSlide(in CqPickableDragContext ctx);
        void OnPullOut(in CqPickableDragContext ctx);
        void OnFlying(in CqPickableDragContext ctx);
        void OnDragEnded(in CqPickableDragContext ctx);
    }

    /// <summary>传给 Presenter 的只读快照；后续加字段不必改 Shell 逻辑。</summary>
    public readonly struct CqPickableDragContext
    {
        public CqPickableDragContext(
            CqPickable pickable,
            CqPickableDragPhase phase,
            bool slingshotMode,
            Vector2 overlayFeet,
            Vector2 overlayAnchor,
            Vector2 mapPos,
            Vector2 velocity,
            float pull01)
        {
            Pickable = pickable;
            Phase = phase;
            SlingshotMode = slingshotMode;
            OverlayFeet = overlayFeet;
            OverlayAnchor = overlayAnchor;
            MapPos = mapPos;
            Velocity = velocity;
            Pull01 = pull01;
        }

        public CqPickable Pickable { get; }
        public CqPickableDragPhase Phase { get; }
        public bool SlingshotMode { get; }
        public Vector2 OverlayFeet { get; }
        public Vector2 OverlayAnchor { get; }
        public Vector2 MapPos { get; }
        public Vector2 Velocity { get; }
        /// <summary>0~1，弹射蓄力进度。</summary>
        public float Pull01 { get; }
    }

    public enum CqPickableDragPhase
    {
        Started,
        SlingshotPull,
        GroundSlide,
        PullOut,
        Flying,
        Ended
    }
}
