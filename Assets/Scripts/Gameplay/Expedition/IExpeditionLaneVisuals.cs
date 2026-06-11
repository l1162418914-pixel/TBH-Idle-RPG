using UnityEngine;

namespace TBH.CQ.Gameplay.Expedition
{
    /// <summary>R 远征带美术：路径装饰、遭遇点、行军/回撤动效（不接战斗逻辑）。</summary>
    public interface IExpeditionLaneVisuals
    {
        void Bind(RectTransform mapContent);
        void Sync(in ExpeditionRunSnapshot snapshot, float scrollX);
        void Clear();
    }
}
