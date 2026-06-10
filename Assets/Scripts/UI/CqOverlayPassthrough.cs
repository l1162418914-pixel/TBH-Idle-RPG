using TBH.CQ.Platform;
using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.UI
{
    /// <summary>弹窗 / 任务 / Hud 面板打开时的穿透刷新。</summary>
    public static class CqOverlayPassthrough
    {
        public static bool AnyOverlayOpen =>
            (CqPopupService.Instance != null && CqPopupService.Instance.IsOpen) ||
            (CqQuestPanelStub.Instance != null && CqQuestPanelStub.Instance.IsOpen) ||
            (CqHudPanelStub.Instance != null && CqHudPanelStub.Instance.IsOpen);

        public static void Refresh()
        {
            if (ShellPlatform.UseNativeDesktopShell)
            {
                if (AnyOverlayOpen)
                    WinPassthrough.Instance?.SetCaptureAll(true);
                else
                    WinPassthrough.Instance?.SetCaptureAll(false);
            }

            ShellBootstrap.Instance?.RefreshHitRegions();
        }
    }
}
