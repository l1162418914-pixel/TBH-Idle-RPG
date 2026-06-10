using UnityEditor;
using UnityEngine;

namespace TBH.CQ.Editor
{
    public static class CqShellPlayerSettings
    {
        public static void Apply()
        {
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;

#if UNITY_2022_2_OR_NEWER
            // Flip Model 会阻止 Windows 透明窗合成
            PlayerSettings.useFlipModelSwapchain = false;
            PlayerSettings.preserveFramebufferAlpha = true;
#endif

            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.colorSpace = ColorSpace.Gamma;

            // 独立版写日志到 TBH_CQ_Data/output_log.txt，方便粘贴排查
            PlayerSettings.usePlayerLog = true;

            var standalone = BuildTargetGroup.Standalone;
            PlayerSettings.SetScriptingBackend(standalone, ScriptingImplementation.Mono2x);

            Debug.Log("[TBH] Player Settings applied.");
        }
    }
}
