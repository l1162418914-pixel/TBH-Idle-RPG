using UnityEngine;

namespace TBH.CQ.UI
{
    /// <summary>BGM 署名与来源（Idbony · 免费可商用）。</summary>
    public static class CqMusicCredits
    {
        public const string Author = "Idbony";
        public const string SourceBv = "BV1GtZYBxE8N";
        public const string SourceUrl = "https://www.bilibili.com/video/BV1GtZYBxE8N/";

        public static string AttributionLineZh =>
            $"BGM：{Author}（B站 {SourceBv}）";

        public static string AttributionLineEn =>
            $"Music by {Author}";

        public static string SettingsPanelBody =>
            "音量 · 占位\n" +
            "语言 · 占位\n" +
            "Esc 关闭面板\n" +
            "\n" +
            "—— 音乐致谢 ——\n" +
            $"{AttributionLineZh}\n" +
            $"{AttributionLineEn}\n" +
            $"来源：{SourceUrl}\n" +
            "许可：免费可商用（作者 Idbony）\n" +
            "\n" +
            "曲目（14 首）：\n" +
            "春日的最后一天 · 假日与烟火 · 难以言说的心绪\n" +
            "流星、一瞬、梦 · 晚霞的温柔 · 像素决战！\n" +
            "意料外的相遇 · 悠闲的午后 · 悠闲的周末\n" +
            "雨后和猫 · 愿望 · 愿望 夜晚\n" +
            "愿望 夜晚 约定 · 直到黎明之前";
    }

    /// <summary>Shell UI 资源入口；换皮见 Resources/UI/Shell/。</summary>
    public static class CqShellUiAssets
    {
        const string CustomWhiteSprite = "UI/Shell/white";
        const string CustomBodyFont = "UI/Shell/body_font";

        static Sprite _whiteSprite;
        static Font _bodyFont;

        public static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite != null)
                    return _whiteSprite;
                _whiteSprite = Resources.Load<Sprite>(CustomWhiteSprite)
                               ?? Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
                return _whiteSprite;
            }
        }

        public static Font BodyFont
        {
            get
            {
                if (_bodyFont != null)
                    return _bodyFont;
                _bodyFont = Resources.Load<Font>(CustomBodyFont)
                            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _bodyFont;
            }
        }

        public static void OverrideWhiteSprite(Sprite sprite) => _whiteSprite = sprite;
        public static void OverrideBodyFont(Font font) => _bodyFont = font;
    }

    /// <summary>Shell 底栏 / 面板共用色板。</summary>
    public static class CqShellUiTheme
    {
        public static readonly Color MenuBg = new(0.28f, 0.26f, 0.24f, 0.92f);
        public static readonly Color GoldTrim = new(0.85f, 0.72f, 0.28f, 1f);
        public static readonly Color CampAccent = new(0.38f, 0.72f, 0.52f, 1f);
        public static readonly Color MapAccent = new(0.38f, 0.62f, 0.88f, 1f);
        public static readonly Color BodyText = new(0.95f, 0.92f, 0.86f, 1f);
        public static readonly Color MutedText = new(0.78f, 0.82f, 0.86f, 1f);
        public static readonly Color ChipIdle = new(0.22f, 0.26f, 0.3f, 1f);
        public static readonly Color ChipSelected = new(0.32f, 0.52f, 0.42f, 1f);
        public static readonly Color ChipPrimary = new(0.28f, 0.55f, 0.38f, 1f);
        public static readonly Color PanelBg = new(0.09f, 0.11f, 0.14f, 0.98f);
        public static readonly Color PanelOutline = new(0.45f, 0.72f, 0.55f, 1f);
        public static readonly Color CloseDanger = new(0.75f, 0.28f, 0.28f, 1f);
    }
}
