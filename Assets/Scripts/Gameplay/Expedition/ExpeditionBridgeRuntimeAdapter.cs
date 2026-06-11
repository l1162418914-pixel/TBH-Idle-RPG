using TBH.CQ.Gameplay.CampTask;
using UnityEngine;

namespace TBH.CQ.Gameplay.Expedition
{
    /// <summary>左侧桥接数据 → 右侧远征运行参数映射层。</summary>
    public static class ExpeditionBridgeRuntimeAdapter
    {
        public static ExpeditionRunRuntimeProfile BuildProfile(LeftDomainStateBridgeService bridge)
        {
            if (bridge == null)
                return ExpeditionRunRuntimeProfile.Default;

            var pace = 1f;
            var reward = 1f;
            var encounterBonus = 0;

            if (bridge.TryReadInt(LeftDomainStateKeys.BuildingTotalLevels, out var totalLevels))
            {
                reward += Mathf.Clamp(totalLevels * 0.02f, 0f, 0.4f);
                pace += Mathf.Clamp(totalLevels * 0.01f, 0f, 0.2f);
            }

            if (bridge.TryReadInt(LeftDomainStateKeys.CampTaskPhase, out var phaseCode))
            {
                var phase = (CampTaskPhase)Mathf.Clamp(phaseCode, 0, (int)CampTaskPhase.AllDone);
                if (phase == CampTaskPhase.TaskRunning || phase == CampTaskPhase.ReadyToHarvest)
                    pace += 0.08f;
                else if (phase == CampTaskPhase.Rest || phase == CampTaskPhase.RestDone)
                    reward += 0.06f;
            }

            if (bridge.TryReadLong(LeftDomainStateKeys.Gold, out var gold))
            {
                if (gold < 2000)
                    reward += 0.08f;
                else if (gold > 20000)
                    encounterBonus += 1;
            }

            return new ExpeditionRunRuntimeProfile(
                paceMultiplier: pace,
                rewardMultiplier: reward,
                encounterCountBonus: encounterBonus);
        }
    }
}
