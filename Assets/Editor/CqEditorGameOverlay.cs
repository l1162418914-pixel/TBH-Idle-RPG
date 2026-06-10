using TBH.CQ.Shell;
using UnityEditor;
using UnityEngine;

namespace TBH.CQ.Editor
{
    /// <summary>Edit 模式在 Game 视图顶部显示「请按 Play」提示。</summary>
    [InitializeOnLoad]
    static class CqEditorGameOverlay
    {
        static CqEditorGameOverlay()
        {
            EditorApplication.update += OnEditorUpdate;
        }

        static void OnEditorUpdate()
        {
            if (Application.isPlaying)
                return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            // 让 ExecuteAlways 的 Canvas 在 Edit 模式持续刷新
            var canvas = Object.FindObjectOfType<Canvas>();
            if (canvas != null && canvas.gameObject.name == "CQ_Canvas")
                canvas.enabled = true;
        }
    }

    /// <summary>Game 视图 Repaint 时绘制 Play 提示条（Scene 视图顶部）。</summary>
    [InitializeOnLoad]
    static class CqGameViewPlayHint
    {
        static CqGameViewPlayHint()
        {
            SceneView.duringSceneGui += DrawSceneHint;
        }

        static void DrawSceneHint(SceneView view)
        {
            if (Application.isPlaying)
                return;

            Handles.BeginGUI();
            var w = view.position.width;
            GUI.color = new Color(1f, 0.85f, 0f, 0.95f);
            GUI.DrawTexture(new Rect(0f, 0f, w, 36f), Texture2D.whiteTexture);
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.black }
            };
            GUI.Label(new Rect(0f, 0f, w, 36f), "UI 需要 Play ▶  —  点顶部中间 Play 按钮（变蓝）", style);
            Handles.EndGUI();
        }
    }
}
