using TBH.CQ.Camp;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Shell
{
    /// <summary>桌面穿透模式快捷键。</summary>
    public sealed class CqDesktopInput : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindObjectOfType<CqDesktopInput>() != null)
                return;
            var go = new GameObject(nameof(CqDesktopInput));
            DontDestroyOnLoad(go);
            go.AddComponent<CqDesktopInput>();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (CqPopupService.Instance != null && CqPopupService.Instance.TryCloseOnEsc())
                    return;
                if (CqQuestPanelStub.Instance != null && CqQuestPanelStub.Instance.TryCloseOnEsc())
                    return;
                if (CqSettingsPanel.Instance != null && CqSettingsPanel.Instance.TryCloseOnEsc())
                    return;
                if (CqHudPanelStub.Instance != null && CqHudPanelStub.Instance.TryCloseOnEsc())
                    return;
                if (CqBuildSession.Instance != null && CqBuildSession.Instance.TryCloseOnEsc())
                    return;
                if (ShellPlatform.UseNativeDesktopShell)
                    Application.Quit();
            }
        }
    }
}
