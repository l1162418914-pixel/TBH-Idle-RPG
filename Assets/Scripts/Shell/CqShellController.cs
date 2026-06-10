using System.Collections.Generic;
using TBH.CQ.Interaction;
using TBH.CQ.Platform;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TBH.CQ.Shell
{
    /// <summary>单位拖出 / 弹射 / overlay。对标 Godot cq_shell.gd。</summary>
    [DefaultExecutionOrder(5)]
    public sealed class CqShellController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public static CqShellController Instance { get; private set; }

        [SerializeField] RectTransform overlayRoot;
        [SerializeField] Canvas overlayCanvas;

        readonly CqSlingshotBand _band = new();

        ShellMetrics _metrics;
        ICqPickable _owner;
        bool _ownerOnOverlay;
        bool _armed;
        bool _dragging;
        bool _flying;
        PickDragMode _dragMode;
        Vector2 _pressClient;
        Vector2 _grabOffset;
        Vector2 _overlayGrabOffset;
        Vector2 _groundSlideGrabOffset;
        RectTransform _campMapParent;
        Vector2 _bodySize = new(24f, 32f);
        Vector2 _slingshotAnchor;
        Vector2 _sessionStartMapPos;
        float _flyVx;
        float _flyVy;
        float _fallGroundFeetY;
        int _landBounceLeft = 1;

        enum PickDragMode { Undecided, Slingshot, PullOut, GroundSlide }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null)
                return;
            var go = new GameObject(nameof(CqShellController));
            DontDestroyOnLoad(go);
            go.AddComponent<CqShellController>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureOverlay();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void EnsureOverlay()
        {
            if (overlayRoot != null)
                return;
            var canvasGo = new GameObject("OverlayCanvas");
            DontDestroyOnLoad(canvasGo);
            overlayCanvas = canvasGo.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 200;
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            overlayRoot = canvasGo.GetComponent<RectTransform>();
            _band.Ensure(overlayRoot);
        }

        public void SetStripLayout(ShellMetrics metrics) => _metrics = metrics;

        public bool IsGlobalDragActive() => _armed || _dragging || _flying;

        public bool IsTrackingPickable(ICqPickable pickable) =>
            _owner != null && ReferenceEquals(_owner, pickable) && (_dragging || _flying);

        /// <summary>按下至松手整段会话（含待拖拽 armed 与飞行中）。</summary>
        public bool IsSessionFor(ICqPickable pickable) =>
            _owner != null && ReferenceEquals(_owner, pickable) && (_armed || _dragging || _flying);

        public void BeginPickableDrag(ICqPickable pickable, Vector2 pressScreen)
        {
            if (_owner != null && ReferenceEquals(_owner, pickable) && _armed)
                return;

            if (_dragging || _flying || _ownerOnOverlay)
                CancelSession();
            else
                DisarmSession();

            _owner = pickable;
            _armed = true;
            _dragging = false;
            _dragMode = PickDragMode.Undecided;
            _pressClient = WinMouseInput.ClientPosition;
            _bodySize = pickable.GetDragBodySize();
            _slingshotAnchor = ShellUiUtil.UnityScreenToOverlayFeet(pickable.GetDragAnchorScreen());
            _grabOffset = _slingshotAnchor - ShellUiUtil.ClientToOverlayFeet(_pressClient);
            RememberSessionMapPos(pickable);
            RefreshCapture();
        }

        void RememberSessionMapPos(ICqPickable pickable)
        {
            if (pickable.IsOnCampMap())
            {
                _sessionStartMapPos = pickable.RectTransform.anchoredPosition;
                return;
            }

            var mapParent = pickable.GetCampMapParent();
            if (mapParent != null)
            {
                _sessionStartMapPos = pickable.MapPositionFromOverlayFeet(
                    pickable.RectTransform.anchoredPosition, mapParent);
                return;
            }

            _sessionStartMapPos = pickable.RectTransform.anchoredPosition;
        }

        public List<RectInt> CollectDragHitRects()
        {
            var list = new List<RectInt>();
            if (!IsGlobalDragActive())
                return list;
            if (_owner != null && (_ownerOnOverlay || _dragging || _flying))
                list.Add(ShellUiUtil.RectTransformToScreenRect(_owner.RectTransform));
            return list;
        }

        void Update()
        {
            if (_armed && !WinMouseInput.IsLeftHeld())
                EndSessionFromRelease();

            if (!_armed || _owner == null)
                return;

            var client = WinMouseInput.ClientPosition;
            if (!_dragging)
            {
                var delta = client - _pressClient;
                if (delta.magnitude < ShellLayout.DragThreshold)
                    return;

                _dragMode = ResolveDragMode(delta, _owner);
                _dragging = true;

                if (_dragMode == PickDragMode.Slingshot)
                    BeginSlingshotDrag();
                else if (_dragMode == PickDragMode.PullOut)
                    BeginPullOutDrag();
                else
                    BeginGroundSlideDrag();
            }

            var unityScreen = ShellUiUtil.ClientToUnityScreen(client);

            if (_dragMode == PickDragMode.GroundSlide)
            {
                UpdateGroundSlide(unityScreen);
                return;
            }

            if (_dragMode == PickDragMode.PullOut)
            {
                UpdatePullOut(client);
                return;
            }

            UpdateSlingshot(client);
        }

        void AttachOwnerToOverlay(RectTransform rt)
        {
            var worldFeet = ShellUiUtil.GetFeetWorldPosition(rt);
            rt.SetParent(overlayRoot, false);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.position = worldFeet;
        }

        void BeginSlingshotDrag()
        {
            _campMapParent = _owner.GetCampMapParent();
            if (_campMapParent == null)
            {
                CancelSession();
                return;
            }

            _owner.RememberCampMapParent(_campMapParent);
            RememberSessionMapPos(_owner);

            var rt = _owner.RectTransform;
            AttachOwnerToOverlay(rt);
            _slingshotAnchor = rt.anchoredPosition;
            _grabOffset = _slingshotAnchor - ShellUiUtil.ClientToOverlayFeet(_pressClient);
            _ownerOnOverlay = true;

            _owner.OnGlobalDragStarted(slingshotMode: true);
        }

        void BeginPullOutDrag()
        {
            var rt = _owner.RectTransform;
            _campMapParent = _owner.GetCampMapParent();
            if (_campMapParent == null)
            {
                CancelSession();
                return;
            }
            _owner.RememberCampMapParent(_campMapParent);

            if (rt.parent != overlayRoot)
                AttachOwnerToOverlay(rt);

            _overlayGrabOffset = rt.anchoredPosition - ShellUiUtil.ClientToOverlayFeet(_pressClient);
            _ownerOnOverlay = true;
            _owner.OnGlobalDragStarted(slingshotMode: false);
            _band.Hide();
        }

        void BeginGroundSlideDrag()
        {
            _campMapParent = _owner.GetCampMapParent();
            if (_campMapParent == null)
            {
                CancelSession();
                return;
            }
            var local = ScreenToMapLocal(ShellUiUtil.ClientToUnityScreen(_pressClient), _campMapParent);
            _groundSlideGrabOffset = new Vector2(
                _owner.RectTransform.anchoredPosition.x - local.x,
                0f);
            _owner.BeginGroundSlideSession();
            _owner.OnGlobalDragStarted(slingshotMode: false);
            _band.Hide();
        }

        void UpdateGroundSlide(Vector2 unityScreen)
        {
            var mapPos = ScreenToMapLocal(unityScreen, _campMapParent);
            mapPos.x += _groundSlideGrabOffset.x;
            mapPos = _owner.ClampGroundSlide(mapPos);
            _owner.RectTransform.anchoredPosition = mapPos;
            _owner.OnGlobalDragGroundSlideMove(mapPos);
            RefreshCapture();
        }

        void UpdatePullOut(Vector2 client)
        {
            var pos = ClampPullOut(ShellUiUtil.ClientToOverlayFeet(client) + _overlayGrabOffset);
            _owner.RectTransform.anchoredPosition = pos;
            _owner.OnGlobalDragPullOutMove(pos);
            RefreshCapture();
        }

        void UpdateSlingshot(Vector2 client)
        {
            var feetPos = ShellUiUtil.ClientToOverlayFeet(client) + _grabOffset;
            if (_owner.UseSlingshot)
                feetPos = _owner.ClampSlingshotPull(_slingshotAnchor, feetPos);

            _owner.RectTransform.anchoredPosition = feetPos;
            _owner.OnGlobalDragMove(feetPos, _slingshotAnchor);
            _band.UpdateBand(_slingshotAnchor, feetPos);
            RefreshCapture();
        }

        static PickDragMode ResolveDragMode(Vector2 clientDelta, ICqPickable owner)
        {
            if (!owner.IsOnCampMap())
                return PickDragMode.PullOut;

            var th = ShellLayout.DragThreshold;
            var ax = Mathf.Abs(clientDelta.x);
            var ay = Mathf.Abs(clientDelta.y);

            if (ay < th)
                return PickDragMode.GroundSlide;

            if (ay > ax)
            {
                // 客户端 Y 向下；向上拖 = clientDelta.y 负
                if (clientDelta.y <= -th)
                    return PickDragMode.PullOut;
                if (clientDelta.y >= th)
                    return PickDragMode.Slingshot;
            }

            return PickDragMode.GroundSlide;
        }

        Vector2 ClampPullOut(Vector2 overlayFeet)
        {
            var halfW = _bodySize.x * 0.5f;
            var x = Mathf.Clamp(overlayFeet.x, halfW, Screen.width - halfW);
            var minY = -Screen.height + _bodySize.y;
            var maxY = 0f;
            var y = Mathf.Clamp(overlayFeet.y, minY, maxY);
            return new Vector2(x, y);
        }

        Vector2 ScreenToMapLocal(Vector2 screenPos, RectTransform mapContent)
        {
            if (mapContent == null)
                return _owner.RectTransform.anchoredPosition;
            var cam = ShellUiUtil.GetUiCamera(mapContent);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(mapContent, screenPos, cam, out var local);
            return local;
        }

        Vector2 OverlayFeetToMapLocal(Vector2 overlayFeet)
        {
            var screen = ShellUiUtil.OverlayFeetToUnityScreen(overlayFeet);
            return ScreenToMapLocal(screen, _campMapParent);
        }

        float GetStripTopClientY()
        {
            if (_metrics.WindowHeight > 16f)
                return _metrics.StripTopY;
            return Screen.height * (1f - ShellLayout.StripRatio);
        }

        bool IsOverlayAboveStrip(Vector2 overlayFeet) =>
            -overlayFeet.y < GetStripTopClientY() - 6f;

        void EndSessionFromRelease()
        {
            if (!_dragging)
            {
                EndSession(wasClick: true);
                return;
            }

            if (_dragMode == PickDragMode.GroundSlide)
            {
                _owner?.OnGlobalRepositionEnded();
                FinishSession();
                return;
            }

            if (_dragMode == PickDragMode.PullOut)
            {
                var overlayFeet = _owner.RectTransform.anchoredPosition;
                if (IsOverlayAboveStrip(overlayFeet))
                {
                    _owner?.OnGlobalPullOutParked();
                    FinishSession();
                    return;
                }
                ReturnPullOutToCamp(overlayFeet);
                return;
            }

            if (_owner != null && _owner.UseSlingshot && _ownerOnOverlay)
            {
                var p = _owner.GetSlingshotParams();
                var feetPos = _owner.RectTransform.anchoredPosition;
                var pull = _slingshotAnchor - feetPos;
                if (pull.y > 0f && pull.magnitude >= p.minLaunchPull)
                {
                    LaunchSlingshot();
                    return;
                }
            }

            EndSession(wasClick: false);
        }

        void ReturnPullOutToCamp(Vector2 overlayFeet)
        {
            var owner = _owner;
            if (owner == null || _campMapParent == null)
            {
                FinishSession();
                return;
            }

            owner.RectTransform.anchoredPosition = overlayFeet;
            var mapPos = owner.MapPositionFromOverlayFeet(overlayFeet, _campMapParent);
            owner.RectTransform.SetParent(_campMapParent, false);
            owner.ApplyCampMapLayout(mapPos);
            owner.OnGlobalRepositionEnded();
            FinishSession();
        }

        void FinishSession()
        {
            DisarmSession();
        }

        void EndSession(bool wasClick)
        {
            var owner = _owner;
            var doClick = wasClick && owner != null && !_dragging;
            if (doClick)
                DisarmSession();
            else
                CancelSession();
            if (!doClick)
                return;
            CqStandaloneDiag.Write($"[Click] unit {owner.RectTransform.name}");
            owner.OnClicked();
        }

        void DisarmSession()
        {
            _armed = false;
            _dragging = false;
            _flying = false;
            _dragMode = PickDragMode.Undecided;
            _ownerOnOverlay = false;
            _owner = null;
            _campMapParent = null;
            _band.Hide();
            RefreshCapture();
        }

        void RestoreOwnerToSessionMap()
        {
            if (_owner == null || _campMapParent == null)
                return;
            _owner.RectTransform.SetParent(_campMapParent, false);
            _owner.ApplyCampMapLayout(_sessionStartMapPos);
        }

        void FixedUpdate()
        {
            if (!_flying || _owner == null || !_ownerOnOverlay)
                return;

            var p = _owner.GetSlingshotParams();
            _flyVy -= p.gravity * Time.fixedDeltaTime;

            var feetPos = _owner.RectTransform.anchoredPosition;
            feetPos.x += _flyVx * Time.fixedDeltaTime;
            feetPos.y += _flyVy * Time.fixedDeltaTime;
            feetPos = BounceFlightX(feetPos, p.wallBounce);
            _owner.RectTransform.anchoredPosition = feetPos;

            if (_owner is CqPickable pickable)
                pickable.NotifyDragFlying(feetPos, new Vector2(_flyVx, _flyVy));

            RefreshCapture();

            _fallGroundFeetY = ComputeGroundFeetOverlayY(feetPos.x);

            if (_flyVy < 0f && TryLandOnRoof(feetPos))
                return;

            if (feetPos.y <= _fallGroundFeetY && _flyVy < 0f)
            {
                if (_landBounceLeft > 0 && Mathf.Abs(_flyVy) > 120f)
                {
                    _landBounceLeft--;
                    feetPos.y = _fallGroundFeetY;
                    _flyVy = Mathf.Abs(_flyVy) * 0.38f;
                    _flyVx *= 0.72f;
                    _owner.RectTransform.anchoredPosition = feetPos;
                    return;
                }
                Land(feetPos);
            }
        }

        Vector2 BounceFlightX(Vector2 pos, float bounce)
        {
            var w = Screen.width;
            var half = _bodySize.x * 0.5f;
            if (pos.x < half)
            {
                pos.x = half;
                _flyVx = -_flyVx * bounce;
            }
            else if (pos.x > w - half)
            {
                pos.x = w - half;
                _flyVx = -_flyVx * bounce;
            }
            return pos;
        }

        bool TryLandOnRoof(Vector2 feetOverlay)
        {
            if (_owner == null || _campMapParent == null)
                return false;

            var mapFeet = OverlayFeetToMapLocal(feetOverlay);
            if (!CqStandResolver.TryFindRoofLanding(mapFeet.x, _bodySize.x, _owner.GetGroundAnchoredY(), out var roofStandY))
                return false;

            var deckOverlayFeetY = CqStandResolver.MapStandYToOverlayFeetY(roofStandY, mapFeet.x, _campMapParent);
            if (feetOverlay.y > deckOverlayFeetY + 2f)
                return false;

            if (_landBounceLeft > 0 && Mathf.Abs(_flyVy) > 90f)
            {
                _landBounceLeft--;
                _owner.RectTransform.anchoredPosition = new Vector2(feetOverlay.x, deckOverlayFeetY);
                _flyVy = Mathf.Abs(_flyVy) * 0.28f;
                _flyVx *= 0.65f;
                return true;
            }

            Land(new Vector2(feetOverlay.x, deckOverlayFeetY));
            return true;
        }

        float ComputeGroundFeetOverlayY(float feetOverlayX)
        {
            if (_owner == null || _campMapParent == null)
                return _slingshotAnchor.y;

            var mapX = OverlayFeetToMapLocal(new Vector2(feetOverlayX, _slingshotAnchor.y)).x;
            return CqStandResolver.MapStandYToOverlayFeetY(
                _owner.GetGroundAnchoredY(), mapX, _campMapParent);
        }

        void LaunchSlingshot()
        {
            var feetPos = _owner.RectTransform.anchoredPosition;
            var p = _owner.GetSlingshotParams();
            var pull = _slingshotAnchor - feetPos;
            _flyVx = pull.x * p.launchPower;
            _flyVy = pull.y * p.launchPower;
            _fallGroundFeetY = ComputeGroundFeetOverlayY(feetPos.x);
            _landBounceLeft = 1;
            _flying = true;
            _armed = false;
            _dragging = false;
            _band.Hide();
            RefreshCapture();
        }

        void Land(Vector2 feetOverlay)
        {
            _flying = false;
            if (_owner != null && _campMapParent != null)
            {
                _owner.RectTransform.anchoredPosition = feetOverlay;
                CommitOwnerToCampMap();
            }
            _owner?.OnGlobalDragLanded(feetOverlay);
            _owner = null;
            _ownerOnOverlay = false;
            _campMapParent = null;
            RefreshCapture();
        }

        void CommitOwnerToCampMap()
        {
            var owner = _owner;
            if (owner == null || _campMapParent == null)
                return;

            var overlayFeet = owner.RectTransform.anchoredPosition;
            var mapPos = owner.MapPositionFromOverlayFeet(overlayFeet, _campMapParent);

            owner.RectTransform.SetParent(_campMapParent, false);
            owner.ApplyCampMapLayout(mapPos);
        }

        void CancelSession()
        {
            if (_dragging && _dragMode == PickDragMode.PullOut && _owner != null && _campMapParent != null &&
                _owner.RectTransform.parent == overlayRoot && !IsOverlayAboveStrip(_owner.RectTransform.anchoredPosition))
            {
                ReturnPullOutToCamp(_owner.RectTransform.anchoredPosition);
                return;
            }

            if (_ownerOnOverlay && _owner != null && _campMapParent != null && !_flying)
                RestoreOwnerToSessionMap();

            if (_dragging || _ownerOnOverlay || _flying)
                _owner?.OnGlobalDragCancelled();

            DisarmSession();
        }

        void RefreshCapture()
        {
            WinPassthrough.Instance?.SetCaptureAll(IsGlobalDragActive());
        }

        public void OnBeginDrag(PointerEventData eventData) { }
        public void OnDrag(PointerEventData eventData) { }
        public void OnEndDrag(PointerEventData eventData) { }
    }
}
