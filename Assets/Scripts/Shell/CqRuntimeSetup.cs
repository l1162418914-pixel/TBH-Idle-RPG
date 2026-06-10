using TBH.CQ.Interaction;
using TBH.CQ.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TBH.CQ.Shell
{
    /// <summary>Play 时自动搭建 UI。场景里只需 CqBootstrap + 本组件。</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class CqRuntimeSetup : MonoBehaviour
    {
        float _stripFrac = 0.16f;

        void Awake()
        {
            if (!Application.isPlaying)
                return;
            StartCoroutine(BuildRuntimeUiDeferred());
        }

        System.Collections.IEnumerator BuildRuntimeUiDeferred()
        {
            BuildRuntimeUi();
            yield return null;
            Canvas.ForceUpdateCanvases();

            var canvas = GameObject.Find("CQ_Canvas");
            var stage = canvas != null
                ? canvas.transform.Find("Shell/StageBand") as RectTransform
                : null;
            var stageH = stage != null ? stage.rect.height : 0f;
            CqStandaloneDiag.Write(
                $"[CqRuntimeSetup] desktop={ShellPlatform.UseNativeDesktopShell} screen={Screen.width}x{Screen.height}");
        }

        void BuildRuntimeUi()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            var canvas = CqUiBuilder.CreateFreshCanvas();
            CqUiBuilder.DisableOtherCanvases(canvas);
            var result = CqUiBuilder.Build(canvas);
            _stripFrac = result.StripFraction;

            AttachShellComponents(canvas, result);
            CqPopupService.Instance?.EnsureBuilt();
        }

        static void AttachShellComponents(Canvas canvas, CqUiBuilder.Result result)
        {
            var go = canvas.gameObject;
            if (go.GetComponent<ShellBootstrap>() == null)
            {
                var bootstrap = go.AddComponent<ShellBootstrap>();
                bootstrap.BindRuntime(
                    result.ShellRoot,
                    result.PassZone,
                    result.SkyBand,
                    result.StageBand,
                    result.MapLayer,
                    result.MapContent,
                    result.HudDock,
                    result.QuestHud);
            }

            if (ShellPlatform.UseNativeDesktopShell)
            {
                if (go.GetComponent<TransparentWindowController>() == null)
                    go.AddComponent<TransparentWindowController>();

                var scope = go.GetComponent<CqDesktopRenderScope>();
                if (scope == null)
                    scope = go.AddComponent<CqDesktopRenderScope>();
                scope.Apply(result.StripFraction, canvas);
            }
        }

        // IMGUI 兜底：仅 Editor Play 预览（打包后关闭，避免挡住透明穿透）
        void OnGUI()
        {
            if (!Application.isPlaying || ShellPlatform.UseNativeDesktopShell)
                return;

            var view = CqGameViewUtil.GetSize();
            var w = view.x;
            var h = view.y;
            if (h < 1f)
                return;

            var stripH = Mathf.Max(h * _stripFrac, 160f);
            var y = h - stripH;

            GUI.color = new Color(0f, 1f, 0.3f, 1f);
            GUI.DrawTexture(new Rect(0f, y, w, stripH), Texture2D.whiteTexture);

            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0f, y, w, 4f), Texture2D.whiteTexture);

            var tipStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Max(22, (int)(stripH * 0.2f)),
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.black }
            };
            GUI.Label(new Rect(0f, y + stripH * 0.12f, w, stripH * 0.45f), "★ 城镇底栏 ★", tipStyle);

            GUI.color = new Color(1f, 0.45f, 0f, 1f);
            GUI.DrawTexture(new Rect(80f, y + 30f, 80f, 90f), Texture2D.whiteTexture);

            GUI.color = new Color(0.1f, 0.5f, 1f, 1f);
            GUI.DrawTexture(new Rect(220f, y + 40f, 50f, 70f), Texture2D.whiteTexture);

            GUI.color = new Color(0.1f, 0.1f, 0.12f, 0.92f);
            GUI.DrawTexture(new Rect(w - 232f, 12f, 220f, 52f), Texture2D.whiteTexture);
            var questStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                normal = { textColor = Color.white }
            };
            GUI.Label(new Rect(w - 232f, 12f, 220f, 52f), "击败怪物 (254/500)", questStyle);
        }
    }
}
