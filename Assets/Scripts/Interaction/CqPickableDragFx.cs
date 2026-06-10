using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Interaction
{
    /// <summary>
    /// 默认拖拽表现（缩放 / 轻微旋转）。可整组件替换或复制后改参数。
    /// 逻辑层见 CqShellController；本组件只读 CqPickableDragContext。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CqPickableDragFx : MonoBehaviour, ICqPickableDragPresenter
    {
        [Header("Slingshot")]
        [SerializeField] float slingshotStartScale = 1.06f;
        [SerializeField] float slingshotPullScaleBoost = 0.08f;
        [SerializeField] bool rotateWhileFlying = true;
        [SerializeField] float flightRotationLerp = 14f;

        [Header("Pull-out")]
        [SerializeField] float pullOutLiftScale = 1.04f;

        [Header("Ground slide")]
        [SerializeField] float groundSlideTiltDeg = 0f;

        Transform _visual;
        Vector3 _baseScale;
        float _targetZ;
        float _currentZ;
        bool _slingshotMode;

        void Awake()
        {
            _visual = transform.Find("Visual") ?? transform;
            _baseScale = _visual.localScale;
        }

        public void OnDragStarted(in CqPickableDragContext ctx)
        {
            _slingshotMode = ctx.SlingshotMode;
            ResetRotation();
            if (_slingshotMode)
                _visual.localScale = _baseScale * slingshotStartScale;
        }

        public void OnSlingshotPull(in CqPickableDragContext ctx)
        {
            var boost = 1f + ctx.Pull01 * slingshotPullScaleBoost;
            _visual.localScale = _baseScale * boost;
        }

        public void OnGroundSlide(in CqPickableDragContext ctx)
        {
            _visual.localScale = _baseScale;
            _targetZ = groundSlideTiltDeg;
            ApplyRotation();
        }

        public void OnPullOut(in CqPickableDragContext ctx)
        {
            _visual.localScale = _baseScale * pullOutLiftScale;
            ResetRotation();
        }

        public void OnFlying(in CqPickableDragContext ctx)
        {
            if (!rotateWhileFlying || ctx.Velocity.sqrMagnitude < 1f)
                return;
            _targetZ = Mathf.Atan2(ctx.Velocity.y, ctx.Velocity.x) * Mathf.Rad2Deg;
            _currentZ = Mathf.LerpAngle(_currentZ, _targetZ, Time.fixedDeltaTime * flightRotationLerp);
            _visual.localRotation = Quaternion.Euler(0f, 0f, _currentZ);
        }

        public void OnDragEnded(in CqPickableDragContext ctx)
        {
            _visual.localScale = _baseScale;
            ResetRotation();
        }

        void ResetRotation()
        {
            _targetZ = 0f;
            _currentZ = 0f;
            _visual.localRotation = Quaternion.identity;
        }

        void ApplyRotation()
        {
            _currentZ = Mathf.LerpAngle(_currentZ, _targetZ, Time.deltaTime * flightRotationLerp);
            _visual.localRotation = Quaternion.Euler(0f, 0f, _currentZ);
        }
    }
}
