using TBH.CQ.Camp;
using TBH.CQ.Gameplay.Idle;
using TBH.CQ.Gameplay.CampTask;
using TBH.CQ.Presentation;
using TBH.CQ.Presentation.Camp;
using TBH.CQ.Presentation.Notification;
using TBH.CQ.UI;
using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>Gameplay 引导 + 启动读档。</summary>
    public static class CqGameplayBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            Ensure<Save.GameSaveService>();
            Ensure<GameStateService>();
            Ensure<BuildingService>();
            Ensure<HeroService>();
            Ensure<QuestService>();
            Ensure<MapService>();
            Ensure<InventoryService>();
            Ensure<SettingsService>();
            Ensure<CqBuildSession>();
            Ensure<CampPlacementService>();
            Ensure<StageBandPresentationService>();
            Ensure<CampAmbienceService>();
            Ensure<NotificationService>();
            Ensure<IdleChainService>();
            Ensure<CampTaskSessionService>();
            Ensure<CqCampTaskActivityView>();
            Ensure<DailyCheckinService>();
            Ensure<LeftDomainStateBridgeService>();
            Ensure<ExpeditionService>();
            if (CqModules.MusicPlayerUi)
                CqMusicPlayerDock.EnsureInstance();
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
