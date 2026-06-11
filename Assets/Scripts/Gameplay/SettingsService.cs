using TBH.CQ.Presentation;
using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>设置面板。CQ Hud「设置」钮占位。</summary>
    public sealed class SettingsService : MonoBehaviour
    {
        public static SettingsService Instance { get; private set; }

        /// <summary>Auto=按 Camp/Map 点击；PreferCamp/PreferMap 锁定比例倾向（预留）。</summary>
        public AudioAttentionPreference AudioAttentionPreference { get; set; } = AudioAttentionPreference.Auto;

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

        /// <summary>打开设置与致谢面板。</summary>
        public bool TryOpenFromHud()
        {
            if (CqHudDockMenu.Instance != null &&
                CqHudDockMenu.Instance.TryGetMenuButtonClientRect(CqHudMenuId.Settings, out var settingsBtnRect))
                CqSettingsPanel.EnsureInstance().OpenAtClientRect(settingsBtnRect);
            else
                CqSettingsPanel.EnsureInstance().Open();
            CqStandaloneDiag.Write("[SettingsService] open settings+credits");
            return true;
        }

        [System.Obsolete("Use TryOpenFromHud via CampHudMenuDispatch")]
        public void OpenFromHud() => TryOpenFromHud();
    }
}
