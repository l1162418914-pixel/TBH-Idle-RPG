using System;
using UnityEngine;

namespace TBH.CQ.Presentation
{
    /// <summary>
    /// 底栏表现总线：点击 Camp/Map → 比例 7:3、Lofi vs 接战演出、音频打扰档。
    /// REEL-1a 布局与 AudioSource 实现后订阅 <see cref="Changed"/>。
    /// </summary>
    public interface IStageBandPresentation
    {
        StageBandFocus Focus { get; }
        StageBandClickZone LastClickZone { get; }
        /// <summary>当前 Camp 占 StageBand 宽度（0～1），将来 lerp 驱动 anchor。</summary>
        float CampShare { get; }
        float TargetCampShare { get; }
        AudioIntrusionProfile IntrusionProfile { get; }
        StageBandPresentationSnapshot Snapshot { get; }

        event Action<StageBandPresentationSnapshot> Changed;

        void NotifyClick(StageBandClickZone zone);
        void NotifyClickAtScreen(Vector2 screenPos);
    }
}
