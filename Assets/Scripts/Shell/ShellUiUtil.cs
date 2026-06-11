using TBH.CQ.Platform;
using UnityEngine;

namespace TBH.CQ.Shell
{
    /// <summary>屏幕 / RectTransform 坐标工具，供 Shell 与 Interaction 共用。</summary>
    public static class ShellUiUtil
    {
        /// <summary>对标 Godot main.gd _screen_usable_rect — 不含任务栏。</summary>
        public static RectInt UsableScreenRect()
        {
            if (WinWorkArea.TryGetUsable(out var work))
                return work;

            var w = Display.main != null ? Display.main.systemWidth : Screen.width;
            var h = Display.main != null ? Display.main.systemHeight : Screen.height;
            return new RectInt(0, 0, w, h);
        }

        /// <summary>UI 矩形 → Win32 客户区像素（Y 向下，与 WinPassthrough 一致）。</summary>
        public static RectInt RectTransformToScreenRect(RectTransform rt)
        {
            if (rt == null)
                return default;

            var cam = GetUiCamera(rt);
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var xMin = float.MaxValue;
            var yMin = float.MaxValue;
            var xMax = float.MinValue;
            var yMax = float.MinValue;
            for (var i = 0; i < 4; i++)
            {
                var sp = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
                var client = WinClientArea.UnityScreenToClient(sp);
                xMin = Mathf.Min(xMin, client.x);
                xMax = Mathf.Max(xMax, client.x);
                yMin = Mathf.Min(yMin, client.y);
                yMax = Mathf.Max(yMax, client.y);
            }
            var w = Mathf.CeilToInt(xMax - xMin);
            var h = Mathf.CeilToInt(yMax - yMin);
            return new RectInt(Mathf.FloorToInt(xMin), Mathf.FloorToInt(yMin), w, h);
        }

        /// <summary>视口底部地面色带（与 MapPan 横拖区一致，优先取 Ground 子节点）。</summary>
        public static bool TryGetGroundBandClientRect(RectTransform segment, out RectInt ground)
        {
            ground = default;
            if (segment == null || !segment.gameObject.activeInHierarchy)
                return false;

            var groundRt = segment.Find("Ground") as RectTransform;
            if (groundRt == null)
                groundRt = segment.Find("ExpeditionGround") as RectTransform;

            if (groundRt != null && groundRt.gameObject.activeInHierarchy)
            {
                ground = RectTransformToScreenRect(groundRt);
                return ground.width > 0 && ground.height > 0;
            }

            var rect = RectTransformToScreenRect(segment);
            if (rect.width <= 0 || rect.height <= 0)
                return false;

            var bandH = Mathf.Min(Mathf.RoundToInt(ShellLayout.GroundHeight), rect.height);
            if (bandH <= 0)
                return false;

            ground = new RectInt(rect.x, rect.yMax - bandH, rect.width, bandH);
            return true;
        }

        public static bool ClientPointInRect(Vector2 client, RectInt rect) =>
            client.x >= rect.x && client.x < rect.xMax &&
            client.y >= rect.y && client.y < rect.yMax;

        /// <summary>MapPan 横拖区：segment 视口下方 <see cref="ShellLayout.PanZoneHeightRatio"/> 条带。</summary>
        public static bool TryGetPanZoneClientRect(RectTransform segment, out RectInt panZone)
        {
            panZone = default;
            if (segment == null || !segment.gameObject.activeInHierarchy)
                return false;

            var rect = RectTransformToScreenRect(segment);
            if (rect.width <= 0 || rect.height <= 0)
                return false;

            var panTop = rect.y + Mathf.RoundToInt(rect.height * (1f - ShellLayout.PanZoneHeightRatio));
            if (panTop >= rect.yMax)
                return false;

            panZone = new RectInt(rect.x, panTop, rect.width, rect.yMax - panTop);
            return panZone.width > 0 && panZone.height > 0;
        }

        public static Camera GetUiCamera(RectTransform rt)
        {
            if (rt == null)
                return null;
            var canvas = rt.GetComponentInParent<Canvas>();
            if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return null;
            return canvas.worldCamera;
        }

        /// <summary>Win32 客户端坐标（Y 向下）→ Overlay 脚底坐标（顶左锚点，Y≤0）。</summary>
        public static Vector2 ClientToOverlayFeet(Vector2 client) =>
            new Vector2(client.x, -client.y);

        public static Vector2 GetFeetUnityScreen(RectTransform rt)
        {
            var worldFeet = GetFeetWorldPosition(rt);
            var cam = GetUiCamera(rt);
            return RectTransformUtility.WorldToScreenPoint(cam, worldFeet);
        }

        /// <summary>Unity ScreenPoint（Y 向上）→ Overlay 脚底坐标。</summary>
        public static Vector2 UnityScreenToOverlayFeet(Vector2 unityScreen)
        {
            var client = WinClientArea.UnityScreenToClient(unityScreen);
            return new Vector2(client.x, -client.y);
        }

        /// <summary>客户端坐标 → Unity ScreenPoint。</summary>
        public static Vector2 ClientToUnityScreen(Vector2 client) =>
            WinClientArea.ClientToUnityScreen(client);

        /// <summary>Overlay 脚底坐标 → Unity ScreenPoint。</summary>
        public static Vector2 OverlayFeetToUnityScreen(Vector2 overlayFeet)
        {
            var client = new Vector2(overlayFeet.x, -overlayFeet.y);
            return WinClientArea.ClientToUnityScreen(client);
        }

        public static Vector3 GetFeetWorldPosition(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            return (corners[0] + corners[3]) * 0.5f;
        }

        /// <summary>客户端坐标（X 从左，Y 从上）→ Overlay 顶左锚点本地坐标。</summary>
        public static Vector2 ClientTopLeftToOverlayLocal(float clientX, float clientTopY) =>
            new Vector2(clientX, -clientTopY);
    }
}
