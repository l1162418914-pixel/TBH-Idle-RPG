using UnityEngine;

namespace TBH.CQ.Shell
{
    /// <summary>屏幕 / RectTransform 坐标工具，供 Shell 与 Interaction 共用。</summary>
    public static class ShellUiUtil
    {
        public static RectInt UsableScreenRect()
        {
            var w = Display.main.systemWidth;
            var h = Display.main.systemHeight;
            return new RectInt(0, 0, w, h);
        }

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
                var clientY = Screen.height - sp.y;
                xMin = Mathf.Min(xMin, sp.x);
                xMax = Mathf.Max(xMax, sp.x);
                yMin = Mathf.Min(yMin, clientY);
                yMax = Mathf.Max(yMax, clientY);
            }
            var w = Mathf.CeilToInt(xMax - xMin);
            var h = Mathf.CeilToInt(yMax - yMin);
            return new RectInt(Mathf.FloorToInt(xMin), Mathf.FloorToInt(yMin), w, h);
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

        /// <summary>Unity ScreenPoint（Y 向上）→ Overlay 脚底坐标。</summary>
        public static Vector2 UnityScreenToOverlayFeet(Vector2 unityScreen) =>
            new Vector2(unityScreen.x, unityScreen.y - Screen.height);

        /// <summary>客户端坐标 → Unity ScreenPoint。</summary>
        public static Vector2 ClientToUnityScreen(Vector2 client) =>
            new Vector2(client.x, Screen.height - client.y);

        /// <summary>Overlay 脚底坐标 → Unity ScreenPoint。</summary>
        public static Vector2 OverlayFeetToUnityScreen(Vector2 overlayFeet) =>
            new Vector2(overlayFeet.x, Screen.height + overlayFeet.y);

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
