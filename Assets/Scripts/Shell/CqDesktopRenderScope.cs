using TBH.CQ.Platform;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.Shell
{
    /// <summary>桌面模式：相机透明清屏；Canvas 保持 Overlay 以保证点击坐标正确。</summary>
    public sealed class CqDesktopRenderScope : MonoBehaviour
    {
        float _appliedFrac = -1f;
        bool _logged;

        public void Apply(float stripFraction, Canvas canvas)
        {
            if (!ShellPlatform.UseNativeDesktopShell)
                return;

            var frac = Mathf.Clamp(stripFraction, 0.05f, 1f);
            if (Mathf.Approximately(_appliedFrac, frac))
                return;

            _appliedFrac = frac;
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.rect = new Rect(0f, 0f, 1f, 1f);
            }

            if (canvas != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
            }

            if (!_logged)
            {
                _logged = true;
                CqStandaloneDiag.Write("[DesktopRender] overlay canvas, transparent clear");
            }
        }
    }
}
