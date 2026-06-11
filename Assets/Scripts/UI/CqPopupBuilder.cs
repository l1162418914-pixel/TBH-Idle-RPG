using TBH.CQ.Interaction;
using TBH.CQ.Platform;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>代码生成 CQ 弹窗 UI。</summary>
    public static class CqPopupBuilder
    {
        const float Margin = 16f;
        const float AnchorGap = 10f;

        static Sprite _white;

        public sealed class Built
        {
            public RectTransform Root;
            public RectTransform Panel;
            public Text TitleLabel;
            public Text BodyLabel;
            public Button CloseButton;
            public CqPopupDragHandle DragHandle;
            public ShellForceInteractive TitleBarMarker;
            public RectTransform SlotGrid;
            public Image[] SlotCells;
            public RectTransform FooterRoot;
            public Button[] FooterButtons;
        }

        public static Built Build(Transform parent, Canvas canvas)
        {
            EnsureWhiteSprite();

            var rootGo = new GameObject("CqPopup", typeof(RectTransform));
            rootGo.transform.SetParent(parent, false);
            var root = rootGo.GetComponent<RectTransform>();
            StretchFill(root);

            var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelGo.transform.SetParent(root, false);
            var panel = panelGo.GetComponent<RectTransform>();
            panel.anchorMin = panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 1f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(380f, 300f);

            var panelImg = panelGo.GetComponent<Image>();
            panelImg.sprite = _white;
            panelImg.type = Image.Type.Sliced;
            panelImg.color = new Color(0.12f, 0.12f, 0.15f, 0.98f);
            panelGo.AddComponent<ShellForceInteractive>();

            var outline = panelGo.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.85f, 0.2f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);

            var titleBarGo = new GameObject("TitleBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            titleBarGo.transform.SetParent(panel, false);
            var titleBar = titleBarGo.GetComponent<RectTransform>();
            titleBar.anchorMin = new Vector2(0f, 1f);
            titleBar.anchorMax = new Vector2(1f, 1f);
            titleBar.pivot = new Vector2(0.5f, 1f);
            titleBar.anchoredPosition = Vector2.zero;
            titleBar.sizeDelta = new Vector2(0f, 36f);

            var titleBarImg = titleBarGo.GetComponent<Image>();
            titleBarImg.sprite = _white;
            titleBarImg.color = new Color(0.16f, 0.16f, 0.2f, 1f);

            var titleBarMarker = titleBarGo.AddComponent<ShellForceInteractive>();
            var dragHandle = titleBarGo.AddComponent<CqPopupDragHandle>();
            dragHandle.Bind(panel, titleBar, canvas);

            var titleTextGo = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            titleTextGo.transform.SetParent(titleBar, false);
            var titleRt = titleTextGo.GetComponent<RectTransform>();
            titleRt.anchorMin = Vector2.zero;
            titleRt.anchorMax = Vector2.one;
            titleRt.offsetMin = new Vector2(12f, 0f);
            titleRt.offsetMax = new Vector2(-40f, 0f);
            var titleLabel = titleTextGo.GetComponent<Text>();
            titleLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleLabel.fontSize = 16;
            titleLabel.fontStyle = FontStyle.Bold;
            titleLabel.alignment = TextAnchor.MiddleLeft;
            titleLabel.color = Color.white;
            titleLabel.raycastTarget = false;

            var closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(titleBar, false);
            var closeRt = closeGo.GetComponent<RectTransform>();
            closeRt.anchorMin = closeRt.anchorMax = new Vector2(1f, 0.5f);
            closeRt.pivot = new Vector2(1f, 0.5f);
            closeRt.anchoredPosition = new Vector2(-8f, 0f);
            closeRt.sizeDelta = new Vector2(28f, 28f);
            closeGo.GetComponent<Image>().sprite = _white;
            closeGo.GetComponent<Image>().color = new Color(0.85f, 0.25f, 0.25f, 1f);
            var closeBtn = closeGo.GetComponent<Button>();

            var closeLabelGo = new GameObject("X", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            closeLabelGo.transform.SetParent(closeGo.transform, false);
            var closeLabelRt = closeLabelGo.GetComponent<RectTransform>();
            StretchFill(closeLabelRt);
            var closeLabel = closeLabelGo.GetComponent<Text>();
            closeLabel.text = "×";
            closeLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            closeLabel.fontSize = 22;
            closeLabel.alignment = TextAnchor.MiddleCenter;
            closeLabel.color = Color.white;
            closeLabel.raycastTarget = false;

            var bodyGo = new GameObject("Body", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            bodyGo.transform.SetParent(panel, false);
            var bodyRt = bodyGo.GetComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(14f, 14f);
            bodyRt.offsetMax = new Vector2(-14f, -42f);
            var bodyLabel = bodyGo.GetComponent<Text>();
            bodyLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bodyLabel.fontSize = 14;
            bodyLabel.alignment = TextAnchor.UpperLeft;
            bodyLabel.color = new Color(0.88f, 0.88f, 0.9f, 1f);
            bodyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyLabel.verticalOverflow = VerticalWrapMode.Overflow;
            bodyLabel.raycastTarget = true;

            var slotGrid = BuildSlotGrid(panel);
            var footerRoot = BuildFooter(panel, out var footerButtons);

            rootGo.SetActive(false);

            return new Built
            {
                Root = root,
                Panel = panel,
                TitleLabel = titleLabel,
                BodyLabel = bodyLabel,
                CloseButton = closeBtn,
                DragHandle = dragHandle,
                TitleBarMarker = titleBarMarker,
                SlotGrid = slotGrid,
                SlotCells = slotGrid.GetComponentsInChildren<Image>(true),
                FooterRoot = footerRoot,
                FooterButtons = footerButtons
            };
        }

        public static void ApplyStyle(Built ui, CqPopupStyle style)
        {
            if (ui == null)
                return;

            var isBuilding = style == CqPopupStyle.LargeLeft;
            if (ui.SlotGrid != null)
                ui.SlotGrid.gameObject.SetActive(isBuilding);
            if (ui.FooterRoot != null)
                ui.FooterRoot.gameObject.SetActive(true);

            if (ui.BodyLabel != null)
            {
                var bodyRt = ui.BodyLabel.rectTransform;
            if (isBuilding)
            {
                if (ui.FooterRoot != null)
                    ui.FooterRoot.gameObject.SetActive(true);
                ConfigureBuildingFooter(ui);
                bodyRt.offsetMin = new Vector2(14f, 58f);
                bodyRt.offsetMax = new Vector2(-14f, -158f);
            }
            else
            {
                if (ui.FooterRoot != null)
                    ui.FooterRoot.gameObject.SetActive(true);
                ConfigureHeroFooter(ui);
                bodyRt.offsetMin = new Vector2(14f, 58f);
                bodyRt.offsetMax = new Vector2(-14f, -42f);
            }
        }

        static void ConfigureBuildingFooter(Built ui)
        {
            if (ui.FooterButtons == null || ui.FooterButtons.Length == 0)
                return;
            SetFooterButton(ui.FooterButtons[0], "升级", true);
            if (ui.FooterButtons.Length > 1)
                ui.FooterButtons[1].gameObject.SetActive(false);
        }

        static void ConfigureHeroFooter(Built ui)
        {
            if (ui.FooterButtons == null)
                return;
            if (ui.FooterButtons.Length > 0)
                SetFooterButton(ui.FooterButtons[0], "详情", true);
            if (ui.FooterButtons.Length > 1)
                SetFooterButton(ui.FooterButtons[1], "操作", true);
        }

        static void SetFooterButton(Button btn, string label, bool visible)
        {
            if (btn == null)
                return;
            btn.gameObject.SetActive(visible);
            var text = btn.GetComponentInChildren<Text>();
            if (text != null)
                text.text = label;
        }
        }

        static RectTransform BuildSlotGrid(RectTransform panel)
        {
            var gridGo = new GameObject("SlotGrid", typeof(RectTransform));
            gridGo.transform.SetParent(panel, false);
            var grid = gridGo.GetComponent<RectTransform>();
            grid.anchorMin = new Vector2(0f, 0f);
            grid.anchorMax = new Vector2(1f, 0f);
            grid.pivot = new Vector2(0.5f, 0f);
            grid.anchoredPosition = new Vector2(0f, 14f);
            grid.sizeDelta = new Vector2(-28f, 112f);

            const int cols = 2;
            const int rows = 2;
            const float gap = 8f;
            const float gridWidth = 352f;
            var cellW = (gridWidth - gap * (cols - 1)) / cols;
            var cellH = (grid.sizeDelta.y - gap * (rows - 1)) / rows;

            for (var row = 0; row < rows; row++)
            {
                for (var col = 0; col < cols; col++)
                {
                    var slotGo = new GameObject($"Slot_{row}_{col}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    slotGo.transform.SetParent(grid, false);
                    var slotRt = slotGo.GetComponent<RectTransform>();
                    slotRt.anchorMin = slotRt.anchorMax = new Vector2(0f, 0f);
                    slotRt.pivot = new Vector2(0f, 0f);
                    slotRt.sizeDelta = new Vector2(cellW, cellH);
                    slotRt.anchoredPosition = new Vector2(col * (cellW + gap), row * (cellH + gap));

                    var slotImg = slotGo.GetComponent<Image>();
                    slotImg.sprite = _white;
                    slotImg.color = new Color(0.2f, 0.2f, 0.24f, 1f);

                    var labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                    labelGo.transform.SetParent(slotGo.transform, false);
                    StretchFill(labelGo.GetComponent<RectTransform>());
                    var label = labelGo.GetComponent<Text>();
                    label.text = "槽位";
                    label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    label.fontSize = 12;
                    label.alignment = TextAnchor.MiddleCenter;
                    label.color = new Color(0.55f, 0.55f, 0.6f, 1f);
                    label.raycastTarget = false;
                }
            }

            return grid;
        }

        static RectTransform BuildFooter(RectTransform panel, out Button[] buttons)
        {
            var footerGo = new GameObject("Footer", typeof(RectTransform));
            footerGo.transform.SetParent(panel, false);
            var footer = footerGo.GetComponent<RectTransform>();
            footer.anchorMin = new Vector2(0f, 0f);
            footer.anchorMax = new Vector2(1f, 0f);
            footer.pivot = new Vector2(0.5f, 0f);
            footer.anchoredPosition = new Vector2(0f, 12f);
            footer.sizeDelta = new Vector2(-28f, 36f);

            var labels = new[] { "详情", "操作" };
            buttons = new Button[labels.Length];
            const float gap = 10f;
            const float footerWidth = 252f;
            var btnW = (footerWidth - gap * (labels.Length - 1)) / labels.Length;

            for (var i = 0; i < labels.Length; i++)
            {
                var btnGo = new GameObject(labels[i], typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(footer, false);
                var btnRt = btnGo.GetComponent<RectTransform>();
                btnRt.anchorMin = btnRt.anchorMax = new Vector2(0f, 0f);
                btnRt.pivot = new Vector2(0f, 0f);
                btnRt.sizeDelta = new Vector2(btnW, footer.sizeDelta.y);
                btnRt.anchoredPosition = new Vector2(i * (btnW + gap), 0f);

                var btnImg = btnGo.GetComponent<Image>();
                btnImg.sprite = _white;
                btnImg.color = new Color(0.28f, 0.32f, 0.38f, 1f);
                buttons[i] = btnGo.GetComponent<Button>();

                var textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                textGo.transform.SetParent(btnGo.transform, false);
                StretchFill(textGo.GetComponent<RectTransform>());
                var text = textGo.GetComponent<Text>();
                text.text = labels[i];
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = 13;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = Color.white;
                text.raycastTarget = false;
            }

            return footer;
        }

        public static void LayoutAtAnchor(Built ui, Canvas canvas, RectTransform anchor, CqPopupStyle style)
        {
            if (ui?.Panel == null || canvas == null || anchor == null)
                return;

            var anchorRect = ShellUiUtil.RectTransformToScreenRect(anchor);
            LayoutAtAnchorRect(ui, anchorRect, style);
        }

        public static void LayoutAtAnchorRect(Built ui, RectInt anchorRect, CqPopupStyle style)
        {
            if (ui?.Panel == null || anchorRect.width <= 0 || anchorRect.height <= 0)
                return;

            var anchorTopY = anchorRect.y;
            var popSize = GetPopupSize(style, anchorTopY);
            var bounds = GetPopupBounds();
            popSize = ClampPopupSizeToBounds(popSize, bounds);
            ui.Panel.sizeDelta = popSize;
            ui.Panel.anchorMin = ui.Panel.anchorMax = new Vector2(0f, 1f);
            ui.Panel.pivot = new Vector2(0f, 1f);

            var x = ResolvePopupX(anchorRect, style, popSize.x, bounds);
            var y = ResolvePopupY(anchorRect, popSize.y, bounds);
            ui.Panel.anchoredPosition = ShellUiUtil.ClientTopLeftToOverlayLocal(x, y);
        }

        /// <summary>
        /// 英雄之城式 clamp：可见区 = 底栏（含天空带）；不进入条外桌面穿透区。
        /// anchorTopClientY &gt; 0 → 跟随锚点；&lt;= 0 → 条内拖拽。
        /// </summary>
        public static Vector2 ClampPopupTopLeftClient(
            float clientX, float clientTopY, Vector2 popSize, float anchorTopClientY = -1f)
        {
            var vpW = Screen.width;
            var x = Mathf.Clamp(clientX, Margin, Mathf.Max(vpW - popSize.x - Margin, Margin));

            var yMin = GetVisibleTopMinClientY();
            float yMax;
            if (anchorTopClientY > 0f)
            {
                yMax = anchorTopClientY - AnchorGap - popSize.y;
                yMax = Mathf.Max(yMax, yMin);
            }
            else
                yMax = Mathf.Max(Screen.height - popSize.y - Margin, yMin);

            var y = Mathf.Clamp(clientTopY, yMin, yMax);
            return ShellUiUtil.ClientTopLeftToOverlayLocal(x, y);
        }

        static float GetStripTopClientY()
        {
            var sb = ShellBootstrap.Instance;
            if (sb != null && sb.Metrics.WindowHeight > 0f)
                return sb.Metrics.StripTopY;
            return Screen.height * (1f - ShellLayout.StripRatio);
        }

        /// <summary>弹窗顶边允许的最小 client Y（条顶 + 边距，或窗口顶 + 边距）。</summary>
        static float GetVisibleTopMinClientY() =>
            ShellPlatform.UseNativeDesktopShell
                ? GetStripTopClientY() + Margin
                : Margin;

        public static float VisibleTopMinClientY() => GetVisibleTopMinClientY();

        static Rect GetPopupBounds()
        {
            var left = Margin;
            var top = GetVisibleTopMinClientY();
            var width = Mathf.Max(Screen.width - Margin * 2f, 120f);
            var height = Mathf.Max(Screen.height - top - Margin, 96f);
            return new Rect(left, top, width, height);
        }

        static Vector2 ClampPopupSizeToBounds(Vector2 preferredSize, Rect bounds)
        {
            var clampedW = Mathf.Clamp(preferredSize.x, 120f, bounds.width);
            var clampedH = Mathf.Clamp(preferredSize.y, 96f, bounds.height);
            return new Vector2(clampedW, clampedH);
        }

        static float ResolvePopupX(RectInt anchorRect, CqPopupStyle style, float popupWidth, Rect bounds)
        {
            var leftCandidate = anchorRect.x - AnchorGap - popupWidth;
            var rightCandidate = anchorRect.xMax + AnchorGap;
            var centerCandidate = anchorRect.x + (anchorRect.width - popupWidth) * 0.5f;

            if (style == CqPopupStyle.SmallRight)
            {
                if (CanFitX(rightCandidate, popupWidth, bounds))
                    return rightCandidate;
                if (CanFitX(leftCandidate, popupWidth, bounds))
                    return leftCandidate;
            }
            else
            {
                if (CanFitX(leftCandidate, popupWidth, bounds))
                    return leftCandidate;
                if (CanFitX(rightCandidate, popupWidth, bounds))
                    return rightCandidate;
            }

            return Mathf.Clamp(centerCandidate, bounds.xMin, bounds.xMax - popupWidth);
        }

        static float ResolvePopupY(RectInt anchorRect, float popupHeight, Rect bounds)
        {
            var aboveCandidate = anchorRect.y - AnchorGap - popupHeight;
            var belowCandidate = anchorRect.yMax + AnchorGap;

            if (CanFitY(aboveCandidate, popupHeight, bounds))
                return aboveCandidate;
            if (CanFitY(belowCandidate, popupHeight, bounds))
                return belowCandidate;

            var centerCandidate = anchorRect.y + (anchorRect.height - popupHeight) * 0.5f;
            return Mathf.Clamp(centerCandidate, bounds.yMin, bounds.yMax - popupHeight);
        }

        static bool CanFitX(float x, float width, Rect bounds) =>
            x >= bounds.xMin && x + width <= bounds.xMax;

        static bool CanFitY(float y, float height, Rect bounds) =>
            y >= bounds.yMin && y + height <= bounds.yMax;

        static Vector2 GetPopupSize(CqPopupStyle style, float anchorTopClientY)
        {
            var size = style == CqPopupStyle.SmallRight
                ? new Vector2(280f, 168f)
                : new Vector2(380f, 300f);

            if (anchorTopClientY > 0f)
            {
                var maxH = anchorTopClientY - GetVisibleTopMinClientY() - AnchorGap;
                if (maxH > 56f)
                    size.y = Mathf.Min(size.y, maxH);
            }
            return size;
        }

        static void StretchFill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void EnsureWhiteSprite()
        {
            if (_white != null)
                return;
            _white = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
            if (_white == null)
            {
                var tex = Texture2D.whiteTexture;
                _white = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
        }
    }
}
