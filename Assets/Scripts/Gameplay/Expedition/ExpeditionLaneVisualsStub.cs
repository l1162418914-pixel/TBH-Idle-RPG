using UnityEngine;

namespace TBH.CQ.Gameplay.Expedition
{
    public sealed class ExpeditionLaneVisualsStub : IExpeditionLaneVisuals
    {
        public static readonly ExpeditionLaneVisualsStub Instance = new();

        ExpeditionLaneVisualsStub() { }

        public void Bind(RectTransform mapContent) { }

        public void Sync(in ExpeditionRunSnapshot snapshot, float scrollX) { }

        public void Clear() { }
    }
}
