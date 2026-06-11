namespace TBH.CQ.Shell
{
    /// <summary>与 Godot main.gd / cq_shell.gd 相同的几何常量。</summary>
    public static class ShellLayout
    {
        public const float StripRatio = 0.16f;
        public const float SkyRatio = 0.10f;
        public const float StripMinHeight = 160f;
        public const float HudWidth = 248f;
        public const float HudHeight = 58f;
        public const float HudMenuIconSize = 34f;
        public const float HudMenuGap = 4f;
        public const float HudResBarHeight = 20f;
        public const float HudResIconSize = 14f;
        public const float QuestHudWidth = 220f;
        public const float QuestHudHeight = 48f;
        public const float QuestHudMargin = 10f;
        /// <summary>HudDock / 功能面板与屏幕右缘间距。</summary>
        public const float RightHudMargin = 4f;
        /// <summary>HudDock 底边在底栏（Sky+Stage）顶缘之上的间距。</summary>
        public const float HudAboveStripGap = 8f;
        /// <summary>音乐播放入口尺寸与 Hud 间距。</summary>
        public const float MusicChipWidth = 132f;
        public const float MusicChipHeight = 24f;
        public const float MusicAboveHudGap = 4f;
        /// <summary>CQ 天空带底色（Editor 与桌面 sky 带共用）。</summary>
        public static readonly UnityEngine.Color SkyBandColor = new(0.55f, 0.82f, 1f, 0.92f);
        /// <summary>CQ 城镇地面条色。</summary>
        public static readonly UnityEngine.Color GroundColor = new(0.42f, 0.34f, 0.28f, 1f);
        /// <summary>远征 MapSegment 地面条色（略深，与 Camp 区分）。</summary>
        public static readonly UnityEngine.Color ExpeditionGroundColor = new(0.32f, 0.28f, 0.22f, 1f);
        public const float GroundHeight = 52f;
        /// <summary>REEL-1a：CampSegment 内 Content 逻辑宽度（须大于常见视口宽，否则横拖范围为 0）。</summary>
        public const float CampContentWidth = 3200f;
        /// <summary>REEL-1a：MapSegment 内远征占位 Content 宽度。</summary>
        public const float MapSegmentContentWidth = 2400f;
        public const float DragThreshold = 5f;
        public const float HitPad = 4f;
        /// <summary>MapPan：视口下方该比例区域可横拖（与 MapPanController 一致）。</summary>
        public const float PanZoneHeightRatio = 0.55f;
        /// <summary>单位脚底在 MapContent 上的默认 Y（PinBottomLeft）。</summary>
        public const float UnitGroundInset = 28f;
    }

    public readonly struct ShellMetrics
    {
        public float WindowWidth { get; }
        public float WindowHeight { get; }
        public float StripHeight { get; }
        public float HeadroomHeight { get; }
        public float StripTopY { get; }
        public float SkyHeight { get; }
        public float HorizonY { get; }
        public float StageHeight { get; }
        public float StageTopY { get; }

        /// <summary>HudDock 锚点：底边在底栏顶缘之上（像素，自屏幕底向上）。</summary>
        public float HudDockBottom => StripHeight + ShellLayout.HudAboveStripGap;

        public ShellMetrics(float windowWidth, float windowHeight)
        {
            WindowWidth = windowWidth;
            WindowHeight = windowHeight;
            StripHeight = UnityEngine.Mathf.Clamp(
                UnityEngine.Mathf.Max(windowHeight * ShellLayout.StripRatio, ShellLayout.StripMinHeight),
                0f,
                windowHeight);
            StripTopY = windowHeight - StripHeight;
            HeadroomHeight = StripTopY;
            SkyHeight = StripHeight * ShellLayout.SkyRatio;
            HorizonY = StripTopY + SkyHeight;
            StageHeight = StripHeight - SkyHeight;
            StageTopY = HorizonY;
        }
    }
}
