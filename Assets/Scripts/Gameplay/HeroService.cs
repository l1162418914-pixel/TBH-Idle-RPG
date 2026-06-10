using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>英雄面板 / 战斗 tick。城镇闲逛由 CqHeroWander 负责（CqModules.HeroWander）；将来 BASE 态才开。</summary>
    public sealed class HeroService : MonoBehaviour
    {
        public static HeroService Instance { get; private set; }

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

        public void OnHeroPopupOpened(string heroId, string fallbackBody)
        {
            var stats = BuildStatsLine(heroId);
            CqPopupService.Instance?.SetBodyText($"{fallbackBody}\n\n{stats}");
            CqStandaloneDiag.Write($"[Hero] open {heroId}");
        }

        public void OnFooterAction(string heroId, int buttonIndex)
        {
            CqStandaloneDiag.Write($"[Hero] footer[{buttonIndex}] {heroId} (stub)");
            if (!CqModules.Heroes)
                return;
        }

        static string BuildStatsLine(string heroId)
        {
            return heroId switch
            {
                "archer" => "HP 900 | ATK 110 | 远程（占位）",
                "squire" => "HP 800 | ATK 60 | 随从（占位）",
                _ => "HP 1200 | ATK 85 | 近战（占位）"
            };
        }

        void Update()
        {
            if (!CqModules.Combat)
                return;
        }
    }
}
