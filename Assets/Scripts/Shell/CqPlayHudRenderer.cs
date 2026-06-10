using UnityEngine;

namespace TBH.CQ.Shell
{
    /// <summary>Editor Play 兜底 HUD，保证 Game 视图一定能看到底栏。</summary>
    public sealed class CqPlayHudRenderer : MonoBehaviour
    {
        const float StripFrac = 0.16f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (ShellPlatform.UseNativeDesktopShell)
                return;
            var go = new GameObject(nameof(CqPlayHudRenderer));
            DontDestroyOnLoad(go);
            go.AddComponent<CqPlayHudRenderer>();
        }

        void OnGUI()
        {
            if (!Application.isPlaying || ShellPlatform.UseNativeDesktopShell)
                return;

            var w = Screen.width;
            var h = Screen.height;
            if (h < 64f)
                return;

            var stripH = Mathf.Max(h * StripFrac, 160f);
            var y = h - stripH;

            GUI.color = new Color(0f, 1f, 0.35f, 1f);
            GUI.DrawTexture(new Rect(0f, y, w, stripH), Texture2D.whiteTexture);

            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0f, y, w, 4f), Texture2D.whiteTexture);

            var tip = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Max(24, (int)(stripH * 0.22f)),
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.black }
            };
            GUI.Label(new Rect(0f, y + stripH * 0.1f, w, stripH * 0.5f), "★ 城镇底栏 ★", tip);

            GUI.color = new Color(1f, 0.45f, 0f, 1f);
            GUI.DrawTexture(new Rect(80f, y + 28f, 80f, 90f), Texture2D.whiteTexture);
            GUI.color = new Color(0.1f, 0.5f, 1f, 1f);
            GUI.DrawTexture(new Rect(220f, y + 38f, 50f, 70f), Texture2D.whiteTexture);

            var banner = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperCenter,
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.yellow }
            };
            GUI.Label(new Rect(0f, 8f, w, 28f), "Play 正常 — 底栏在最下方", banner);
        }
    }
}
