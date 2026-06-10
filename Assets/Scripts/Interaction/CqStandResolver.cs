using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Interaction
{
    /// <summary>单位落脚高度：地面 / 屋顶平台。</summary>
    public static class CqStandResolver
    {
        public static Vector2 ResolveMapPosition(Vector2 mapPos, float unitWidth, float defaultGroundY)
        {
            mapPos.y = ResolveStandY(mapPos.x, unitWidth, defaultGroundY);
            return mapPos;
        }

        public static float ResolveStandY(float feetCenterX, float unitWidth, float defaultGroundY)
        {
            var half = unitWidth * 0.5f;
            var best = defaultGroundY;
            foreach (var roof in CqRoofRegistry.All)
            {
                if (roof == null || !roof.isActiveAndEnabled)
                    continue;
                if (!roof.ContainsFeetX(feetCenterX, half))
                    continue;
                var y = roof.DeckStandY;
                if (y > best)
                    best = y;
            }
            return best;
        }

        public static bool TryFindRoofLanding(float feetCenterX, float unitWidth, float defaultGroundY, out float standY)
        {
            standY = defaultGroundY;
            var found = false;
            var half = unitWidth * 0.5f;
            foreach (var roof in CqRoofRegistry.All)
            {
                if (roof == null || !roof.isActiveAndEnabled)
                    continue;
                if (!roof.ContainsFeetX(feetCenterX, half))
                    continue;
                var y = roof.DeckStandY;
                if (y > standY)
                {
                    standY = y;
                    found = true;
                }
            }
            return found && standY > defaultGroundY + 4f;
        }

        /// <summary>从屋顶上开始水平拖：仍在当前高度对应的屋顶上则保持 deck Y，走出边缘才落地。</summary>
        public static float ResolveRoofSlideY(float feetCenterX, float unitWidth, float defaultGroundY, float slideStartY)
        {
            var half = unitWidth * 0.5f;
            foreach (var roof in CqRoofRegistry.All)
            {
                if (roof == null || !roof.isActiveAndEnabled)
                    continue;
                if (!roof.ContainsFeetX(feetCenterX, half))
                    continue;
                var y = roof.DeckStandY;
                if (y >= slideStartY - 6f)
                    return y;
            }

            return defaultGroundY;
        }

        public static float MapStandYToOverlayFeetY(float mapStandY, float mapFeetX, RectTransform mapContent)
        {
            if (mapContent == null)
                return 0f;
            var screen = MapLocalToScreen(new Vector2(mapFeetX, mapStandY), mapContent);
            return ToOverlayFeetY(screen);
        }

        public static Vector2 MapLocalToScreen(Vector2 mapLocal, RectTransform mapContent)
        {
            var world = mapContent.TransformPoint(mapLocal);
            var cam = ShellUiUtil.GetUiCamera(mapContent);
            return RectTransformUtility.WorldToScreenPoint(cam, world);
        }

        public static Vector2 OverlayFeetToMapPosition(Vector2 overlayFeet, RectTransform mapContent, float unitWidth,
            float groundY)
        {
            if (mapContent == null)
                return new Vector2(0f, groundY);

            var screen = ShellUiUtil.OverlayFeetToUnityScreen(overlayFeet);
            var cam = ShellUiUtil.GetUiCamera(mapContent);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(mapContent, screen, cam, out var local);

            var half = unitWidth * 0.5f;
            var maxCenter = Mathf.Max(half, mapContent.rect.width - half);
            local.x = Mathf.Clamp(local.x, half, maxCenter);

            var standY = ResolveStandY(local.x, unitWidth, groundY);
            if (standY > groundY + 4f)
            {
                var roofOverlayFeetY = MapStandYToOverlayFeetY(standY, local.x, mapContent);
                if (overlayFeet.y >= roofOverlayFeetY - 14f)
                    local.y = standY;
                else
                    local.y = groundY;
            }
            else
                local.y = groundY;
            return local;
        }

        public static float ToOverlayFeetY(Vector2 unityScreen) =>
            ShellUiUtil.UnityScreenToOverlayFeet(unityScreen).y;
    }
}
