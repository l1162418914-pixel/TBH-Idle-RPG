using TBH.CQ.Interaction;
using TBH.CQ.Camp;
using TBH.CQ.Gameplay;
using TBH.CQ.Presentation;
using TBH.CQ.UI;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.Shell
{
    /// <summary>代码生成 CQ Shell UI，Runtime 与 Editor 共用。</summary>
    public static class CqUiBuilder
    {
        static Sprite _white;

        const float LegacyContentWidth = MapPanController.DefaultContentWidth;

        public sealed class Result
        {
            public Canvas Canvas;
            public RectTransform ShellRoot;
            public RectTransform PassZone;
            public RectTransform SkyBand;
            public RectTransform StageBand;
            public RectTransform CampSegment;
            public RectTransform MapSegment;
            /// <summary>CampMapLayer；与 MapLayer 相同（兼容）。</summary>
            public RectTransform MapLayer;
            public RectTransform MapContent;
            public RectTransform MapSegmentLayer;
            public RectTransform MapSegmentContent;
            public RectTransform HudDock;
            public RectTransform QuestHud;
            public float StripFraction;
        }

        public static Result Build(Canvas canvas, bool editorPreview = false)
        {
            EnsureWhiteSprite();
            SetupCanvasRoot(canvas);

            var canvasGo = canvas.gameObject;
            var canvasRt = canvasGo.GetComponent<RectTransform>();
            ClearChildren(canvasRt);

            if (canvasGo.GetComponent<CqCanvasRootFix>() == null)
                canvasGo.AddComponent<CqCanvasRootFix>();

            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = ShellPlatform.UseNativeDesktopShell
                    ? new Color(0f, 0f, 0f, 0f)
                    : new Color(0.15f, 0.17f, 0.2f, 1f);
            }

            var viewSize = CqGameViewUtil.GetSize();
            var screenH = Mathf.Max(viewSize.y, 720f);

            var strip = ComputeStripFraction(screenH);
            var stageFrac = strip * (1f - ShellLayout.SkyRatio);

            var root = CreateRect("Shell", canvasRt);
            StretchFill(root);

            // PassZone / Sky / StageBand 为 Shell 同级子节点（对标 Godot main.gd _layout_shell）
            RectTransform passZone;
            if (ShellPlatform.UseNativeDesktopShell)
            {
                passZone = CreateRect("PassZone", root);
                StretchAnchors(passZone, 0f, strip, 1f, 1f);
            }
            else
            {
                passZone = CreatePanel("PassZone", root, new Color(0.18f, 0.22f, 0.32f, 1f), 0f, strip, 1f, 1f);
                passZone.GetComponent<Image>().raycastTarget = true;
            }

            RectTransform skyBand;
            skyBand = CreatePanel("Sky", root, ShellLayout.SkyBandColor);
            StretchAnchors(skyBand, 0f, stageFrac, 1f, strip);
            skyBand.GetComponent<Image>().raycastTarget = false;

            RectTransform stageBand = CreateRect("StageBand", root);
            StretchAnchors(stageBand, 0f, 0f, 1f, stageFrac);

            // 桌面穿透：无底色、无调试字；Editor 预览才铺暗绿条（非色键绿）
            if (!ShellPlatform.UseNativeDesktopShell)
            {
                var stageFill = stageBand.gameObject.AddComponent<Image>();
                stageFill.sprite = _white;
                stageFill.color = new Color(0.1f, 0.38f, 0.16f, 1f);
                stageFill.raycastTarget = false;
                CreateLabel(stageBand, "★ 城镇底栏 ★", 28, Color.black);
            }

            RectTransform campSegment = null;
            RectTransform mapSegment = null;
            RectTransform mapLayer;
            RectTransform mapContent;
            RectTransform mapSegmentLayer = null;
            RectTransform mapSegmentContent = null;
            float campContentWidth;

            if (CqModules.Reel1a)
            {
                campSegment = CreateRect("CampSegment", stageBand);
                mapSegment = CreateRect("MapSegment", stageBand);

                var layoutPresenter = stageBand.gameObject.AddComponent<StageBandLayoutPresenter>();
                layoutPresenter.Bind(campSegment, mapSegment);
                layoutPresenter.ApplyCampShare(StageBandPresentationLayout.NeutralCampShare);

                CreateSegmentFloor(campSegment, "CampSegmentFloor", ShellLayout.GroundColor);
                CreateSegmentFloor(mapSegment, "MapSegmentFloor", ShellLayout.ExpeditionGroundColor);

                mapLayer = CreateRect("CampMapLayer", campSegment);
                StretchFill(mapLayer);
                mapLayer.gameObject.AddComponent<RectMask2D>();

                mapContent = CreateRect("CampContent", mapLayer);
                campContentWidth = ShellLayout.CampContentWidth;

                mapSegmentLayer = CreateRect("MapSegmentLayer", mapSegment);
                StretchFill(mapSegmentLayer);
                mapSegmentLayer.gameObject.AddComponent<RectMask2D>();

                mapSegmentContent = CreateRect("MapExpeditionContent", mapSegmentLayer);
                var mapScroll = mapSegmentLayer.gameObject.AddComponent<MapSegmentScrollController>();
                mapScroll.PrepareContentLayout(mapSegmentContent, ShellLayout.MapSegmentContentWidth);

                CreatePanel("ExpeditionGround", mapSegmentContent, ShellLayout.ExpeditionGroundColor);
                var expGround = mapSegmentContent.GetChild(0).GetComponent<RectTransform>();
                PinBottomStretch(expGround, 0f, 0f, ShellLayout.MapSegmentContentWidth, ShellLayout.GroundHeight);

                if (!ShellPlatform.UseNativeDesktopShell)
                {
                    CreateLabel(mapSegmentContent, "→ 远征带 (占位) →", 22, new Color(0.85f, 0.78f, 0.65f, 1f));
                }
            }
            else
            {
                mapLayer = CreateRect("MapLayer", stageBand);
                StretchFill(mapLayer);
                mapLayer.gameObject.AddComponent<RectMask2D>();
                mapContent = CreateRect("Content", mapLayer);
                campContentWidth = LegacyContentWidth;
            }

            var mapPan = mapLayer.gameObject.AddComponent<MapPanController>();
            mapPan.PrepareContentLayout(mapContent, campContentWidth);

            CreatePanel("Ground", mapContent, ShellLayout.GroundColor);
            var ground = mapContent.GetChild(0).GetComponent<RectTransform>();
            PinBottomStretch(ground, 0f, 0f, campContentWidth, ShellLayout.GroundHeight);

            var building = CqMapVisualFactory.BuildBuilding(mapContent, "Building_A",
                new CqMapVisualFactory.BuildingStyle
                {
                    Wall = new Color(0.82f, 0.58f, 0.38f, 1f),
                    Roof = new Color(0.95f, 0.42f, 0.12f, 1f),
                    Trim = new Color(0.45f, 0.28f, 0.14f, 1f)
                }, 80f, 90f);
            PinBottomLeft(building, 120f, 24f, 80f, 90f);
            var buildingPick = building.gameObject.AddComponent<CqPickable>();
            buildingPick.ConfigureAsBuilding("blacksmith", "铁匠铺", "升级装备、强化属性。");

            var buildingB = CqMapVisualFactory.BuildBuilding(mapContent, "Building_B",
                new CqMapVisualFactory.BuildingStyle
                {
                    Wall = new Color(0.72f, 0.42f, 0.32f, 1f),
                    Roof = new Color(0.88f, 0.28f, 0.18f, 1f),
                    Trim = new Color(0.35f, 0.22f, 0.18f, 1f)
                }, 90f, 100f);
            PinBottomLeft(buildingB, CqModules.Reel1a ? 480f : 920f, 20f, 90f, 100f);
            var buildingBPick = buildingB.gameObject.AddComponent<CqPickable>();
            buildingBPick.ConfigureAsBuilding("training", "训练场", "提升英雄等级。");

            var buildingC = CqMapVisualFactory.BuildBuilding(mapContent, "Building_C",
                new CqMapVisualFactory.BuildingStyle
                {
                    Wall = new Color(0.68f, 0.62f, 0.78f, 1f),
                    Roof = new Color(0.55f, 0.38f, 0.72f, 1f),
                    Trim = new Color(0.38f, 0.32f, 0.48f, 1f)
                }, 85f, 95f);
            PinBottomLeft(buildingC, CqModules.Reel1a ? 840f : 1680f, 28f, 85f, 95f);
            var buildingCPick = buildingC.gameObject.AddComponent<CqPickable>();
            buildingCPick.ConfigureAsBuilding("warehouse", "仓库", "存放战利品。");

            var unit = CqMapVisualFactory.BuildUnit(mapContent, "Unit_1",
                new CqMapVisualFactory.UnitStyle
                {
                    Body = new Color(0.22f, 0.48f, 0.92f, 1f),
                    Skin = new Color(0.95f, 0.82f, 0.68f, 1f),
                    Accent = new Color(0.85f, 0.72f, 0.18f, 1f),
                    Cape = true
                }, 52f, 78f);
            PinBottomLeft(unit, 320f, 30f, 52f, 78f);
            var unitPick = unit.gameObject.AddComponent<CqPickable>();
            unitPick.ConfigureAsUnit("hero", "英雄", "点击英雄查看详情。\n上拖拉出绿屏到桌面；下拖弹射。", 300f);

            var unitB = CqMapVisualFactory.BuildUnit(mapContent, "Unit_2",
                new CqMapVisualFactory.UnitStyle
                {
                    Body = new Color(0.12f, 0.62f, 0.82f, 1f),
                    Skin = new Color(0.92f, 0.78f, 0.62f, 1f),
                    Accent = new Color(0.18f, 0.72f, 0.55f, 1f),
                    Bow = true
                }, 50f, 74f);
            PinBottomLeft(unitB, CqModules.Reel1a ? 640f : 1280f, 32f, 50f, 74f);
            var unitBPick = unitB.gameObject.AddComponent<CqPickable>();
            unitBPick.ConfigureAsUnit("archer", "弓手", "远程单位。", 200f);

            var unitC = CqMapVisualFactory.BuildUnit(mapContent, "Unit_3",
                new CqMapVisualFactory.UnitStyle
                {
                    Body = new Color(0.48f, 0.68f, 0.28f, 1f),
                    Skin = new Color(0.94f, 0.8f, 0.64f, 1f),
                    Accent = new Color(0.62f, 0.52f, 0.32f, 1f)
                }, 48f, 72f);
            PinBottomLeft(unitC, 200f, 28f, 48f, 72f);
            var unitCPick = unitC.gameObject.AddComponent<CqPickable>();
            unitCPick.ConfigureAsUnit("squire", "随从", "在铁匠铺附近闲逛。", 220f);

            var hudDock = CreateRect("HudDock", root);
            hudDock.gameObject.AddComponent<CqHudDockMenu>();
            var shellMetrics = new ShellMetrics(viewSize.x, screenH);
            PinBottomRight(hudDock, ShellLayout.RightHudMargin, shellMetrics.HudDockBottom,
                ShellLayout.HudWidth, ShellLayout.HudHeight);

            mapPan.Configure(mapContent, null, campContentWidth);
            CqCampMapLayout.RepinStaticEntities(mapContent);

            if (CqModules.BuildingPlacement)
            {
                CqBuildSession.EnsureInstance().Bind(mapContent, campContentWidth);
                CqBuildPanel.EnsureInstance();
            }

            ForceCanvasScreenSize(canvas);
            Canvas.ForceUpdateCanvases();
            if (ShellPlatform.UseNativeDesktopShell)
            {
                CqDesktopShellVisuals.Apply(root, passZone, skyBand, stageBand, mapLayer);
                if (mapSegmentLayer != null)
                    CqDesktopShellVisuals.StripBackdrop(mapSegmentLayer);
            }

            return new Result
            {
                Canvas = canvas,
                ShellRoot = root,
                PassZone = passZone,
                SkyBand = skyBand,
                StageBand = stageBand,
                CampSegment = campSegment,
                MapSegment = mapSegment,
                MapLayer = mapLayer,
                MapContent = mapContent,
                MapSegmentLayer = mapSegmentLayer,
                MapSegmentContent = mapSegmentContent,
                HudDock = hudDock,
                QuestHud = null,
                StripFraction = strip
            };
        }

        static void SetupCanvasRoot(Canvas canvas)
        {
            var canvasGo = canvas.gameObject;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvas.enabled = true;
            canvas.pixelPerfect = false;

            if (canvasGo.GetComponent<GraphicRaycaster>() == null)
                canvasGo.AddComponent<GraphicRaycaster>();

            EnsureConstantPixelScaler(canvasGo);

            var rt = canvasGo.GetComponent<RectTransform>();
            rt.localScale = Vector3.one;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static Canvas EnsureMainCanvas()
        {
            return CreateFreshCanvas();
        }

        public static Canvas CreateFreshCanvas()
        {
            var old = GameObject.Find("CQ_Canvas");
            if (old != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(old);
                else
                    Object.DestroyImmediate(old);
            }

            var go = new GameObject("CQ_Canvas", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void DisableOtherCanvases(Canvas keep)
        {
            foreach (var c in Object.FindObjectsOfType<Canvas>())
            {
                if (c == keep)
                    continue;
                c.gameObject.SetActive(false);
            }
        }

        static void ClearChildren(RectTransform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                if (Application.isPlaying)
                    Object.Destroy(child.gameObject);
                else
                    Object.DestroyImmediate(child.gameObject);
            }
        }

        static void EnsureConstantPixelScaler(GameObject canvasGo)
        {
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            if (scaler == null)
                scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
        }

        static void ForceCanvasScreenSize(Canvas canvas)
        {
            // Screen Space Overlay 不需要手动设像素尺寸，强制设反而会错位
            var rt = canvas.GetComponent<RectTransform>();
            rt.localScale = Vector3.one;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void EnsureWhiteSprite()
        {
            if (_white != null)
                return;
            _white = Resources.GetBuiltinResource<Sprite>("UI/Skin/Background.psd");
            if (_white == null)
                _white = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
            if (_white == null)
            {
                var tex = Texture2D.whiteTexture;
                _white = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
        }

        static float ComputeStripFraction(float screenHeight) =>
            Mathf.Clamp(Mathf.Max(ShellLayout.StripRatio, ShellLayout.StripMinHeight / screenHeight), 0f, 1f);

        static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        static RectTransform CreatePanel(string name, Transform parent, Color color,
            float xMin = 0f, float yMin = 0f, float xMax = 1f, float yMax = 1f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = _white;
            img.type = Image.Type.Simple;
            img.color = color;
            img.raycastTarget = true;
            var rt = go.GetComponent<RectTransform>();
            StretchAnchors(rt, xMin, yMin, xMax, yMax);
            return rt;
        }

        static Text CreateLabel(RectTransform parent, string text, int fontSize = 14, Color? color = null)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            StretchFill(rt);
            var label = go.GetComponent<Text>();
            label.text = text;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color ?? Color.white;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.fontStyle = FontStyle.Bold;
            label.raycastTarget = false;
            return label;
        }

        static void AddGoldTrim(RectTransform parent, float inset)
        {
            var trimGo = new GameObject("GoldTrim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            trimGo.transform.SetParent(parent, false);
            trimGo.transform.SetAsFirstSibling();
            var trimRt = trimGo.GetComponent<RectTransform>();
            StretchFill(trimRt);
            trimRt.offsetMin = new Vector2(inset, inset);
            trimRt.offsetMax = new Vector2(-inset, -inset);
            var trimImg = trimGo.GetComponent<Image>();
            trimImg.sprite = _white;
            trimImg.color = new Color(0.85f, 0.72f, 0.28f, 0.55f);
            trimImg.raycastTarget = false;
        }

        static void StretchFill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
        }

        static void StretchAnchors(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
        }

        static void PinBottomLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void PinBottomStretch(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void PinTopRight(RectTransform rt, float marginRight, float marginTop, float w, float h)
        {
            rt.anchorMin = Vector2.one;
            rt.anchorMax = Vector2.one;
            rt.pivot = Vector2.one;
            rt.anchoredPosition = new Vector2(-marginRight, -marginTop);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void PinBottomRight(RectTransform rt, float marginRight, float marginBottom, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-marginRight, marginBottom);
            rt.sizeDelta = new Vector2(w, h);
        }

        /// <summary>段内固定底栏：不随 Content 滚动，填满 Camp/Map 视口宽度。</summary>
        static void CreateSegmentFloor(RectTransform segment, string name, Color color)
        {
            var floor = CreatePanel(name, segment, color);
            floor.transform.SetAsFirstSibling();
            var rt = floor;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, ShellLayout.GroundHeight);
            floor.GetComponent<Image>().raycastTarget = false;
        }
    }
}
