using UnityEngine;

namespace TBH.CQ.Gameplay
{
    /// <summary>英雄配置占位。Create → TBH/CQ/Hero Def。</summary>
    [CreateAssetMenu(fileName = "HeroDef", menuName = "TBH/CQ/Hero Def")]
    public sealed class HeroDef : ScriptableObject
    {
        public string heroId;
        public string displayName;
        public int baseHp = 1000;
        public int baseAtk = 80;
    }
}
