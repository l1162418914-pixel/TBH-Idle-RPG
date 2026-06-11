using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.Shell
{
    /// <summary>桌面穿透：去掉 Shell 调试底色，空地区域透出壁纸（对标 Godot Control 无 ColorRect）。</summary>
    public static class CqDesktopShellVisuals
    {
        static bool _logged;

        public static void Apply(
            RectTransform shellRoot,
            RectTransform passZone,
            RectTransform skyBand,
            RectTransform stageBand,
            RectTransform mapLayer)
        {
            if (!ShellPlatform.UseNativeDesktopShell)
                return;

            StripBackdrop(passZone);
            StripBackdrop(skyBand);
            StripBackdrop(stageBand);
            StripBackdrop(mapLayer);

            if (shellRoot != null)
                StripDebugStripImages(shellRoot);

            if (stageBand != null)
            {
                var label = stageBand.Find("Label");
                if (label != null)
                    label.gameObject.SetActive(false);
            }

            if (!_logged)
            {
                _logged = true;
                var hadStageImg = stageBand != null && stageBand.GetComponent<Image>() != null;
                CqStandaloneDiag.Write(
                    $"[DesktopShellVisuals] backdrops cleared stageImage={hadStageImg}");
            }
        }

        static void StripDebugStripImages(RectTransform root)
        {
            var images = root.GetComponentsInChildren<Image>(true);
            for (var i = 0; i < images.Length; i++)
            {
                var img = images[i];
                if (img == null || !ShellChroma.IsDebugStripColor(img.color))
                    continue;

                img.color = new Color(0f, 0f, 0f, 0f);
                img.raycastTarget = false;
                if (Application.isPlaying)
                    Object.Destroy(img);
                else
                    Object.DestroyImmediate(img);
            }
        }

        /// <summary>去掉节点 Image 底色（桌面穿透）。</summary>
        public static void StripBackdrop(RectTransform rt)
        {
            if (rt == null)
                return;

            var img = rt.GetComponent<Image>();
            if (img == null)
                return;

            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = false;

            if (Application.isPlaying)
                Object.Destroy(img);
            else
                Object.DestroyImmediate(img);
        }
    }
}
