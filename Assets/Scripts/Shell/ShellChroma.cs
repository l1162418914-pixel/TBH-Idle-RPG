using UnityEngine;

namespace TBH.CQ.Shell
{
    /// <summary>Shell 调试绿幕色（仅 Editor 预览）。桌面穿透禁止绘制。</summary>
    public static class ShellChroma
    {
        /// <summary>历史调试色 (0,1,0.35) — 勿在桌面模式使用。</summary>
        public static readonly Color DebugStrip = new(0f, 1f, 0.35f, 1f);

        /// <summary>Editor Play 兜底 IMGUI 色。</summary>
        public static readonly Color DebugStripImGui = new(0f, 1f, 0.3f, 1f);

        public static bool IsDebugStripColor(Color c) =>
            c.a > 0.01f && c.r < 0.08f && c.g > 0.88f && c.b < 0.55f;
    }
}
