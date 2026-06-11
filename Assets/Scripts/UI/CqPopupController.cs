using TBH.CQ.Gameplay;
using TBH.CQ.Interaction;
using TBH.CQ.Platform;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>弹窗控制器。对标 cq_popup.gd。</summary>
    public sealed class CqPopupController : MonoBehaviour
    {
        CqPopupBuilder.Built _ui;
        Canvas _canvas;
        CqPickable _anchor;
        CqPopupStyle _style;
        bool _open;
        bool _hasOverrideAnchor;
        RectInt _overrideAnchorClientRect;

        public bool IsOpen => _open;

        public bool ContainsScreenPoint(Vector2 screenPos)
        {
            if (!_open || _ui?.Panel == null)
                return false;
            return RectTransformUtility.RectangleContainsScreenPoint(_ui.Panel, screenPos, null);
        }

        public bool TryGetPanelClientRect(out RectInt rect)
        {
            if (!_open || _ui?.Panel == null)
            {
                rect = default;
                return false;
            }

            rect = ShellUiUtil.RectTransformToScreenRect(_ui.Panel);
            return rect.width > 0 && rect.height > 0;
        }

        public bool TryHandleDesktopClick(Vector2 screenPos)
        {
            if (!_open || !WinMouseInput.LeftDown || _ui == null)
                return false;

            if (_style == CqPopupStyle.LargeLeft)
            {
                if (TryInvokeFooterButton(screenPos))
                    return true;
                if (_anchor != null &&
                    CqPopupBaselineBinder.TryInvokeBuildingSlot(_ui, _anchor, screenPos))
                    return true;
            }
            else if (TryInvokeFooterButton(screenPos))
            {
                return true;
            }

            if (_ui.CloseButton == null)
                return false;
            var closeRt = _ui.CloseButton.GetComponent<RectTransform>();
            if (closeRt == null)
                return false;
            if (!RectTransformUtility.RectangleContainsScreenPoint(closeRt, screenPos, null))
                return false;
            Close();
            return true;
        }

        bool TryInvokeFooterButton(Vector2 screenPos)
        {
            if (_ui.FooterButtons == null)
                return false;
            foreach (var btn in _ui.FooterButtons)
            {
                if (btn == null)
                    continue;
                var rt = btn.GetComponent<RectTransform>();
                if (rt == null)
                    continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null))
                    continue;
                btn.onClick.Invoke();
                return true;
            }
            return false;
        }

        public void Initialize(CqPopupBuilder.Built built, Canvas canvas)
        {
            _ui = built;
            _canvas = canvas;
            _ui.CloseButton.onClick.AddListener(Close);
        }

        public void OpenFor(CqPickable pickable)
        {
            OpenFor(pickable, default);
        }

        public void OpenFor(CqPickable pickable, RectInt anchorClientRect)
        {
            if (_ui == null || pickable == null)
                return;

            _anchor = pickable;
            _style = pickable.PopupStyle;
            _overrideAnchorClientRect = anchorClientRect;
            _hasOverrideAnchor = anchorClientRect.width > 0 && anchorClientRect.height > 0;
            _ui.TitleLabel.text = pickable.PopupTitle;
            _ui.BodyLabel.text = pickable.PopupBody;
            CqPopupBuilder.ApplyStyle(_ui, _style);
            CqPopupBaselineBinder.Apply(_ui, pickable, _style);
            _ui.DragHandle.ResetUserMoved();

            gameObject.SetActive(true);
            _open = true;
            transform.SetAsLastSibling();

            Canvas.ForceUpdateCanvases();
            if (_hasOverrideAnchor)
                LayoutAtOverrideAnchor();
            else
                CqPopupBuilder.LayoutAtAnchor(_ui, _canvas, pickable.RectTransform, _style);
            NotifyGameplayHooks(pickable);
            CqOverlayPassthrough.Refresh();
            var p = _ui.Panel.anchoredPosition;
            CqStandaloneDiag.Write(
                $"[Popup] open {pickable.PopupTitle} pos=({p.x:F0},{p.y:F0}) size={_ui.Panel.sizeDelta}");
        }

        public void Close()
        {
            if (!_open)
                return;
            _open = false;
            _anchor = null;
            _hasOverrideAnchor = false;
            gameObject.SetActive(false);
            CqOverlayPassthrough.Refresh();
        }

        public void SetBodyText(string text)
        {
            if (_ui?.BodyLabel != null)
                _ui.BodyLabel.text = text;
        }

        void LateUpdate()
        {
            if (!_open || _anchor == null || _ui.DragHandle.UserMoved)
                return;
            if (_ui.DragHandle != null && _ui.DragHandle.IsDragging)
                return;
            if (_hasOverrideAnchor)
                LayoutAtOverrideAnchor();
            else
                CqPopupBuilder.LayoutAtAnchor(_ui, _canvas, _anchor.RectTransform, _style);
        }

        void LayoutAtOverrideAnchor()
        {
            if (_ui?.Panel == null || !_hasOverrideAnchor)
                return;
            CqPopupBuilder.LayoutAtAnchorRect(_ui, _overrideAnchorClientRect, _style);
        }

        static void NotifyGameplayHooks(CqPickable pickable)
        {
            if (pickable == null)
                return;
            if (pickable.PopupStyle == CqPopupStyle.LargeLeft &&
                BuildingCatalog.TryGet(pickable.ContentId, out _))
            {
                BuildingService.Instance?.OnBuildingPopupOpened(pickable.ContentId, pickable.PopupBody);
            }
            else if (pickable.PopupStyle != CqPopupStyle.LargeLeft)
            {
                HeroService.Instance?.OnHeroPopupOpened(pickable.ContentId, pickable.PopupBody);
            }
        }
    }
}
