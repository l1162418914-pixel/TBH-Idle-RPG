using TBH.CQ.Shell;
using UnityEditor;
using UnityEngine;

namespace TBH.CQ.Editor
{
    /// <summary>打开 Main 场景时提醒用户按 Play。</summary>
    [InitializeOnLoad]
    static class CqPlayReminder
    {
        const string SessionKey = "TBH_CQ_PlayReminder_v2";

        static CqPlayReminder()
        {
            EditorApplication.delayCall += TryShowReminder;
        }

        static void TryShowReminder()
        {
            if (SessionState.GetBool(SessionKey, false))
                return;
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Main.unity"))
                return;

            SessionState.SetBool(SessionKey, true);
            EditorUtility.DisplayDialog(
                "TBH CQ — 怎么看 UI？",
                "1. 点 Unity 顶部中间的 ▶ Play（按钮变蓝）\n\n" +
                "2. 看 Game 标签（不是 Scene）\n\n" +
                "3. 屏幕最底下会出现亮绿色「★ 城镇底栏 ★」\n\n" +
                "不 Play = 看不到 UI，这是正常的。",
                "明白了");
        }
    }
}
