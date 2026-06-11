using TBH.CQ.Gameplay;
using TBH.CQ.Platform;
using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Presentation
{
    /// <summary>屏幕坐标 → StageBand 分区；REEL-1a 用 Camp/Map Segment Rect。</summary>
    public static class StageBandClickZoneResolver
    {
        /// <summary><see cref="WinMouseInput.ScreenPosition"/>：Unity 系，Y 自屏幕底向上。</summary>
        public static StageBandClickZone Resolve(Vector2 screenPos)
        {
            var bootstrap = ShellBootstrap.Instance;
            if (bootstrap == null)
                return StageBandClickZone.None;

            var m = bootstrap.Metrics;
            if (m.WindowHeight < 1f)
                return StageBandClickZone.None;

            if (IsHud(screenPos))
                return StageBandClickZone.Hud;

            var client = WinClientArea.UnityScreenToClient(screenPos);
            if (client.y < m.StripTopY)
                return StageBandClickZone.Pass;

            if (client.y < m.StageTopY)
                return StageBandClickZone.Sky;

            if (CqModules.Reel1a)
            {
                if (ContainsScreen(bootstrap.CampSegment, screenPos))
                    return StageBandClickZone.Camp;
                if (ContainsScreen(bootstrap.MapSegment, screenPos))
                    return StageBandClickZone.Map;
                return StageBandClickZone.None;
            }

            var campShare = ResolveCampShareForHitTest();
            var campBoundaryX = m.WindowWidth * campShare;
            return screenPos.x < campBoundaryX
                ? StageBandClickZone.Camp
                : StageBandClickZone.Map;
        }

        static bool ContainsScreen(RectTransform rt, Vector2 screenPos)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy)
                return false;
            return RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null);
        }

        static float ResolveCampShareForHitTest()
        {
            if (StageBandLayoutPresenter.Instance != null)
                return StageBandLayoutPresenter.Instance.CampShare;
            var svc = StageBandPresentationService.Instance;
            if (svc != null)
                return svc.TargetCampShare;
            return StageBandPresentationLayout.NeutralCampShare;
        }

        static bool IsHud(Vector2 screenPos)
        {
            var dock = CqHudDockMenu.Instance;
            if (dock != null && dock.ContainsScreenPoint(screenPos))
                return true;

            if (CqModules.MusicPlayerUi)
            {
                var music = CqMusicPlayerDock.Instance;
                if (music != null && music.ContainsScreenPoint(screenPos))
                    return true;
            }

            var quest = Object.FindObjectOfType<CqQuestHudClick>();
            if (quest != null && quest.ContainsScreenPoint(screenPos))
                return true;

            var settingsPanel = CqSettingsPanel.Instance;
            if (settingsPanel != null && settingsPanel.IsOpen && settingsPanel.ContainsScreenPoint(screenPos))
                return true;

            var hudPanel = CqHudPanelStub.Instance;
            if (hudPanel != null && hudPanel.IsOpen && hudPanel.ContainsScreenPoint(screenPos))
                return true;

            var questPanel = CqQuestPanelStub.Instance;
            if (questPanel != null && questPanel.IsOpen && questPanel.ContainsScreenPoint(screenPos))
                return true;

            var buildPanel = CqBuildPanel.Instance;
            if (buildPanel != null && buildPanel.IsOpen && buildPanel.ContainsScreenPoint(screenPos))
                return true;

            return false;
        }
    }
}
