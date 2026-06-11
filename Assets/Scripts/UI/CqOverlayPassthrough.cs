using System.Collections.Generic;
using TBH.CQ.Camp;
using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.UI
{
    /// <summary>弹窗 / 面板打开时只扩展 block 区域，不全窗 SetCaptureAll（条外仍可点桌面）。</summary>
    public static class CqOverlayPassthrough
    {
        public static bool AnyOverlayOpen =>
            (CqPopupService.Instance != null && CqPopupService.Instance.IsOpen) ||
            (CqQuestPanelStub.Instance != null && CqQuestPanelStub.Instance.IsOpen) ||
            (CqSettingsPanel.Instance != null && CqSettingsPanel.Instance.IsOpen) ||
            (CqHudPanelStub.Instance != null && CqHudPanelStub.Instance.IsOpen) ||
            (CqCampTaskPanel.Instance != null && CqCampTaskPanel.Instance.IsOpen) ||
            (CqBuildSession.Instance != null && CqBuildSession.Instance.IsPanelOpen);

        public static void Refresh() => ShellBootstrap.Instance?.RefreshHitRegions();

        public static void CollectOpenPanelRects(List<RectInt> outRects)
        {
            if (outRects == null)
                return;

            if (CqPopupService.Instance != null &&
                CqPopupService.Instance.TryGetPanelClientRect(out var popup))
                outRects.Add(popup);

            if (CqQuestPanelStub.Instance != null &&
                CqQuestPanelStub.Instance.TryGetPanelClientRect(out var quest))
                outRects.Add(quest);

            if (CqSettingsPanel.Instance != null &&
                CqSettingsPanel.Instance.TryGetPanelClientRect(out var settings))
                outRects.Add(settings);

            if (CqHudPanelStub.Instance != null &&
                CqHudPanelStub.Instance.TryGetPanelClientRect(out var hud))
                outRects.Add(hud);

            if (CqCampTaskPanel.Instance != null &&
                CqCampTaskPanel.Instance.TryGetPanelClientRect(out var campTask))
                outRects.Add(campTask);
        }
    }
}
