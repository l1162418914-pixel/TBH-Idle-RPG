using System.Collections.Generic;
using TBH.CQ.Camp;
using TBH.CQ.Gameplay;
using TBH.CQ.Presentation;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>HudDock：左营（建/专）与右图（图/包/设/战）分列；贴左营藏右栏，贴右图藏左栏。</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class CqHudDockMenu : MonoBehaviour
    {
        sealed class MenuButton
        {
            public CqHudMenuId Id;
            public RectTransform Rect;
        }

        public static CqHudDockMenu Instance { get; private set; }

        static readonly Color MenuBg = new(0.28f, 0.26f, 0.24f, 0.92f);
        static readonly Color GoldTrim = new(0.85f, 0.72f, 0.28f, 1f);
        const float RowGap = 4f;

        readonly List<MenuButton> _campButtons = new();
        readonly List<MenuButton> _mapButtons = new();
        RectTransform _rt;
        RectTransform _campSide;
        RectTransform _mapSide;
        bool _presentationHooked;

        public RectTransform CampSide => _campSide;
        public RectTransform MapSide => _mapSide;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            _rt = GetComponent<RectTransform>();
            BuildLayout();
        }

        void Start()
        {
            TryHookPresentation();
            if (ShellBootstrap.Instance != null)
                ApplyShellLayout(ShellBootstrap.Instance.Metrics);
        }

        void OnDestroy()
        {
            if (StageBandPresentationService.Instance != null)
                StageBandPresentationService.Instance.Changed -= OnPresentationChanged;
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            if (!_presentationHooked)
                TryHookPresentation();
        }

        void TryHookPresentation()
        {
            if (!CqModules.StageBandPresentation)
            {
                ApplySideVisibility(StageBandFocus.Neutral);
                return;
            }

            var svc = StageBandPresentationService.Instance;
            if (svc == null)
                return;

            svc.Changed -= OnPresentationChanged;
            svc.Changed += OnPresentationChanged;
            _presentationHooked = true;
            OnPresentationChanged(svc.Snapshot);
        }

        void OnPresentationChanged(StageBandPresentationSnapshot snapshot) =>
            ApplySideVisibility(snapshot.Focus);

        void ApplySideVisibility(StageBandFocus focus)
        {
            if (_campSide == null || _mapSide == null)
                return;

            var campOn = focus != StageBandFocus.Map;
            var mapOn = focus != StageBandFocus.Camp;
            _campSide.gameObject.SetActive(campOn);
            _mapSide.gameObject.SetActive(mapOn);
            CqOverlayPassthrough.Refresh();
        }

        public void ApplyShellLayout(ShellMetrics metrics)
        {
            if (_rt == null || metrics.WindowHeight <= 16f)
                return;

            _rt.anchorMin = _rt.anchorMax = new Vector2(0.5f, 0f);
            _rt.pivot = new Vector2(0.5f, 0f);
            _rt.anchoredPosition = new Vector2(0f, metrics.HudDockBottom);
            _rt.sizeDelta = new Vector2(metrics.WindowWidth, ShellLayout.HudHeight);

            if (_campSide != null)
            {
                _campSide.anchorMin = _campSide.anchorMax = new Vector2(0f, 0f);
                _campSide.pivot = new Vector2(0f, 0f);
                _campSide.anchoredPosition = new Vector2(ShellLayout.QuestHudMargin, 0f);
            }

            if (_mapSide != null)
            {
                _mapSide.anchorMin = _mapSide.anchorMax = new Vector2(1f, 0f);
                _mapSide.pivot = new Vector2(1f, 0f);
                _mapSide.anchoredPosition = new Vector2(-ShellLayout.RightHudMargin, 0f);
            }
        }

        public bool ContainsScreenPoint(Vector2 screenPos) =>
            ContainsCampSide(screenPos) || ContainsMapSide(screenPos);

        public bool ContainsCampSide(Vector2 screenPos) =>
            _campSide != null &&
            _campSide.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(_campSide, screenPos, null);

        public bool ContainsMapSide(Vector2 screenPos) =>
            _mapSide != null &&
            _mapSide.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(_mapSide, screenPos, null);

        public bool TryHandleClick(Vector2 screenPos)
        {
            if (ContainsCampSide(screenPos) && TryHandleSideClick(_campButtons, screenPos))
                return true;
            return ContainsMapSide(screenPos) && TryHandleSideClick(_mapButtons, screenPos);
        }

        public bool TryGetMenuButtonClientRect(CqHudMenuId menuId, out RectInt rect)
        {
            foreach (var btn in _campButtons)
            {
                if (btn.Rect == null || btn.Id != menuId)
                    continue;
                rect = ShellUiUtil.RectTransformToScreenRect(btn.Rect);
                return rect.width > 0 && rect.height > 0;
            }

            foreach (var btn in _mapButtons)
            {
                if (btn.Rect == null || btn.Id != menuId)
                    continue;
                rect = ShellUiUtil.RectTransformToScreenRect(btn.Rect);
                return rect.width > 0 && rect.height > 0;
            }

            rect = default;
            return false;
        }

        bool TryHandleSideClick(List<MenuButton> buttons, Vector2 screenPos)
        {
            foreach (var btn in buttons)
            {
                if (btn.Rect == null)
                    continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(btn.Rect, screenPos, null))
                    continue;
                CampHudMenuDispatch.Handle(btn.Id);
                return true;
            }

            return false;
        }

        void BuildLayout()
        {
            foreach (Transform child in transform)
            {
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }

            _campButtons.Clear();
            _mapButtons.Clear();

            var white = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");

            _campSide = CreateSideRoot("CampHudSide");
            _mapSide = CreateSideRoot("MapHudSide");

            BuildSide(_campSide, white, BuildCampMenuEntries(), _campButtons, anchorFromLeft: true, includeResBar: false);
            BuildSide(_mapSide, white, BuildMapMenuEntries(), _mapButtons, anchorFromLeft: false, includeResBar: true);

            ApplySideVisibility(StageBandFocus.Neutral);
        }

        static RectTransform CreateSideRoot(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(Instance.transform, false);
            return go.GetComponent<RectTransform>();
        }

        void BuildSide(
            RectTransform side,
            Sprite white,
            List<(string name, CqHudMenuId id, Color icon, string glyph)> menus,
            List<MenuButton> buttons,
            bool anchorFromLeft,
            bool includeResBar)
        {
            var menuOnlyWidth = menus.Count * (ShellLayout.HudMenuIconSize + ShellLayout.HudMenuGap) + 8f;
            var sideWidth = includeResBar ? ShellLayout.HudWidth : menuOnlyWidth;
            side.sizeDelta = new Vector2(
                sideWidth,
                includeResBar ? ShellLayout.HudHeight : ShellLayout.HudMenuIconSize);

            var menuY = includeResBar ? ShellLayout.HudResBarHeight + RowGap : 0f;

            RectTransform resBar = null;
            if (includeResBar)
            {
                var resBarGo = new GameObject("ResBar", typeof(RectTransform));
                resBarGo.transform.SetParent(side, false);
                resBar = resBarGo.GetComponent<RectTransform>();
                resBar.anchorMin = resBar.anchorMax = new Vector2(anchorFromLeft ? 0f : 1f, 0f);
                resBar.pivot = new Vector2(anchorFromLeft ? 0f : 1f, 0f);
                resBar.anchoredPosition = Vector2.zero;
                resBar.sizeDelta = new Vector2(sideWidth, ShellLayout.HudResBarHeight);
            }

            var menuRowGo = new GameObject("MenuRow", typeof(RectTransform));
            menuRowGo.transform.SetParent(side, false);
            var menuRow = menuRowGo.GetComponent<RectTransform>();
            menuRow.anchorMin = menuRow.anchorMax = new Vector2(anchorFromLeft ? 0f : 1f, 0f);
            menuRow.pivot = new Vector2(anchorFromLeft ? 0f : 1f, 0f);
            menuRow.anchoredPosition = new Vector2(0f, menuY);
            menuRow.sizeDelta = new Vector2(sideWidth, ShellLayout.HudMenuIconSize);

            for (var i = 0; i < menus.Count; i++)
            {
                var (name, id, iconColor, glyph) = menus[i];
                var btnRt = CreateMenuIcon(menuRow, white, name, iconColor, glyph, anchorFromLeft);
                var offset = i * (ShellLayout.HudMenuIconSize + ShellLayout.HudMenuGap);
                btnRt.anchoredPosition = anchorFromLeft
                    ? new Vector2(offset, 0f)
                    : new Vector2(-offset, 0f);
                buttons.Add(new MenuButton { Id = id, Rect = btnRt });
            }

            if (!includeResBar || resBar == null)
                return;

            var resSlots = new (Color icon, string val)[]
            {
                (new Color(0.35f, 0.65f, 0.95f, 1f), "528"),
                (new Color(0.4f, 0.78f, 0.38f, 1f), "21"),
                (new Color(0.92f, 0.35f, 0.32f, 1f), "2,964"),
                (new Color(0.95f, 0.82f, 0.28f, 1f), "12,345")
            };

            var resGap = 6f;
            var slotX = anchorFromLeft ? resGap : -resGap;
            for (var i = 0; i < resSlots.Length; i++)
            {
                var idx = anchorFromLeft ? i : resSlots.Length - 1 - i;
                var (iconColor, val) = resSlots[idx];
                var slotRt = CreateResSlot(resBar, white, iconColor, val, anchorFromLeft);
                slotRt.anchoredPosition = new Vector2(slotX, 0f);
                slotX += anchorFromLeft ? slotRt.sizeDelta.x + resGap : -(slotRt.sizeDelta.x + resGap);
                if ((!anchorFromLeft && i == 0) || (anchorFromLeft && i == resSlots.Length - 1))
                    slotRt.gameObject.AddComponent<CqHudGoldLabel>();
            }
        }

        static List<(string name, CqHudMenuId id, Color icon, string glyph)> BuildCampMenuEntries()
        {
            var list = new List<(string, CqHudMenuId, Color, string)>();
            if (CqModules.CampTaskQueue)
                list.Add(("FocusBtn", CqHudMenuId.Focus, new Color(0.38f, 0.72f, 0.52f, 1f), "专"));
            if (CqModules.BuildingPlacement)
                list.Add(("BuildBtn", CqHudMenuId.Build, new Color(0.55f, 0.42f, 0.28f, 1f), "建"));
            return list;
        }

        static List<(string name, CqHudMenuId id, Color icon, string glyph)> BuildMapMenuEntries()
        {
            var list = new List<(string, CqHudMenuId, Color, string)>();
            list.Add(("MapBtn", CqHudMenuId.Map, new Color(0.38f, 0.62f, 0.88f, 1f), "图"));
            list.Add(("BagBtn", CqHudMenuId.Bag, new Color(0.72f, 0.52f, 0.32f, 1f), "包"));
            list.Add(("SetBtn", CqHudMenuId.Settings, new Color(0.62f, 0.62f, 0.68f, 1f), "设"));
            if (CqModules.ExpeditionDemo)
                list.Add(("ExpeditionBtn", CqHudMenuId.Expedition, new Color(0.82f, 0.38f, 0.32f, 1f), "战"));
            return list;
        }

        static RectTransform CreateMenuIcon(
            Transform parent,
            Sprite white,
            string name,
            Color iconColor,
            string glyph,
            bool anchorFromLeft)
        {
            var size = ShellLayout.HudMenuIconSize;
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            btnGo.transform.SetParent(parent, false);
            var btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = btnRt.anchorMax = new Vector2(anchorFromLeft ? 0f : 1f, 0f);
            btnRt.pivot = new Vector2(anchorFromLeft ? 0f : 1f, 0f);
            btnRt.sizeDelta = new Vector2(size, size);

            var border = btnGo.GetComponent<Image>();
            border.sprite = white;
            border.color = GoldTrim;
            btnGo.AddComponent<ShellForceInteractive>();

            var innerGo = new GameObject("Visual", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            innerGo.transform.SetParent(btnGo.transform, false);
            var innerRt = innerGo.GetComponent<RectTransform>();
            StretchFill(innerRt, 2f);
            innerGo.GetComponent<Image>().sprite = white;
            innerGo.GetComponent<Image>().color = MenuBg;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.transform.SetParent(innerGo.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(size - 14f, size - 14f);
            iconGo.GetComponent<Image>().sprite = white;
            iconGo.GetComponent<Image>().color = iconColor;
            iconGo.GetComponent<Image>().raycastTarget = false;

            var labelGo = new GameObject("Glyph", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelGo.transform.SetParent(innerGo.transform, false);
            StretchFill(labelGo.GetComponent<RectTransform>());
            var label = labelGo.GetComponent<Text>();
            label.text = glyph;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 12;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.95f, 0.92f, 0.86f, 1f);
            label.raycastTarget = false;

            return btnRt;
        }

        static RectTransform CreateResSlot(Transform parent, Sprite white, Color iconColor, string value, bool anchorFromLeft)
        {
            var slotGo = new GameObject("ResSlot", typeof(RectTransform));
            slotGo.transform.SetParent(parent, false);
            var slotRt = slotGo.GetComponent<RectTransform>();
            slotRt.anchorMin = slotRt.anchorMax = new Vector2(anchorFromLeft ? 0f : 1f, 0.5f);
            slotRt.pivot = new Vector2(anchorFromLeft ? 0f : 1f, 0.5f);
            slotRt.sizeDelta = new Vector2(72f, ShellLayout.HudResBarHeight);

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.transform.SetParent(slotGo.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = iconRt.anchorMax = new Vector2(anchorFromLeft ? 0f : 1f, 0.5f);
            iconRt.pivot = new Vector2(anchorFromLeft ? 0f : 1f, 0.5f);
            iconRt.sizeDelta = new Vector2(ShellLayout.HudResIconSize, ShellLayout.HudResIconSize);
            iconGo.GetComponent<Image>().sprite = white;
            iconGo.GetComponent<Image>().color = iconColor;
            iconGo.GetComponent<Image>().raycastTarget = false;

            var valGo = new GameObject("Val", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            valGo.transform.SetParent(slotGo.transform, false);
            var valRt = valGo.GetComponent<RectTransform>();
            if (anchorFromLeft)
            {
                valRt.anchorMin = new Vector2(0f, 0f);
                valRt.anchorMax = new Vector2(1f, 1f);
                valRt.offsetMin = new Vector2(ShellLayout.HudResIconSize + 2f, 0f);
                valRt.offsetMax = Vector2.zero;
            }
            else
            {
                valRt.anchorMin = new Vector2(0f, 0f);
                valRt.anchorMax = new Vector2(1f, 1f);
                valRt.offsetMin = Vector2.zero;
                valRt.offsetMax = new Vector2(-(ShellLayout.HudResIconSize + 2f), 0f);
            }

            var val = valGo.GetComponent<Text>();
            val.text = value;
            val.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            val.fontSize = 10;
            val.fontStyle = FontStyle.Bold;
            val.alignment = anchorFromLeft ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            val.color = new Color(0.95f, 0.92f, 0.86f, 1f);
            val.raycastTarget = false;

            return slotRt;
        }

        static void StretchFill(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
