using TBH.CQ.Camp;
using TBH.CQ.Gameplay;
using TBH.CQ.Platform;
using TBH.CQ.Shell;
using TBH.CQ.UI;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.Camp
{
    public enum CqBuildPhase
    {
        Idle,
        PanelOpen,
        Placing,
    }

    /// <summary>建造模式状态机：面板 → 选类型 → 半透明预览 + 占格检测 → 放置 / 取消。</summary>
    [DefaultExecutionOrder(8)]
    public sealed class CqBuildSession : MonoBehaviour
    {
        public static CqBuildSession Instance { get; private set; }

        RectTransform _mapContent;
        float _mapWidth = MapPanController.DefaultContentWidth;
        CqBuildGridOverlay _overlay;
        RectTransform _ghost;
        PlaceableBuildingCatalog.Entry _def;
        int _gridLeft;
        bool _canPlace;
        CqBuildPhase _phase = CqBuildPhase.Idle;

        public CqBuildPhase Phase => _phase;
        public bool IsActive => _phase != CqBuildPhase.Idle;
        public bool IsPlacing => _phase == CqBuildPhase.Placing;
        public bool IsPanelOpen => _phase == CqBuildPhase.PanelOpen || _phase == CqBuildPhase.Placing;
        public int PreviewGridLeft => _gridLeft;
        public bool PreviewCanPlace => _canPlace;

        public static CqBuildSession EnsureInstance()
        {
            if (Instance != null)
                return Instance;
            var go = new GameObject(nameof(CqBuildSession));
            DontDestroyOnLoad(go);
            return go.AddComponent<CqBuildSession>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Bind(RectTransform mapContent, float mapWidth)
        {
            _mapContent = mapContent;
            _mapWidth = mapWidth;
            _overlay = CqBuildGridOverlay.EnsureUnder(mapContent);
            CqCampStaticBootstrap.RegisterStaticOccupancy(mapContent);
            CampPlacementService.Instance?.RestorePlacements(mapContent, mapWidth);
        }

        public void OpenPanel()
        {
            OpenPanelAtClientRect(default);
        }

        public void OpenPanelAtClientRect(RectInt anchorClientRect)
        {
            if (!CqModules.BuildingPlacement)
                return;
            CqPopupService.Instance?.Close();
            CqSettingsPanel.Instance?.Close();
            CqHudPanelStub.Instance?.Close();
            _phase = CqBuildPhase.PanelOpen;
            CancelPlacingInternal(keepPanel: true);
            if (anchorClientRect.width > 0 && anchorClientRect.height > 0)
                CqBuildPanel.EnsureInstance().OpenAtClientRect(anchorClientRect);
            else
                CqBuildPanel.EnsureInstance().Open();
            CqOverlayPassthrough.Refresh();
            CqStandaloneDiag.Write("[Build] panel open");
        }

        public void CloseAll()
        {
            CancelPlacingInternal(keepPanel: false);
            _phase = CqBuildPhase.Idle;
            CqBuildPanel.EnsureInstance().Close();
            CqOverlayPassthrough.Refresh();
            CampHudMenuDispatch.ClearActiveMenu();
            CqStandaloneDiag.Write("[Build] closed");
        }

        public void SelectBuilding(string defId)
        {
            if (!PlaceableBuildingCatalog.TryGet(defId, out var def))
                return;

            _def = def;
            _phase = CqBuildPhase.Placing;
            EnsureGhost(def);
            RefreshPreview(WinMouseInput.ClientPosition);
            CqOverlayPassthrough.Refresh();
            CqStandaloneDiag.Write($"[Build] select {def.Id} cost={def.PlaceCost} grid={def.GridWidth}");
        }

        public void CancelPlacing()
        {
            if (_phase != CqBuildPhase.Placing)
                return;
            CancelPlacingInternal(keepPanel: true);
            _phase = CqBuildPhase.PanelOpen;
            CqOverlayPassthrough.Refresh();
        }

        void CancelPlacingInternal(bool keepPanel)
        {
            DestroyGhost();
            _overlay?.Hide();
            if (!keepPanel)
                CqBuildPanel.EnsureInstance().Close();
        }

        public bool TryCloseOnEsc()
        {
            if (_phase == CqBuildPhase.Placing)
            {
                CancelPlacing();
                return true;
            }

            if (_phase == CqBuildPhase.PanelOpen)
            {
                CloseAll();
                return true;
            }

            return false;
        }

        void LateUpdate()
        {
            if (_phase != CqBuildPhase.Placing || _mapContent == null)
                return;
            RefreshPreview(WinMouseInput.ClientPosition);
        }

        public void HandleStripInput()
        {
            if (WinMouseInput.LeftDown && TryStripChromeClick())
                return;

            if (_phase == CqBuildPhase.PanelOpen)
            {
                if (CqBuildPanel.EnsureInstance().HandleInput())
                    return;
            }

            if (_phase != CqBuildPhase.Placing)
                return;

            if (WinMouseInput.RightDown || Input.GetKeyDown(KeyCode.Escape))
            {
                CancelPlacing();
                return;
            }

            if (!WinMouseInput.LeftDown)
                return;

            var screen = WinMouseInput.ScreenPosition;
            if (IsOverStripChrome(screen))
                return;

            TryPlaceAtPreview();
        }

        bool TryStripChromeClick()
        {
            var screen = WinMouseInput.ScreenPosition;
            if (CqHudDockMenu.Instance != null && CqHudDockMenu.Instance.TryHandleClick(screen))
                return true;
            var quest = Object.FindObjectOfType<CqQuestHudClick>();
            if (quest != null && quest.ContainsScreenPoint(screen))
            {
                quest.OnClicked();
                return true;
            }
            return false;
        }

        public bool IsOverStripChrome(Vector2 screenPos)
        {
            if (CqBuildPanel.EnsureInstance().ContainsScreenPoint(screenPos))
                return true;
            var dock = CqHudDockMenu.Instance;
            if (dock != null && dock.ContainsScreenPoint(screenPos))
                return true;
            if (MapPanController.Instance != null)
            {
                var quest = Object.FindObjectOfType<CqQuestHudClick>();
                if (quest != null && quest.ContainsScreenPoint(screenPos))
                    return true;
            }
            return false;
        }

        void RefreshPreview(Vector2 client)
        {
            if (_mapContent == null || _ghost == null)
                return;

            _gridLeft = CqCampGrid.SnapClientToGridLeft(client, _mapContent, _def.GridWidth, _mapWidth);
            _canPlace = CanAfford() && CqCampBuildingRegistry.CanPlace(_gridLeft, _def.GridWidth, _mapWidth);

            var centerX = CqCampGrid.GridLeftToMapCenterX(_gridLeft, _def.GridWidth);
            _ghost.anchoredPosition = new Vector2(centerX, CqCampGrid.GroundY);
            _overlay?.ShowFootprint(_gridLeft, _def.GridWidth, _canPlace);
        }

        bool CanAfford()
        {
            if (!CqModules.GameState)
                return true;
            var gs = GameStateService.Instance;
            return gs != null && gs.Gold >= _def.PlaceCost;
        }

        void TryPlaceAtPreview()
        {
            if (!_canPlace)
                return;

            if (CqModules.GameState)
            {
                var gs = GameStateService.Instance;
                if (gs == null || !gs.TrySpendGold(_def.PlaceCost, $"place:{_def.Id}"))
                    return;
            }

            CqCampBuilding.Spawn(_mapContent, _def, _gridLeft);
            CampPlacementService.Instance?.SyncSaveFromRegistry();
            CqOverlayPassthrough.Refresh();
            CqBuildPanel.EnsureInstance().RefreshAffordability();
            RefreshPreview(WinMouseInput.ClientPosition);
            CqStandaloneDiag.Write($"[Build] placed {_def.Id} @ grid={_gridLeft}");
        }

        void EnsureGhost(PlaceableBuildingCatalog.Entry def)
        {
            DestroyGhost();
            if (_mapContent == null)
                return;

            _ghost = CqMapVisualFactory.BuildBuilding(_mapContent, "BuildGhost", StyleFor(def.Id), def.VisualWidth, def.VisualHeight);
            _ghost.SetAsLastSibling();
            PinGhost(_ghost, def.VisualWidth, def.VisualHeight);
            SetGhostAlpha(_ghost, 0.52f);

            var hit = _ghost.GetComponent<Image>();
            if (hit != null)
                hit.raycastTarget = false;
        }

        static void PinGhost(RectTransform rt, float w, float h)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void SetGhostAlpha(RectTransform root, float alpha)
        {
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img == null)
                    continue;
                var c = img.color;
                c.a *= alpha;
                img.color = c;
            }
        }

        void DestroyGhost()
        {
            if (_ghost == null)
                return;
            if (Application.isPlaying)
                Destroy(_ghost.gameObject);
            else
                DestroyImmediate(_ghost.gameObject);
            _ghost = null;
        }

        static CqMapVisualFactory.BuildingStyle StyleFor(string id) => id switch
        {
            "tent" => new CqMapVisualFactory.BuildingStyle
            {
                Wall = new Color(0.92f, 0.88f, 0.78f, 1f),
                Roof = new Color(0.78f, 0.22f, 0.18f, 1f),
                Trim = new Color(0.55f, 0.32f, 0.22f, 1f)
            },
            "house" => new CqMapVisualFactory.BuildingStyle
            {
                Wall = new Color(0.82f, 0.58f, 0.38f, 1f),
                Roof = new Color(0.55f, 0.32f, 0.22f, 1f),
                Trim = new Color(0.42f, 0.28f, 0.18f, 1f)
            },
            "hall" => new CqMapVisualFactory.BuildingStyle
            {
                Wall = new Color(0.72f, 0.42f, 0.32f, 1f),
                Roof = new Color(0.88f, 0.28f, 0.18f, 1f),
                Trim = new Color(0.38f, 0.32f, 0.48f, 1f)
            },
            _ => new CqMapVisualFactory.BuildingStyle
            {
                Wall = new Color(0.68f, 0.62f, 0.78f, 1f),
                Roof = new Color(0.55f, 0.38f, 0.72f, 1f),
                Trim = new Color(0.38f, 0.32f, 0.48f, 1f)
            }
        };
    }

    /// <summary>启动时把场景内静态建筑登记进占格表。</summary>
    public static class CqCampStaticBootstrap
    {
        static int _registeredContentId = -1;

        public static void RegisterStaticOccupancy(RectTransform mapContent)
        {
            if (mapContent == null)
                return;
            var contentId = mapContent.GetInstanceID();
            if (_registeredContentId == contentId)
                return;
            _registeredContentId = contentId;

            if (CqModules.Reel1a)
            {
                Register(mapContent, "Building_A", "blacksmith", 120f, 80f);
                Register(mapContent, "Building_B", "training", 480f, 90f);
                Register(mapContent, "Building_C", "warehouse", 840f, 85f);
            }
            else
            {
                Register(mapContent, "Building_A", "blacksmith", 120f, 80f);
                Register(mapContent, "Building_B", "training", 920f, 90f);
                Register(mapContent, "Building_C", "warehouse", 1680f, 85f);
            }
        }

        static void Register(RectTransform mapContent, string name, string defId, float centerX, float visualW)
        {
            var rt = mapContent.Find(name) as RectTransform;
            if (rt == null)
                return;
            var gridW = Mathf.Max(1, Mathf.CeilToInt(visualW / CqCampGrid.CellWidth));
            var gridLeft = CqCampGrid.MapXToGridLeft(centerX, gridW, visualW);
            CqCampBuilding.RegisterExisting(rt, defId, gridLeft, gridW);
        }
    }
}
