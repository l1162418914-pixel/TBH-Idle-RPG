using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>选图 / 出征入口。CQ Hud「地图」钮 → 营地聚焦或本 Service。</summary>
    public sealed class MapService : MonoBehaviour
    {
        public static MapService Instance { get; private set; }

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

        /// <summary>真实地图 UI 就绪时返回 true，CampHudMenuDispatch 将不再开占位面板。</summary>
        public bool TryOpenFromHud()
        {
            CqStandaloneDiag.Write("[MapService] TryOpenFromHud (stub → false)");
            return false;
        }

        [System.Obsolete("Use TryOpenFromHud via CampHudMenuDispatch")]
        public void OpenFromHud() => TryOpenFromHud();
    }
}
