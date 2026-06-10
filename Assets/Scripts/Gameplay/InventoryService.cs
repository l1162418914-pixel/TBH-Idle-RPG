using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>大营背包 / 安全箱。CQ Hud「背包」钮占位；塔科夫网格待 TBH 主玩法。</summary>
    public sealed class InventoryService : MonoBehaviour
    {
        public static InventoryService Instance { get; private set; }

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

        /// <summary>真实背包 UI 就绪时返回 true。</summary>
        public bool TryOpenFromHud()
        {
            CqStandaloneDiag.Write("[InventoryService] TryOpenFromHud (stub → false)");
            return false;
        }

        [System.Obsolete("Use TryOpenFromHud via CampHudMenuDispatch")]
        public void OpenFromHud() => TryOpenFromHud();
    }
}
