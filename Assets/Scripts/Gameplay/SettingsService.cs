using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>设置面板。CQ Hud「设置」钮占位。</summary>
    public sealed class SettingsService : MonoBehaviour
    {
        public static SettingsService Instance { get; private set; }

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

        /// <summary>真实设置 UI 就绪时返回 true。</summary>
        public bool TryOpenFromHud()
        {
            CqStandaloneDiag.Write("[SettingsService] TryOpenFromHud (stub → false)");
            return false;
        }

        [System.Obsolete("Use TryOpenFromHud via CampHudMenuDispatch")]
        public void OpenFromHud() => TryOpenFromHud();
    }
}
