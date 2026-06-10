using TBH.CQ.Camp;
using System.Collections.Generic;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>HudDock：金币 + 地图 / 背包 / 设置 菜单钮（CQ 右下角的标）。</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class CqHudDockMenu : MonoBehaviour
    {
        sealed class MenuButton
        {
            public CqHudMenuId Id;
            public RectTransform Rect;
        }

        public static CqHudDockMenu Instance { get; private set; }

        readonly List<MenuButton> _menuButtons = new();
        RectTransform _rt;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            _rt = GetComponent<RectTransform>();
            if (GetComponent<ShellForceInteractive>() == null)
                gameObject.AddComponent<ShellForceInteractive>();
            BuildLayout();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public bool ContainsScreenPoint(Vector2 screenPos) =>
            _rt != null &&
            _rt.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(_rt, screenPos, null);

        public bool TryHandleClick(Vector2 screenPos)
        {
            if (!ContainsScreenPoint(screenPos))
                return false;

            foreach (var btn in _menuButtons)
            {
                if (btn.Rect == null)
                    continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(btn.Rect, screenPos, null))
                    continue;
                OnMenuClicked(btn.Id);
                return true;
            }

            return false;
        }

        void OnMenuClicked(CqHudMenuId menuId)
        {
            CqStandaloneDiag.Write($"[HudDock] menu {menuId}");
            CampHudMenuDispatch.Handle(menuId);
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
            _menuButtons.Clear();

            var white = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");

            var goldGo = new GameObject("GoldRow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            goldGo.transform.SetParent(transform, false);
            var goldRt = goldGo.GetComponent<RectTransform>();
            goldRt.anchorMin = new Vector2(0f, 1f);
            goldRt.anchorMax = new Vector2(1f, 1f);
            goldRt.pivot = new Vector2(0.5f, 1f);
            goldRt.anchoredPosition = Vector2.zero;
            goldRt.sizeDelta = new Vector2(-8f, 34f);
            goldGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);

            var goldLabelGo = new GameObject("GoldLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            goldLabelGo.transform.SetParent(goldGo.transform, false);
            StretchFill(goldLabelGo.GetComponent<RectTransform>());
            var goldLabel = goldLabelGo.GetComponent<Text>();
            goldLabel.text = "💰 12,345";
            goldLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            goldLabel.fontSize = 15;
            goldLabel.fontStyle = FontStyle.Bold;
            goldLabel.alignment = TextAnchor.MiddleCenter;
            goldLabel.color = new Color(1f, 0.92f, 0.45f, 1f);
            goldLabel.raycastTarget = false;
            goldLabelGo.AddComponent<CqHudGoldLabel>();

            var menuRowGo = new GameObject("MenuRow", typeof(RectTransform));
            menuRowGo.transform.SetParent(transform, false);
            var menuRow = menuRowGo.GetComponent<RectTransform>();
            menuRow.anchorMin = Vector2.zero;
            menuRow.anchorMax = Vector2.one;
            menuRow.offsetMin = new Vector2(4f, 6f);
            menuRow.offsetMax = new Vector2(-4f, -38f);

            var labels = new List<(string name, CqHudMenuId id, string text)>();
            if (CqModules.BuildingPlacement)
                labels.Add(("BuildBtn", CqHudMenuId.Build, "建造"));
            labels.Add(("MapBtn", CqHudMenuId.Map, "地图"));
            labels.Add(("BagBtn", CqHudMenuId.Bag, "背包"));
            labels.Add(("SetBtn", CqHudMenuId.Settings, "设置"));

            const float gap = 6f;
            var btnW = (ShellLayout.HudWidth - 8f - gap * (labels.Count - 1)) / labels.Count;

            for (var i = 0; i < labels.Count; i++)
            {
                var (name, id, text) = labels[i];
                var btnGo = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                btnGo.transform.SetParent(menuRow, false);
                var btnRt = btnGo.GetComponent<RectTransform>();
                btnRt.anchorMin = btnRt.anchorMax = new Vector2(0f, 0f);
                btnRt.pivot = new Vector2(0f, 0f);
                btnRt.sizeDelta = new Vector2(btnW, menuRow.rect.height > 1f ? menuRow.rect.height : 56f);
                btnRt.anchoredPosition = new Vector2(i * (btnW + gap), 0f);

                var btnImg = btnGo.GetComponent<Image>();
                btnImg.sprite = white;
                btnImg.color = new Color(0.22f, 0.26f, 0.32f, 1f);
                btnGo.AddComponent<ShellForceInteractive>();

                var labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                labelGo.transform.SetParent(btnGo.transform, false);
                StretchFill(labelGo.GetComponent<RectTransform>());
                var label = labelGo.GetComponent<Text>();
                label.text = text;
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.fontSize = 13;
                label.fontStyle = FontStyle.Bold;
                label.alignment = TextAnchor.MiddleCenter;
                label.color = Color.white;
                label.raycastTarget = false;

                _menuButtons.Add(new MenuButton { Id = id, Rect = btnRt });
            }
        }

        static void StretchFill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
