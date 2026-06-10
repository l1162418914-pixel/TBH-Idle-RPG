using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>任务 / 成就。基础版弹出占位面板并读 GameState 进度。</summary>
    public sealed class QuestService : MonoBehaviour
    {
        public static QuestService Instance { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void OpenPanel()
        {
            CqStandaloneDiag.Write("[QuestService] OpenPanel");

            if (CqModules.Quests)
                return;

            var panel = CqQuestPanelStub.EnsureInstance();
            panel.SetBodyText(GameStateService.Instance?.FormatQuestPanelBody());
            panel.Toggle();
        }
    }
}
