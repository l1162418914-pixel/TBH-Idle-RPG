using UnityEngine;

namespace TBH.CQ.Gameplay.Expedition
{
    /// <summary>接战 UI 占位（前后排 / 弹道）。</summary>
    public interface ICombatView
    {
        void EnsureBuilt(RectTransform mapContent);
        void Show();
        void Hide();
        void PulseHit();
    }
}
