using System.Collections.Generic;
using TBH.CQ.Gameplay;
using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TBH.CQ.Interaction
{
    public interface ICqPickable
    {
        bool Draggable { get; }
        bool UseSlingshot { get; }
        RectTransform RectTransform { get; }
        RectInt GetHitRectScreen();
        int GetHoverPriority();
        void SetHovered(bool on);
        Vector2 GetDragAnchorScreen();
        Vector2 GetDragBodySize();
        SlingshotParams GetSlingshotParams();
        Vector2 ClampSlingshotPull(Vector2 anchorOverlay, Vector2 targetOverlay);
        Vector2 ClampReposition(Vector2 anchoredPos);
        void BeginGroundSlideSession();
        Vector2 ClampGroundSlide(Vector2 anchoredPos);
        Vector2 MapPositionFromOverlayFeet(Vector2 overlayFeet, RectTransform mapParent);
        float GetGroundAnchoredY();
        bool IsOnCampMap();
        RectTransform GetCampMapParent();
        void RememberCampMapParent(RectTransform mapParent);
        void ApplyCampMapLayout(Vector2 anchoredPos);
        RectTransform BorrowDragVisual(RectTransform overlay);
        void OnClicked();
        void OnGlobalDragStarted(bool slingshotMode);
        void OnGlobalDragMove(Vector2 overlayPos, Vector2 anchorOverlay);
        void OnGlobalDragGroundSlideMove(Vector2 anchoredPos);
        void OnGlobalDragPullOutMove(Vector2 overlayFeetPos);
        void OnGlobalDragCancelled();
        void OnGlobalDragLanded(Vector2 overlayPos);
        void OnGlobalRepositionEnded();
        void OnGlobalPullOutParked();
    }

    public struct SlingshotParams
    {
        public float gravity;
        public float launchPower;
        public float maxPull;
        public float minLaunchPull;
        public float wallBounce;

        public static SlingshotParams Default => new()
        {
            gravity = 520f,
            launchPower = 10.5f,
            maxPull = 78f,
            minLaunchPull = 14f,
            wallBounce = 0.42f
        };
    }

    /// <summary>挂到建筑 / 单位。对标 cq_map_pickable.gd。</summary>
    [RequireComponent(typeof(RectTransform))]
    public class CqPickable : MonoBehaviour, ICqPickable, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public enum DragMode { Local, GlobalSession, Slingshot }

        [SerializeField] bool draggable = true;
        [SerializeField] DragMode dragMode = DragMode.Slingshot;
        [SerializeField] float hitPad = ShellLayout.HitPad;
        [SerializeField] string contentId = "";
        [SerializeField] string popupTitle = "";
        [SerializeField] string popupBody = "";
        [SerializeField] CqPopupStyle popupStyle = CqPopupStyle.LargeLeft;

        [SerializeField] bool useFootprintHit;

        RectTransform _rt;
        RectTransform _campMapParent;
        CqHoverOutline _outline;
        ICqPickableDragPresenter _dragPresenter;
        bool _hovered;
        float _groundLineY = ShellLayout.UnitGroundInset;
        bool _parkedOnDesktop;
        float _slideStartY;
        bool _slideStartedOnRoof;

        public bool Draggable => draggable;
        public bool UseSlingshot => dragMode == DragMode.Slingshot;
        public bool IsParkedOnDesktop => _parkedOnDesktop;
        public RectTransform RectTransform => _rt;
        public string ContentId => string.IsNullOrEmpty(contentId) ? name : contentId;
        public string PopupTitle => popupTitle;
        public string PopupBody => popupBody;
        public CqPopupStyle PopupStyle => popupStyle;

        public void ConfigurePopup(string title, string body, CqPopupStyle style)
        {
            popupTitle = title;
            popupBody = body;
            popupStyle = style;
        }

        public void ConfigureAsBuilding(string title, string body) =>
            ConfigureAsBuilding(title, title, body);

        public void ConfigureAsBuilding(string id, string title, string body)
        {
            contentId = id;
            ConfigurePopup(title, body, CqPopupStyle.LargeLeft);
            draggable = false;
            dragMode = DragMode.Local;
            useFootprintHit = true;
        }

        public void ConfigureAsUnit(string title, string body) =>
            ConfigureAsUnit(title, title, body);

        public void ConfigureAsUnit(string id, string title, string body) =>
            ConfigureAsUnit(id, title, body, 280f);

        public void ConfigureAsUnit(string id, string title, string body, float wanderRadius)
        {
            contentId = id;
            ConfigurePopup(title, body, CqPopupStyle.SmallRight);
            draggable = true;
            dragMode = DragMode.Slingshot;
            EnsureWander(wanderRadius);
            EnsureDragFx();
        }

        void EnsureDragFx()
        {
            if (!CqModules.PickableDragFx)
                return;
            if (GetComponent<ICqPickableDragPresenter>() != null)
                return;
            gameObject.AddComponent<CqPickableDragFx>();
        }

        void EnsureWander(float radius)
        {
            if (!CqModules.HeroWander)
                return;
            var wander = GetComponent<CqHeroWander>() ?? gameObject.AddComponent<CqHeroWander>();
            wander.Configure(radius);
        }

        void Awake()
        {
            _rt = GetComponent<RectTransform>();
            if (string.IsNullOrEmpty(contentId))
                contentId = name;
            _outline = GetComponent<CqHoverOutline>();
            if (_outline == null)
                _outline = GetComponentInChildren<CqHoverOutline>();
            _dragPresenter = GetComponent<ICqPickableDragPresenter>();
            gameObject.tag = "Untagged";
        }

        void OnEnable()
        {
            PickableRegistry.Register(this);
            _dragPresenter = GetComponent<ICqPickableDragPresenter>();
            if (UseSlingshot && IsOnCampMap())
            {
                if (_rt.anchoredPosition.y <= _groundLineY + 4f)
                    _groundLineY = _rt.anchoredPosition.y;
            }
        }

        void OnDisable() => PickableRegistry.Unregister(this);

        public float GetGroundAnchoredY() => _groundLineY;

        public bool IsOnRoof() => IsOnCampMap() && _rt.anchoredPosition.y > _groundLineY + 8f;

        public Vector2 ResolveStandPosition(Vector2 mapPos) =>
            CqStandResolver.ResolveMapPosition(mapPos, _rt.rect.width, _groundLineY);

        public bool IsOnCampMap()
        {
            var p = _rt.parent;
            if (p == null)
                return false;
            var n = p.name;
            return n == "Content" || n == "CampContent";
        }

        public RectTransform GetCampMapParent()
        {
            if (_campMapParent != null)
                return _campMapParent;
            if (IsOnCampMap())
                _campMapParent = _rt.parent as RectTransform;
            return _campMapParent;
        }

        public void RememberCampMapParent(RectTransform mapParent) => _campMapParent = mapParent;

        public void ApplyCampMapLayout(Vector2 anchoredPos)
        {
            _rt.anchorMin = Vector2.zero;
            _rt.anchorMax = Vector2.zero;
            _rt.pivot = new Vector2(0.5f, 0f);
            _rt.anchoredPosition = anchoredPos;
            _parkedOnDesktop = false;
        }

        public RectInt GetHitRectScreen()
        {
            if (useFootprintHit)
                return GetFootprintHitRectScreen();
            var r = ShellUiUtil.RectTransformToScreenRect(_rt);
            return new RectInt(r.x - (int)hitPad, r.y - (int)hitPad, r.width + (int)hitPad * 2, r.height + (int)hitPad * 2);
        }

        RectInt GetFootprintHitRectScreen()
        {
            var full = ShellUiUtil.RectTransformToScreenRect(_rt);
            if (full.width <= 0 || full.height <= 0)
                return full;

            var fw = Mathf.Max(8, Mathf.CeilToInt(full.width * 0.9f));
            var fh = Mathf.Max(8, Mathf.CeilToInt(full.height * 0.58f));
            var fx = full.x + (full.width - fw) / 2;
            var fy = full.y;
            var pad = (int)hitPad;
            return new RectInt(fx - pad, fy - pad, fw + pad * 2, fh + pad * 2);
        }

        public int GetHoverPriority() => _rt.GetSiblingIndex() * 100000 + (int)_rt.anchoredPosition.y;

        public void SetHovered(bool on)
        {
            if (_hovered == on)
                return;
            _hovered = on;
            _outline?.SetVisible(on);
        }

        public Vector2 GetDragAnchorScreen()
        {
            var corners = new Vector3[4];
            _rt.GetWorldCorners(corners);
            var cam = ShellUiUtil.GetUiCamera(_rt);
            var bottomCenter = (corners[0] + corners[3]) * 0.5f;
            return RectTransformUtility.WorldToScreenPoint(cam, bottomCenter);
        }

        public Vector2 GetDragBodySize() => _rt.rect.size;

        public SlingshotParams GetSlingshotParams() => SlingshotParams.Default;

        public Vector2 ClampSlingshotPull(Vector2 anchorOverlay, Vector2 targetOverlay)
        {
            var p = GetSlingshotParams();
            var pull = targetOverlay - anchorOverlay;
            // 仅允许向下拉（overlay Y 向下为负）
            if (pull.y > 0f)
            {
                targetOverlay = new Vector2(targetOverlay.x, anchorOverlay.y);
                pull = targetOverlay - anchorOverlay;
            }
            var len = pull.magnitude;
            if (len <= p.maxPull || len < 0.001f)
                return targetOverlay;
            return anchorOverlay + pull / len * p.maxPull;
        }

        public Vector2 MapPositionFromOverlayFeet(Vector2 overlayFeet, RectTransform mapParent) =>
            CqStandResolver.OverlayFeetToMapPosition(overlayFeet, mapParent, _rt.rect.width, _groundLineY);

        public Vector2 ClampHorizontalMapPosition(Vector2 mapPos)
        {
            var parent = _rt.parent as RectTransform;
            if (parent == null)
                return mapPos;
            var half = _rt.rect.width * 0.5f;
            var maxCenter = Mathf.Max(half, parent.rect.width - half);
            mapPos.x = Mathf.Clamp(mapPos.x, half, maxCenter);
            return mapPos;
        }

        public Vector2 ClampReposition(Vector2 pos)
        {
            pos = ClampHorizontalMapPosition(pos);
            return ResolveStandPosition(pos);
        }

        public void BeginGroundSlideSession()
        {
            _slideStartY = _rt.anchoredPosition.y;
            _slideStartedOnRoof = IsOnRoof();
        }

        public Vector2 ClampGroundSlide(Vector2 pos)
        {
            pos = ClampHorizontalMapPosition(pos);
            if (!_slideStartedOnRoof)
            {
                pos.y = _slideStartY;
                return pos;
            }

            pos.y = CqStandResolver.ResolveRoofSlideY(pos.x, _rt.rect.width, _groundLineY, _slideStartY);
            return pos;
        }

        public RectTransform BorrowDragVisual(RectTransform overlay)
        {
            var clone = Instantiate(gameObject, overlay);
            clone.name = name + "_DragGhost";
            foreach (var p in clone.GetComponentsInChildren<CqPickable>())
                Destroy(p);
            foreach (var o in clone.GetComponentsInChildren<CqHoverOutline>())
                Destroy(o);
            foreach (var w in clone.GetComponentsInChildren<CqHeroWander>())
                Destroy(w);
            return clone.GetComponent<RectTransform>();
        }

        public void OnClicked()
        {
            if (!string.IsNullOrEmpty(popupTitle))
            {
                CqStandaloneDiag.Write($"[Pickable] open popup {popupTitle}");
                CqPopupService.Instance?.ToggleFrom(this);
            }
            else
                Debug.Log($"[CqPickable] click {name}");
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // 点击由 CqStripInput 轮询处理（穿透模式 EventSystem 不可靠）
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            // 拖拽由 CqStripInput 启动
        }

        public void OnPointerUp(PointerEventData eventData) { }

        public void OnGlobalDragStarted(bool slingshotMode)
        {
            _parkedOnDesktop = false;
            GetComponent<CqHeroWander>()?.CaptureHome();
            PresentDrag(CqPickableDragPhase.Started, slingshotMode, _rt.anchoredPosition, Vector2.zero, Vector2.zero, 0f);
        }

        public void OnGlobalDragMove(Vector2 overlayPos, Vector2 anchorOverlay)
        {
            if (!UseSlingshot)
                return;
            var pull = overlayPos - anchorOverlay;
            if (pull.y > 0f)
                pull.y = 0f;
            var p = GetSlingshotParams();
            var pull01 = Mathf.Clamp01(pull.magnitude / p.maxPull);
            PresentDrag(CqPickableDragPhase.SlingshotPull, true, overlayPos, anchorOverlay, Vector2.zero, pull01);
        }

        public void OnGlobalDragGroundSlideMove(Vector2 anchoredPos) =>
            PresentDrag(CqPickableDragPhase.GroundSlide, false, Vector2.zero, Vector2.zero, anchoredPos, 0f);

        public void OnGlobalDragPullOutMove(Vector2 overlayFeetPos) =>
            PresentDrag(CqPickableDragPhase.PullOut, false, overlayFeetPos, Vector2.zero, Vector2.zero, 0f);

        /// <summary>弹射飞行中每 FixedUpdate 调用；自定义动画可在此接速度/旋转。</summary>
        public void NotifyDragFlying(Vector2 overlayFeet, Vector2 velocity) =>
            PresentDrag(CqPickableDragPhase.Flying, true, overlayFeet, Vector2.zero, Vector2.zero, 0f, velocity);

        void EndDragPresentation() =>
            PresentDrag(CqPickableDragPhase.Ended, false, Vector2.zero, Vector2.zero, Vector2.zero, 0f);

        void PresentDrag(
            CqPickableDragPhase phase,
            bool slingshotMode,
            Vector2 overlayFeet,
            Vector2 overlayAnchor,
            Vector2 mapPos,
            float pull01,
            Vector2 velocity = default)
        {
            if (_dragPresenter == null)
                return;
            var ctx = new CqPickableDragContext(this, phase, slingshotMode, overlayFeet, overlayAnchor, mapPos, velocity, pull01);
            switch (phase)
            {
                case CqPickableDragPhase.Started:
                    _dragPresenter.OnDragStarted(ctx);
                    break;
                case CqPickableDragPhase.SlingshotPull:
                    _dragPresenter.OnSlingshotPull(ctx);
                    break;
                case CqPickableDragPhase.GroundSlide:
                    _dragPresenter.OnGroundSlide(ctx);
                    break;
                case CqPickableDragPhase.PullOut:
                    _dragPresenter.OnPullOut(ctx);
                    break;
                case CqPickableDragPhase.Flying:
                    _dragPresenter.OnFlying(ctx);
                    break;
                case CqPickableDragPhase.Ended:
                    _dragPresenter.OnDragEnded(ctx);
                    break;
            }
        }

        public void OnGlobalDragCancelled()
        {
            EndDragPresentation();
            GetComponent<CqHeroWander>()?.CaptureHome();
        }

        public void OnGlobalDragLanded(Vector2 overlayPos)
        {
            EndDragPresentation();
            GetComponent<CqHeroWander>()?.CaptureHome();
            if (CqModules.GameState && UseSlingshot)
                GameStateService.Instance?.AddGold(5, $"land:{ContentId}");
            var tag = IsOnRoof() ? "roof" : "ground";
            CqStandaloneDiag.Write($"[CqPickable] slingshot land {ContentId} ({tag}) @ {_rt.anchoredPosition}");
        }

        public void OnGlobalRepositionEnded()
        {
            EndDragPresentation();
            _parkedOnDesktop = false;
            GetComponent<CqHeroWander>()?.CaptureHome();
            var tag = IsOnRoof() ? "roof" : "ground";
            CqStandaloneDiag.Write($"[CqPickable] {tag} {ContentId} @ {_rt.anchoredPosition}");
        }

        public void OnGlobalPullOutParked()
        {
            EndDragPresentation();
            _parkedOnDesktop = true;
            CqStandaloneDiag.Write($"[CqPickable] parked desktop {ContentId} @ {_rt.anchoredPosition}");
        }
    }

    /// <summary>全局 pickable 注册表，供 PickableProbe 扫描。</summary>
    public static class PickableRegistry
    {
        static readonly List<CqPickable> Items = new();

        public static IReadOnlyList<CqPickable> All => Items;

        public static void Register(CqPickable p)
        {
            if (!Items.Contains(p))
                Items.Add(p);
        }

        public static void Unregister(CqPickable p) => Items.Remove(p);
    }
}
