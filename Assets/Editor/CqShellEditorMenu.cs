using System.IO;
using System.Linq;
using TBH.CQ.Shell;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TBH.CQ.Editor
{
    /// <summary>TBH 菜单一键工具。你只需 Play / Build。</summary>
    public static class CqShellEditorMenu
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string BuildExe = "Build/TBH_CQ.exe";

        /// <summary>唯一需要记的 Unity 菜单。</summary>
        [MenuItem("TBH/① 修复并看UI", false, 0)]
        public static void OneClickFixAndPlay()
        {
            RebuildMainSceneSilent();
            if (File.Exists(ScenePath))
                EditorSceneManager.OpenScene(ScenePath);
            EditorUtility.DisplayDialog(
                "TBH CQ",
                "场景已修好。\n\n现在点 Unity 窗口最上面中间的 ▶ Play（三角形）",
                "知道了");
        }

        [MenuItem("TBH/高级/Rebuild Main Scene", false, 100)]
        public static void RebuildMainScene()
        {
            if (!EditorUtility.DisplayDialog("TBH CQ",
                    "重建 Main 场景？\n\n只保留 Camera + EventSystem + CqBootstrap。\nUI 由代码在 Play 时生成。",
                    "重建", "取消"))
                return;

            CqShellProjectSetup.EnsureFolders();
            CqShellPlayerSettings.Apply();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.15f, 0.17f, 0.2f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            camGo.AddComponent<AudioListener>();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            var bootstrapGo = new GameObject("CqBootstrap");
            bootstrapGo.AddComponent<CqRuntimeSetup>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("TBH CQ", "Main 场景已重建。\n\n下一步：点 Play ▶", "OK");
        }

        [MenuItem("TBH/高级/Preview UI (Edit Mode)", false, 110)]
        public static void PreviewUiInEditMode()
        {
            CqShellProjectSetup.EnsureFolders();

            var canvas = CqUiBuilder.CreateFreshCanvas();
            CqUiBuilder.Build(canvas, editorPreview: true);
            EditorUtility.SetDirty(canvas.gameObject);
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            Debug.Log("[TBH] Edit-mode UI preview built. 看 Game 标签底部绿条；完整交互需 Play ▶。");
        }

        [MenuItem("TBH/高级/Setup Project", false, 120)]
        public static void SetupProject()
        {
            CqShellProjectSetup.EnsureFolders();
            CqShellPlayerSettings.Apply();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("TBH CQ",
                "目录 + Player Settings 已就绪。\n\n若场景乱了：TBH → Rebuild Main Scene",
                "OK");
        }

        [MenuItem("TBH/② 打包 Windows", false, 1)]
        public static void BuildWindows()
        {
            var ok = BuildWindowsInternal(showDialogs: true);
            if (!ok)
                Debug.LogError("[TBH] Build failed.");
        }

        /// <summary>供 BUILD.cmd -batchmode 调用。</summary>
        public static void BuildWindowsBatch()
        {
            var ok = BuildWindowsInternal(showDialogs: false);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool BuildWindowsInternal(bool showDialogs)
        {
            if (!File.Exists(ScenePath))
                RebuildMainSceneSilent();

            CqShellPlayerSettings.Apply();
            CqShellProjectSetup.EnsureFolders();

            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../", BuildExe));
            var dir = Path.GetDirectoryName(output);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var scenes = EditorBuildSettings.scenes.Select(s => s.path).ToArray();
            if (scenes.Length == 0 || string.IsNullOrEmpty(scenes[0]))
                scenes = new[] { ScenePath };

            var report = BuildPipeline.BuildPlayer(
                scenes,
                output,
                BuildTarget.StandaloneWindows64,
                BuildOptions.None);

            var succeeded = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;

            if (showDialogs)
            {
                if (succeeded)
                {
                    EditorUtility.DisplayDialog("TBH CQ",
                        $"打包成功：\n{output}\n\n双击 exe 测试桌面穿透。",
                        "OK");
                    EditorUtility.RevealInFinder(output);
                }
                else
                {
                    EditorUtility.DisplayDialog("TBH CQ",
                        $"打包失败，请看 Console。\n{report.summary.result}",
                        "OK");
                }
            }
            else
            {
                Debug.Log(succeeded
                    ? $"[TBH] Build OK: {output}"
                    : $"[TBH] Build FAILED: {report.summary.result}");
            }

            return succeeded;
        }

        [MenuItem("TBH/高级/Open README", false, 200)]
        public static void OpenReadme() => CqShellProjectSetup.OpenReadme();

        public static void RebuildMainSceneSilent()
        {
            CqShellProjectSetup.EnsureFolders();
            CqShellPlayerSettings.Apply();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.15f, 0.17f, 0.2f, 1f);
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            new GameObject("CqBootstrap").AddComponent<CqRuntimeSetup>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
