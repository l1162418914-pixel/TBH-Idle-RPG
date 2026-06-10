namespace TBH.CQ.Shell
{
    /// <summary>与 Godot main.gd / cq_shell.gd 相同的几何常量。</summary>
    public static class ShellLayout
    {
        public const float StripRatio = 0.16f;
        public const float SkyRatio = 0.10f;
        public const float StripMinHeight = 160f;
        public const float HudWidth = 248f;
        public const float HudHeight = 108f;
        public const float QuestHudWidth = 220f;
        public const float QuestHudHeight = 52f;
        public const float QuestHudMargin = 12f;
        /// <summary>右下 HudDock / 功能面板与屏幕右缘间距。</summary>
        public const float RightHudMargin = 8f;
        public const float DragThreshold = 5f;
        public const float HitPad = 4f;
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
