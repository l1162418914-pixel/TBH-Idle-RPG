using TBH.CQ.Platform;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>弹窗标题栏拖拽（EventSystem + Win32 双通道，穿透模式可用）。</summary>
    [DefaultExecutionOrder(15)]
    public sealed class CqPopupDragHandle : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IPointerDownHandler
    {
        RectTransform _panel;
        RectTransform _titleBar;
        RectTransform _canvasRt;
        Canvas _canvas;
        Vector2 _grabOffset;
        bool _userMoved;
        bool _dragging;

        public bool UserMoved => _userMoved;
        public bool IsDragging => _dragging;

        public void Bind(RectTransform panel, RectTransform titleBar, Canvas canvas)
        {
            _panel = panel;
            _titleBar = titleBar;
            _canvas = canvas;
            _canvasRt = canvas != null ? canvas.GetComponent<RectTransform>() : null;
        }

        public void ResetUserMoved()
        {
            _userMoved = false;
            _dragging = false;
        }

        void Update()
        {
            if (!WinMouseInput.UseWin32 || _panel == null || _titleBar == null)
                return;

            if (_dragging)
            {
                if (!WinMouseInput.IsLeftHeld())
                {
                    _dragging = false;
                    return;
                }
                DragToScreen(WinMouseInput.ScreenPosition);
                return;
            }

            if (!WinMouseInput.LeftDown)
                return;
            if (!ContainsTitleBar(WinMouseInput.ScreenPosition))
                return;
            TryBeginDrag(WinMouseInput.ScreenPosition);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (WinMouseInput.UseWin32)
                return;
            TryBeginDrag(eventData.position);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (WinMouseInput.UseWin32)
                return;
            TryBeginDrag(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (WinMouseInput.UseWin32)
                return;
            DragToScreen(eventData.position);
        }

        void TryBeginDrag(Vector2 screenPos)
        {
            if (_panel == null || _canvasRt == null)
                return;
            if (!ContainsTitleBar(screenPos))
                return;
            if (!ScreenPointToLocal(screenPos, out var local))
                return;
            _grabOffset = local - _panel.anchoredPosition;
            _userMoved = true;
            _dragging = true;
        }

        void DragToScreen(Vector2 screenPos)
        {
            if (_panel == null || _canvasRt == null)
                return;
            if (!ScreenPointToLocal(screenPos, out var local))
                return;
            _panel.anchoredPosition = ClampDrag(local - _grabOffset);
            ShellBootstrap.Instance?.RefreshHitRegions();
        }

        bool ContainsTitleBar(Vector2 screenPos) =>
            RectTransformUtility.RectangleContainsScreenPoint(_titleBar, screenPos, GetCam());

        bool ScreenPointToLocal(Vector2 screenPos, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvasRt, screenPos, GetCam(), out local);

        Vector2 ClampDrag(Vector2 pos)
        {
            var size = _panel.sizeDelta;
            var clientTop = -pos.y;
            return CqPopupBuilder.ClampPopupTopLeftClient(pos.x, clientTop, size, -1f);
        }

        Camera GetCam() =>
            _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _canvas.worldCamera
                : null;
    }
}
