using TBH.CQ.Interaction;
using TBH.CQ.Platform;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Shell
{
    /// <summary>
    /// 底栏点击/拖拽：轮询 Win32 鼠标，不依赖 EventSystem。
    /// 建筑：按下即开弹窗；单位：短按由 CqShellController 处理，长按拖拽/弹射。
    /// </summary>
    [DefaultExecutionOrder(0)]
    public sealed class CqStripInput : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindObjectOfType<CqStripInput>() != null)
                return;
            var go = new GameObject(nameof(CqStripInput));
            DontDestroyOnLoad(go);
            go.AddComponent<CqStripInput>();
        }

        void Update()
        {
            var popup = CqPopupService.Instance;
            var probe = PickableProbe.Instance;
            if (probe == null)
                return;

            probe.RefreshHoverNow();

            if (popup != null && popup.IsOpen)
            {
                HandlePopupToggleClick(probe, popup);
                return;
            }

            var questPanel = CqQuestPanelStub.Instance;
            if (questPanel != null && questPanel.IsOpen)
            {
                HandleQuestPanelClick(questPanel);
                return;
            }

            var hudPanel = CqHudPanelStub.Instance;
            if (hudPanel != null && hudPanel.IsOpen)
            {
                HandleHudPanelClick(hudPanel);
                return;
            }

            var buildSession = CqBuildSession.Instance;
            if (buildSession != null && buildSession.IsActive)
            {
                buildSession.HandleStripInput();
                return;
            }

            if (MapPanController.Instance != null && MapPanController.Instance.IsMapPanActive)
                return;

            if (WinMouseInput.LeftDown)
            {
                if (TryHudDockClick())
                    return;
                if (TryQuestHudClick())
                    return;
            }

            if (!WinMouseInput.LeftDown)
                return;

            var pick = probe.GetHovered();
            if (pick == null)
                return;

            // 建筑：点击即弹窗（不等抬起，避免穿透模式丢 MouseUp）
            if (!pick.Draggable)
            {
                CqStandaloneDiag.Write($"[Click] {pick.name}");
                pick.OnClicked();
                return;
            }

            // 单位：按下即 arm；移动超阈值拖拽，松手短按弹窗（CqShellController）
            if (pick.UseSlingshot)
            {
                var shell = CqShellController.Instance;
                if (shell != null && !shell.IsSessionFor(pick))
                    shell.BeginPickableDrag(pick, WinMouseInput.ScreenPosition);
            }
        }

        static void HandlePopupToggleClick(PickableProbe probe, CqPopupService popup)
        {
            if (!WinMouseInput.LeftDown)
                return;

            var screenPos = WinMouseInput.ScreenPosition;
            if (popup.TryHandleDesktopClick(screenPos))
                return;
            if (popup.IsPointerOverPopup(screenPos))
                return;

            var pick = probe.GetHovered();
            if (pick != null && pick == popup.CurrentSource)
                popup.ToggleFrom(pick);
        }

        static void HandleQuestPanelClick(CqQuestPanelStub panel)
        {
            if (!WinMouseInput.LeftDown)
                return;

            var screenPos = WinMouseInput.ScreenPosition;
            if (panel.TryHandleDesktopClick(screenPos))
                return;
            if (panel.ContainsScreenPoint(screenPos))
                return;

            if (TryQuestHudClick())
                return;

            panel.Close();
        }

        static void HandleHudPanelClick(CqHudPanelStub panel)
        {
            if (!WinMouseInput.LeftDown)
                return;

            var screenPos = WinMouseInput.ScreenPosition;
            if (panel.TryHandleDesktopClick(screenPos))
                return;
            if (panel.ContainsScreenPoint(screenPos))
                return;

            if (TryHudDockClick())
                return;

            panel.Close();
        }

        static bool TryHudDockClick()
        {
            var dock = CqHudDockMenu.Instance;
            if (dock == null)
                return false;
            var screenPos = WinMouseInput.ScreenPosition;
            return dock.TryHandleClick(screenPos);
        }

        static bool TryQuestHudClick()
        {
            var hud = Object.FindObjectOfType<CqQuestHudClick>();
            if (hud == null || !hud.ContainsScreenPoint(WinMouseInput.ScreenPosition))
                return false;
            hud.OnClicked();
            return true;
        }
    }
}
