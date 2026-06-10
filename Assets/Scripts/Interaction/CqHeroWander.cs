using TBH.CQ.Gameplay;
using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Interaction
{
    /// <summary>CQ 城镇英雄慢速闲逛。BASE 表现层；拖拽/弹射时自动暂停。</summary>
    [DefaultExecutionOrder(5)]
    [RequireComponent(typeof(CqPickable))]
    public sealed class CqHeroWander : MonoBehaviour
    {
        const float DefaultRadius = 280f;
        const float DefaultSpeed = 26f;
        const float ArriveDistance = 8f;
        const float IdleMin = 0.9f;
        const float IdleMax = 2.4f;
        const float SeparationDistance = 44f;
        const float MaxVertical = 4f;

        CqPickable _pickable;
        RectTransform _rt;
        Vector2 _home;
        Vector2 _target;
        float _radius = DefaultRadius;
        float _speed = DefaultSpeed;
        float _idleUntil;
        bool _hasTarget;

        public void Configure(float radius = DefaultRadius, float speed = DefaultSpeed)
        {
            _radius = Mathf.Clamp(radius, 80f, 400f);
            _speed = Mathf.Clamp(speed, 8f, 48f);
        }

        void Awake()
        {
            _pickable = GetComponent<CqPickable>();
            _rt = GetComponent<RectTransform>();
        }

        void OnEnable()
        {
            CaptureHome();
            ScheduleIdle(Random.Range(0.3f, 1.2f));
            _hasTarget = false;
        }

        void Update()
        {
            if (!CanWander())
                return;

            var now = Time.unscaledTime;
            if (now < _idleUntil)
                return;

            if (!_hasTarget)
            {
                if (!TryPickTarget())
                {
                    ScheduleIdle(0.5f);
                    return;
                }
                _hasTarget = true;
            }

            var pos = _rt.anchoredPosition;
            var next = Vector2.MoveTowards(pos, _target, _speed * Time.unscaledDeltaTime);
            _rt.anchoredPosition = next;

            if (Vector2.Distance(next, _target) <= ArriveDistance)
            {
                _hasTarget = false;
                ScheduleIdle(Random.Range(IdleMin, IdleMax));
            }
        }

        public void CaptureHome() => _home = _rt.anchoredPosition;

        bool CanWander()
        {
            if (!CqModules.HeroWander || _pickable == null || !_pickable.UseSlingshot)
                return false;
            if (_pickable is CqPickable cp)
            {
                if (!cp.IsOnCampMap() || cp.IsOnRoof())
                    return false;
            }
            if (CqOverlayPassthrough.AnyOverlayOpen)
                return false;
            if (MapPanController.Instance != null && MapPanController.Instance.IsMapPanActive)
                return false;

            var shell = CqShellController.Instance;
            if (shell != null && shell.IsSessionFor(_pickable))
                return false;

            return true;
        }

        bool TryPickTarget()
        {
            for (var attempt = 0; attempt < 8; attempt++)
            {
                var offsetX = Random.Range(-_radius, _radius);
                var groundY = _pickable.GetGroundAnchoredY();
                var offsetY = Random.Range(-MaxVertical, MaxVertical);
                var candidate = new Vector2(_home.x + offsetX, groundY + offsetY);

                if (Vector2.Distance(new Vector2(_rt.anchoredPosition.x, _home.y), new Vector2(candidate.x, _home.y)) > _radius)
                    continue;

                if (IsTooCloseToOthers(candidate))
                    continue;

                _target = candidate;
                return true;
            }

            return false;
        }

        bool IsTooCloseToOthers(Vector2 candidate)
        {
            foreach (var other in PickableRegistry.All)
            {
                if (other == null || other == _pickable || !other.UseSlingshot)
                    continue;
                var otherWander = other.GetComponent<CqHeroWander>();
                if (otherWander == null)
                    continue;
                var otherPos = other.RectTransform.anchoredPosition;
                if (Vector2.Distance(candidate, otherPos) < SeparationDistance)
                    return true;
            }

            return false;
        }

        void ScheduleIdle(float seconds) => _idleUntil = Time.unscaledTime + seconds;
    }
}
