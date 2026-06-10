using TBH.CQ.Camp;
using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>玩法 Service 引导 + 启动读档。</summary>
    public static class CqGameplayBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            Ensure<GameStateService>();
            Ensure<BuildingService>();
            Ensure<HeroService>();
            Ensure<QuestService>();
            Ensure<MapService>();
            Ensure<InventoryService>();
            Ensure<SettingsService>();
            Ensure<CqBuildSession>();
            Ensure<CampPlacementService>();
        }

        static void Ensure<T>() where T : MonoBehaviour
        {
            if (Object.FindObjectOfType<T>() != null)
                return;
            var go = new GameObject(typeof(T).Name);
            Object.DontDestroyOnLoad(go);
            go.AddComponent<T>();
        }
    }
}
