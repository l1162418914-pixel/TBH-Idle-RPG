using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Camp
{
    /// <summary>营地水平格网：占格、坐标换算。</summary>
    public static class CqCampGrid
    {
        public const float CellWidth = 40f;
        public const float GroundY = ShellLayout.UnitGroundInset;

        public static int MapXToGridLeft(float mapCenterX, int gridWidth, float visualWidth)
        {
            var left = mapCenterX - visualWidth * 0.5f;
            return Mathf.RoundToInt(left / CellWidth);
        }

        public static float GridLeftToMapCenterX(int gridLeft, int gridWidth)
        {
            var left = gridLeft * CellWidth;
            return left + gridWidth * CellWidth * 0.5f;
        }

        public static int MaxGridLeft(int gridWidth, float mapWidth)
        {
            var maxCell = Mathf.FloorToInt(mapWidth / CellWidth) - gridWidth;
            return Mathf.Max(0, maxCell);
        }

        public static bool IsRangeInBounds(int gridLeft, int gridWidth, float mapWidth) =>
            gridLeft >= 0 && gridLeft + gridWidth <= Mathf.FloorToInt(mapWidth / CellWidth + 0.001f);

        public static bool RangesOverlap(int aLeft, int aWidth, int bLeft, int bWidth) =>
            aLeft < bLeft + bWidth && bLeft < aLeft + aWidth;

        public static Vector2 ClientToMapLocal(Vector2 client, RectTransform mapContent)
        {
            if (mapContent == null)
                return Vector2.zero;
            var screen = ShellUiUtil.ClientToUnityScreen(client);
            var cam = ShellUiUtil.GetUiCamera(mapContent);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(mapContent, screen, cam, out var local);
            return local;
        }

        public static int SnapClientToGridLeft(Vector2 client, RectTransform mapContent, int gridWidth, float mapWidth)
        {
            var local = ClientToMapLocal(client, mapContent);
            var centerGrid = Mathf.RoundToInt(local.x / CellWidth - gridWidth * 0.5f);
            return Mathf.Clamp(centerGrid, 0, MaxGridLeft(gridWidth, mapWidth));
        }
    }
}
