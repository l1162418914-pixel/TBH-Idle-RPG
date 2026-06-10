#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace TBH.CQ.Editor
{
    /// <summary>进入 Play 前确保 Canvas 缩放有效，避免 UI 不可见。</summary>
    [InitializeOnLoad]
    static class ShellPlayFix
    {
        static ShellPlayFix()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                var stale = GameObject.Find("CQ_Canvas");
                if (stale != null)
                    Object.DestroyImmediate(stale);
            }

            if (state != PlayModeStateChange.ExitingEditMode)
                return;

            foreach (var canvas in Object.FindObjectsOfType<Canvas>())
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    continue;
                var rt = canvas.GetComponent<RectTransform>();
                if (rt != null && rt.localScale.sqrMagnitude < 0.001f)
                    rt.localScale = Vector3.one;
            }
        }
    }
}
#endif
