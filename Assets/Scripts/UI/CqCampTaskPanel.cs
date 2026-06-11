using System;
using TBH.CQ.Gameplay;
using TBH.CQ.Gameplay.CampTask;
using TBH.CQ.Camp;
using TBH.CQ.Platform;
using TBH.CQ.Presentation;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>左营任务计划控制器：状态 / 输入；视图见 <see cref="ICampTaskPanelView"/>。</summary>
    public sealed class CqCampTaskPanel : MonoBehaviour
    {
        public static CqCampTaskPanel Instance { get; private set; }

        const int DefaultTaskCount = 3;
        const int DefaultRestMinutes = 5;
        const float PanelWidth = 292f;

        ICampTaskPanelView _view = new DefaultCampTaskPanelView();

        int _taskCount = DefaultTaskCount;
        int _restMinutes = DefaultRestMinutes;
        bool _autoAdvance = true;
        readonly int[] _pickedMinutes = { 5, 10, 5, 5, 5 };
        bool _open;
        bool _dragging;
        Vector2 _dragLastClient;
        Vector2 _panelDragOffset;
        bool _hasOpenAnchor;
        RectInt _openAnchorClientRect;
        CqWindowSpawnGroup _spawnGroup = CqWindowSpawnGroup.TopLeft;

        public bool IsOpen => _open;

        public static CqCampTaskPanel EnsureInstance()
        {
            if (Instance != null)
                return Instance;

            var go = new GameObject(nameof(CqCampTaskPanel));
            DontDestroyOnLoad(go);
            return go.AddComponent<CqCampTaskPanel>();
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
            EnsureViewMounted();
            _view.SetVisible(false);
            _open = false;
        }

        void OnDestroy()
        {
            _view?.Unmount();
            if (Instance == this)
                Instance = null;
        }

        /// <summary>换皮 / Prefab 视图注入（传 null 恢复默认程序化 UI）。</summary>
        public void SetView(ICampTaskPanelView view)
        {
            _view?.Unmount();
            _view = view ?? new DefaultCampTaskPanelView();
            EnsureViewMounted();

            if (_open)
            {
                PushViewState();
                LayoutPanel();
                _view.SetVisible(true);
            }
            else
            {
                _view.SetVisible(false);
            }

            CqOverlayPassthrough.Refresh();
        }

        void EnsureViewMounted()
        {
            if (_view == null)
                _view = new DefaultCampTaskPanelView();
            _view.Mount(transform);
        }

        public void Open()
        {
            _open = true;
            _dragging = false;
            _panelDragOffset = Vector2.zero;
            _spawnGroup = CqWindowSpawnConfig.CampTaskPanelGroup;
            gameObject.SetActive(true);
            PushViewState();
            LayoutPanel();
            _view.SetVisible(true);
            CqOverlayPassthrough.Refresh();
            CqStandaloneDiag.Write("[CampTaskPanel] open");
        }

        public void OpenAtClientRect(RectInt anchorClientRect)
        {
            _openAnchorClientRect = anchorClientRect;
            _hasOpenAnchor = anchorClientRect.width > 0 && anchorClientRect.height > 0;
            Open();
        }

        public void Close()
        {
            _open = false;
            _dragging = false;
            _hasOpenAnchor = false;
            _view.SetVisible(false);
            gameObject.SetActive(false);
            CampHudMenuDispatch.ClearActiveMenu();
            CqOverlayPassthrough.Refresh();
        }

        public bool ContainsScreenPoint(Vector2 screenPos) =>
            _open && _view != null && _view.ContainsScreenPoint(screenPos);

        public bool TryGetPanelClientRect(out RectInt rect)
        {
            if (!_open || _view is not DefaultCampTaskPanelView defaultView)
            {
                rect = default;
                return false;
            }

            return defaultView.TryGetPanelClientRect(out rect);
        }

        public bool HandleInput()
        {
            if (!_open || !WinMouseInput.LeftDown || _view == null)
                return false;

            var click = _view.HitTest(WinMouseInput.ScreenPosition);
            switch (click.Kind)
            {
                case CampTaskPanelHitKind.Close:
                    Close();
                    return true;
                case CampTaskPanelHitKind.ResetPosition:
                    ResetPanelPosition();
                    return true;
                case CampTaskPanelHitKind.Outside:
                    Close();
                    return true;
                case CampTaskPanelHitKind.TaskCount:
                    SetTaskCount(click.Index);
                    return true;
                case CampTaskPanelHitKind.Duration:
                    if (click.Index >= 0 && click.Index < _pickedMinutes.Length &&
                        click.SubIndex >= 0 && click.SubIndex < CampTaskCatalog.DurationOptionsMinutes.Length)
                    {
                        _pickedMinutes[click.Index] = CampTaskCatalog.DurationOptionsMinutes[click.SubIndex];
                        PushViewState();
                    }
                    return true;
                case CampTaskPanelHitKind.Start:
                    TryStart();
                    return true;
                case CampTaskPanelHitKind.RestDuration:
                    if (click.SubIndex >= 0 && click.SubIndex < CampTaskCatalog.RestOptionsMinutes.Length)
                    {
                        _restMinutes = CampTaskCatalog.RestOptionsMinutes[click.SubIndex];
                        PushViewState();
                    }
                    return true;
                case CampTaskPanelHitKind.AutoAdvance:
                    _autoAdvance = !_autoAdvance;
                    PushViewState();
                    return true;
                case CampTaskPanelHitKind.DragArea:
                    BeginDrag();
                    return true;
                case CampTaskPanelHitKind.None:
                    return true;
                default:
                    return false;
            }
        }

        void Update()
        {
            if (!_open)
                return;

            if (!_dragging)
            {
                LayoutPanel();
                return;
            }

            if (!WinMouseInput.IsLeftHeld())
            {
                _dragging = false;
                LayoutPanel();
                return;
            }

            var client = WinMouseInput.ClientPosition;
            var delta = client - _dragLastClient;
            _dragLastClient = client;
            _panelDragOffset += new Vector2(delta.x, -delta.y);
            LayoutPanel();
        }

        void BeginDrag()
        {
            _dragging = true;
            _dragLastClient = WinMouseInput.ClientPosition;
        }

        void ResetPanelPosition()
        {
            _dragging = false;
            _panelDragOffset = Vector2.zero;
            LayoutPanel();
        }

        void TryStart()
        {
            var durations = new int[_taskCount];
            Array.Copy(_pickedMinutes, durations, _taskCount);
            CampTaskSessionService.Instance?.TryStartSession(durations, _restMinutes, _autoAdvance);
        }

        void SetTaskCount(int count)
        {
            _taskCount = Mathf.Clamp(count, CampTaskCatalog.MinTaskCount, CampTaskCatalog.MaxTaskCount);
            PushViewState();
            LayoutPanel();
        }

        void PushViewState()
        {
            if (_view == null)
                return;

            _view.Bind(new CampTaskPanelViewState
            {
                Title = "今日任务",
                Hint = $"选 { _taskCount } 个任务，每项时长。\n休息 {_restMinutes} 分钟；自动下一轮：{(_autoAdvance ? "开" : "关")}。",
                TaskCount = _taskCount,
                MaxTaskCount = CampTaskCatalog.MaxTaskCount,
                DurationOptionsMinutes = CampTaskCatalog.DurationOptionsMinutes,
                PickedMinutes = _pickedMinutes,
                RestOptionsMinutes = CampTaskCatalog.RestOptionsMinutes,
                PickedRestMinutes = _restMinutes,
                AutoAdvance = _autoAdvance
            });
        }

        void LayoutPanel()
        {
            if (_view == null)
                return;

            var metrics = ShellBootstrap.Instance != null
                ? ShellBootstrap.Instance.Metrics
                : new ShellMetrics(Screen.width, Screen.height);

            var centerX = ResolvePanelCenterX(metrics);
            var centerY = metrics.StripHeight + 180f;

            if (_hasOpenAnchor || _spawnGroup != CqWindowSpawnGroup.AutoByAnchor)
            {
                var panelH = 280f;
                if (_view != null && _view.TryGetPanelClientRect(out var panelRect) && panelRect.height > 0)
                    panelH = panelRect.height;
                var topLeftClient = CqPanelSpawnUtil.ResolveTopCornerClientTopLeft(
                    PanelWidth,
                    _openAnchorClientRect,
                    _hasOpenAnchor,
                    metrics.WindowWidth,
                    _spawnGroup);
                centerX = topLeftClient.x + PanelWidth * 0.5f;
                centerY = metrics.WindowHeight - (topLeftClient.y + panelH * 0.5f);
            }

            var halfW = PanelWidth * 0.5f;
            centerX = Mathf.Clamp(centerX, halfW + 8f, metrics.WindowWidth - halfW - 8f);
            centerY = Mathf.Clamp(centerY, 140f, metrics.WindowHeight - 40f);

            var finalCenter = new Vector2(centerX, centerY) + _panelDragOffset;
            finalCenter.x = Mathf.Clamp(finalCenter.x, halfW + 8f, metrics.WindowWidth - halfW - 8f);
            finalCenter.y = Mathf.Clamp(finalCenter.y, 140f, metrics.WindowHeight - 40f);

            _view.ApplyLayout(new CampTaskPanelLayout
            {
                PanelCenterScreen = finalCenter,
                PanelWidth = PanelWidth
            });
        }

        static float ResolvePanelCenterX(ShellMetrics metrics)
        {
            var bootstrap = ShellBootstrap.Instance;
            if (bootstrap != null && CqModules.Reel1a && bootstrap.CampSegment != null)
            {
                var campRt = bootstrap.CampSegment;
                var corners = new Vector3[4];
                campRt.GetWorldCorners(corners);
                return (corners[0].x + corners[2].x) * 0.5f;
            }

            var campShare = StageBandPresentationService.Instance != null
                ? StageBandPresentationService.Instance.CampShare
                : StageBandPresentationLayout.NeutralCampShare;
            return metrics.WindowWidth * campShare * 0.5f;
        }
    }



    public enum CampTaskPanelHitKind
    {
        None = 0,
        Outside = 1,
        Close = 2,
        Start = 3,
        TaskCount = 4,
        Duration = 5,
        RestDuration = 6,
        AutoAdvance = 7,
        DragArea = 8,
        ResetPosition = 9
    }

    /// <summary>任务面板点击命中（视图层 → 逻辑层）。</summary>
    public struct CampTaskPanelClick
    {
        public CampTaskPanelHitKind Kind { get; set; }
        /// <summary>TaskCount：1–5；Duration：行索引 0-based。</summary>
        public int Index { get; set; }
        /// <summary>Duration：时长列索引 0-based。</summary>
        public int SubIndex { get; set; }
    }

    /// <summary>任务面板布局（逻辑层根据 Camp 区域计算中心）。</summary>
    public struct CampTaskPanelLayout
    {
        public Vector2 PanelCenterScreen { get; set; }
        public float PanelWidth { get; set; }
    }

    /// <summary>任务计划面板绑定数据。</summary>
    public struct CampTaskPanelViewState
    {
        public string Title { get; set; }
        public string Hint { get; set; }
        public int TaskCount { get; set; }
        public int MaxTaskCount { get; set; }
        public int[] DurationOptionsMinutes { get; set; }
        public int[] PickedMinutes { get; set; }
        public int[] RestOptionsMinutes { get; set; }
        public int PickedRestMinutes { get; set; }
        public bool AutoAdvance { get; set; }
    }

    /// <summary>
    /// 「今日任务」面板视图。默认 <see cref="DefaultCampTaskPanelView"/>；
    /// 换 Prefab / 美术时实现本接口并通过 <see cref="CqCampTaskPanel.SetView"/> 注入。
    /// </summary>
    public interface ICampTaskPanelView
    {
        void Mount(Transform host);
        void Unmount();
        void SetVisible(bool visible);
        void ApplyLayout(in CampTaskPanelLayout layout);
        void Bind(in CampTaskPanelViewState state);
        bool ContainsScreenPoint(Vector2 screenPos);
        CampTaskPanelClick HitTest(Vector2 screenPos);
    }

    /// <summary>无 UI 占位。</summary>
    public sealed class CampTaskPanelViewStub : ICampTaskPanelView
    {
        public static readonly CampTaskPanelViewStub Instance = new();

        CampTaskPanelViewStub() { }

        public void Mount(Transform host) { }
        public void Unmount() { }
        public void SetVisible(bool visible) { }
        public void ApplyLayout(in CampTaskPanelLayout layout) { }
        public void Bind(in CampTaskPanelViewState state) { }
        public bool ContainsScreenPoint(Vector2 screenPos) => false;

        public CampTaskPanelClick HitTest(Vector2 screenPos) =>
            new() { Kind = CampTaskPanelHitKind.None };
    }

    /// <summary>程序化默认「今日任务」面板。</summary>
    public sealed class DefaultCampTaskPanelView : ICampTaskPanelView
    {
        const float LeftPad = 10f;
        const float PanelWidth = 292f;
        const float RowStep = 32f;
        const float HeaderHeight = 200f;
        const float StartBtnHeight = 32f;
        const float FooterPad = 12f;

        Transform _host;
        GameObject _canvasGo;
        RectTransform _panel;
        RectTransform _contentRoot;
        RectTransform _titleDragRt;
        RectTransform _closeRt;
        RectTransform _resetRt;
        Text _hintLabel;
        readonly System.Collections.Generic.List<RectTransform> _countBtns = new();
        readonly System.Collections.Generic.List<RectTransform> _durationRowRoots = new();
        readonly System.Collections.Generic.List<System.Collections.Generic.List<RectTransform>> _durationBtns = new();
        readonly System.Collections.Generic.List<RectTransform> _restBtns = new();
        RectTransform _autoAdvanceBtn;
        RectTransform _startBtnRt;
        CampTaskPanelViewState _lastState;

        public void Mount(Transform host)
        {
            Unmount();
            _host = host;
            BuildUi();
        }

        public void Unmount()
        {
            if (_canvasGo != null)
            {
                UnityEngine.Object.Destroy(_canvasGo);
                _canvasGo = null;
            }

            _panel = null;
            _contentRoot = null;
            _titleDragRt = null;
            _closeRt = null;
            _resetRt = null;
            _hintLabel = null;
            _countBtns.Clear();
            _durationRowRoots.Clear();
            _durationBtns.Clear();
            _restBtns.Clear();
            _autoAdvanceBtn = null;
            _startBtnRt = null;
            _host = null;
        }

        public void SetVisible(bool visible)
        {
            if (_canvasGo != null)
                _canvasGo.SetActive(visible);
        }

        public void ApplyLayout(in CampTaskPanelLayout layout)
        {
            if (_panel == null)
                return;

            var metrics = ShellBootstrap.Instance != null
                ? ShellBootstrap.Instance.Metrics
                : new ShellMetrics(Screen.width, Screen.height);

            _panel.anchoredPosition = new Vector2(
                layout.PanelCenterScreen.x - metrics.WindowWidth * 0.5f,
                layout.PanelCenterScreen.y - metrics.WindowHeight * 0.5f);
        }

        public void Bind(in CampTaskPanelViewState state)
        {
            _lastState = state;
            if (_hintLabel != null)
                _hintLabel.text = state.Hint;

            for (var i = 0; i < _countBtns.Count; i++)
                SetBtnSelected(_countBtns[i], i + 1 == state.TaskCount);

            for (var i = 0; i < _durationRowRoots.Count; i++)
            {
                var row = _durationRowRoots[i];
                if (row != null)
                    row.gameObject.SetActive(i < state.TaskCount);
            }

            ApplyDurationHighlight(state);
            ApplyRestAndAutoHighlight(state);
            RelayoutPanelBody(state.TaskCount);
        }

        public bool ContainsScreenPoint(Vector2 screenPos)
        {
            if (_panel == null || _canvasGo == null || !_canvasGo.activeSelf)
                return false;
            return RectTransformUtility.RectangleContainsScreenPoint(_panel, screenPos, null);
        }

        public bool TryGetPanelClientRect(out RectInt rect)
        {
            if (_panel == null || _canvasGo == null || !_canvasGo.activeSelf)
            {
                rect = default;
                return false;
            }

            rect = ShellUiUtil.RectTransformToScreenRect(_panel);
            return rect.width > 0 && rect.height > 0;
        }

        public CampTaskPanelClick HitTest(Vector2 screenPos)
        {
            if (_panel == null || _canvasGo == null || !_canvasGo.activeSelf)
                return new CampTaskPanelClick { Kind = CampTaskPanelHitKind.None };

            if (_closeRt != null &&
                RectTransformUtility.RectangleContainsScreenPoint(_closeRt, screenPos, null))
                return new CampTaskPanelClick { Kind = CampTaskPanelHitKind.Close };

            if (_resetRt != null &&
                RectTransformUtility.RectangleContainsScreenPoint(_resetRt, screenPos, null))
                return new CampTaskPanelClick { Kind = CampTaskPanelHitKind.ResetPosition };

            if (_titleDragRt != null &&
                RectTransformUtility.RectangleContainsScreenPoint(_titleDragRt, screenPos, null))
                return new CampTaskPanelClick { Kind = CampTaskPanelHitKind.DragArea };

            for (var i = 0; i < _countBtns.Count; i++)
            {
                var btn = _countBtns[i];
                if (btn == null)
                    continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(btn, screenPos, null))
                    continue;
                return new CampTaskPanelClick { Kind = CampTaskPanelHitKind.TaskCount, Index = i + 1 };
            }

            for (var row = 0; row < _durationBtns.Count; row++)
            {
                if (row >= _lastState.TaskCount)
                    continue;
                var rowBtns = _durationBtns[row];
                for (var col = 0; col < rowBtns.Count; col++)
                {
                    var btn = rowBtns[col];
                    if (btn == null)
                        continue;
                    if (!RectTransformUtility.RectangleContainsScreenPoint(btn, screenPos, null))
                        continue;
                    return new CampTaskPanelClick
                    {
                        Kind = CampTaskPanelHitKind.Duration,
                        Index = row,
                        SubIndex = col
                    };
                }
            }

            for (var col = 0; col < _restBtns.Count; col++)
            {
                var btn = _restBtns[col];
                if (btn == null)
                    continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(btn, screenPos, null))
                    continue;
                return new CampTaskPanelClick
                {
                    Kind = CampTaskPanelHitKind.RestDuration,
                    SubIndex = col
                };
            }

            if (_autoAdvanceBtn != null &&
                RectTransformUtility.RectangleContainsScreenPoint(_autoAdvanceBtn, screenPos, null))
            {
                return new CampTaskPanelClick { Kind = CampTaskPanelHitKind.AutoAdvance };
            }

            if (_startBtnRt != null &&
                RectTransformUtility.RectangleContainsScreenPoint(_startBtnRt, screenPos, null))
                return new CampTaskPanelClick { Kind = CampTaskPanelHitKind.Start };

            if (!ContainsScreenPoint(screenPos))
                return new CampTaskPanelClick { Kind = CampTaskPanelHitKind.Outside };

            return new CampTaskPanelClick { Kind = CampTaskPanelHitKind.None };
        }

        void ApplyDurationHighlight(in CampTaskPanelViewState state)
        {
            var options = state.DurationOptionsMinutes ?? CampTaskCatalog.DurationOptionsMinutes;
            for (var row = 0; row < _durationBtns.Count; row++)
            {
                var picked = row < state.TaskCount && state.PickedMinutes != null && row < state.PickedMinutes.Length
                    ? state.PickedMinutes[row]
                    : 0;
                var rowBtns = _durationBtns[row];
                for (var col = 0; col < rowBtns.Count; col++)
                {
                    var minutes = col < options.Length ? options[col] : 0;
                    SetBtnSelected(rowBtns[col], minutes == picked);
                }
            }
        }

        void ApplyRestAndAutoHighlight(in CampTaskPanelViewState state)
        {
            var options = state.RestOptionsMinutes ?? CampTaskCatalog.RestOptionsMinutes;
            for (var col = 0; col < _restBtns.Count; col++)
            {
                var minutes = col < options.Length ? options[col] : 0;
                SetBtnSelected(_restBtns[col], minutes == state.PickedRestMinutes);
            }

            SetBtnSelected(
                _autoAdvanceBtn,
                state.AutoAdvance,
                state.AutoAdvance ? CqShellUiTheme.ChipPrimary : CqShellUiTheme.ChipIdle);
        }

        void RelayoutPanelBody(int taskCount)
        {
            if (_panel == null || _contentRoot == null || _startBtnRt == null)
                return;

            var bodyH = HeaderHeight + taskCount * RowStep + 8f + StartBtnHeight;
            var panelH = bodyH + LeftPad * 2f + FooterPad;
            _panel.sizeDelta = new Vector2(PanelWidth, panelH);
            _contentRoot.sizeDelta = new Vector2(PanelWidth - LeftPad * 2f, bodyH);

            for (var row = 0; row < _durationRowRoots.Count; row++)
            {
                var rowRt = _durationRowRoots[row];
                if (rowRt == null)
                    continue;
                rowRt.anchoredPosition = new Vector2(0f, -(HeaderHeight + row * RowStep));
            }

            _startBtnRt.anchorMin = _startBtnRt.anchorMax = new Vector2(0f, 1f);
            _startBtnRt.pivot = new Vector2(0f, 1f);
            _startBtnRt.anchoredPosition = new Vector2(0f, -(HeaderHeight + taskCount * RowStep + 8f));
            _startBtnRt.sizeDelta = new Vector2(PanelWidth - LeftPad * 2f, StartBtnHeight);
        }

        void BuildUi()
        {
            if (_host == null)
                return;

            _canvasGo = new GameObject("CampTaskPanelCanvas");
            _canvasGo.transform.SetParent(_host, false);
            var canvas = _canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 316;
            _canvasGo.AddComponent<GraphicRaycaster>();
            var scaler = _canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            _canvasGo.AddComponent<CqCanvasRootFix>();

            var white = CqShellUiAssets.WhiteSprite;

            var rootGo = new GameObject("Root", typeof(RectTransform));
            rootGo.transform.SetParent(_canvasGo.transform, false);
            StretchFill(rootGo.GetComponent<RectTransform>());

            var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelGo.transform.SetParent(rootGo.transform, false);
            _panel = panelGo.GetComponent<RectTransform>();
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0.5f);
            _panel.pivot = new Vector2(0.5f, 0.5f);
            _panel.sizeDelta = new Vector2(PanelWidth, 280f);

            var panelImg = panelGo.GetComponent<Image>();
            panelImg.sprite = white;
            panelImg.color = CqShellUiTheme.PanelBg;
            panelGo.AddComponent<ShellForceInteractive>();

            var outline = panelGo.AddComponent<Outline>();
            outline.effectColor = CqShellUiTheme.PanelOutline;
            outline.effectDistance = new Vector2(2f, -2f);

            var titleDragGo = new GameObject("TitleDrag", typeof(RectTransform));
            titleDragGo.transform.SetParent(_panel, false);
            _titleDragRt = titleDragGo.GetComponent<RectTransform>();
            _titleDragRt.anchorMin = new Vector2(0f, 1f);
            _titleDragRt.anchorMax = new Vector2(1f, 1f);
            _titleDragRt.pivot = new Vector2(0.5f, 1f);
            _titleDragRt.offsetMin = new Vector2(0f, -44f);
            _titleDragRt.offsetMax = new Vector2(0f, 0f);

            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(_panel, false);
            _contentRoot = contentGo.GetComponent<RectTransform>();
            _contentRoot.anchorMin = _contentRoot.anchorMax = new Vector2(0f, 1f);
            _contentRoot.pivot = new Vector2(0f, 1f);
            _contentRoot.anchoredPosition = new Vector2(LeftPad, -LeftPad);
            _contentRoot.sizeDelta = new Vector2(PanelWidth - LeftPad * 2f, 260f);

            CreateLabel(_contentRoot, "Title", "今日任务", 17, FontStyle.Bold,
                new Vector2(0f, -4f), new Vector2(-36f, -32f), TextAnchor.UpperLeft);

            var hintGo = CreateLabel(_contentRoot, "Hint", string.Empty, 13, FontStyle.Normal,
                new Vector2(0f, -36f), new Vector2(0f, -84f), TextAnchor.UpperLeft);
            _hintLabel = hintGo.GetComponent<Text>();
            _hintLabel.color = CqShellUiTheme.MutedText;

            CreateLabel(_contentRoot, "CountLabel", "几个任务", 13, FontStyle.Bold,
                new Vector2(0f, -88f), new Vector2(0f, -108f), TextAnchor.UpperLeft);

            var countRowGo = new GameObject("CountRow", typeof(RectTransform));
            countRowGo.transform.SetParent(_contentRoot, false);
            var countRow = countRowGo.GetComponent<RectTransform>();
            countRow.anchorMin = countRow.anchorMax = new Vector2(0f, 1f);
            countRow.pivot = new Vector2(0f, 1f);
            countRow.anchoredPosition = new Vector2(0f, -112f);
            countRow.sizeDelta = new Vector2(272f, 28f);

            for (var i = 0; i < CampTaskCatalog.MaxTaskCount; i++)
            {
                var btn = CreateChip(countRow, white, $"{i + 1}", new Vector2(i * 48f, 0f), new Vector2(42f, 26f));
                _countBtns.Add(btn);
            }

            CreateLabel(_contentRoot, "RestLabel", "休息(分钟)", 13, FontStyle.Bold,
                new Vector2(0f, -144f), new Vector2(0f, -164f), TextAnchor.UpperLeft);

            var restRowGo = new GameObject("RestRow", typeof(RectTransform));
            restRowGo.transform.SetParent(_contentRoot, false);
            var restRow = restRowGo.GetComponent<RectTransform>();
            restRow.anchorMin = restRow.anchorMax = new Vector2(0f, 1f);
            restRow.pivot = new Vector2(0f, 1f);
            restRow.anchoredPosition = new Vector2(0f, -166f);
            restRow.sizeDelta = new Vector2(272f, 28f);
            for (var i = 0; i < CampTaskCatalog.RestOptionsMinutes.Length; i++)
            {
                var minutes = CampTaskCatalog.RestOptionsMinutes[i];
                var btn = CreateChip(restRow, white, $"{minutes}", new Vector2(i * 48f, 0f), new Vector2(42f, 26f));
                _restBtns.Add(btn);
            }

            _autoAdvanceBtn = CreateChip(_contentRoot, white, "自动下一轮", new Vector2(156f, -166f), new Vector2(116f, 26f));

            for (var row = 0; row < CampTaskCatalog.MaxTaskCount; row++)
            {
                var rowGo = new GameObject($"TaskRow{row + 1}", typeof(RectTransform));
                rowGo.transform.SetParent(_contentRoot, false);
                var rowRt = rowGo.GetComponent<RectTransform>();
                rowRt.anchorMin = rowRt.anchorMax = new Vector2(0f, 1f);
                rowRt.pivot = new Vector2(0f, 1f);
                rowRt.anchoredPosition = new Vector2(0f, -(HeaderHeight + row * RowStep));
                rowRt.sizeDelta = new Vector2(272f, 28f);
                _durationRowRoots.Add(rowRt);

                CreateLabel(rowRt, "Label", $"任务{row + 1}", 12, FontStyle.Normal,
                    Vector2.zero, new Vector2(44f, 0f), TextAnchor.MiddleLeft)
                    .GetComponent<Text>().color = new Color(0.82f, 0.86f, 0.9f, 1f);

                var btnRow = new System.Collections.Generic.List<RectTransform>();
                for (var col = 0; col < CampTaskCatalog.DurationOptionsMinutes.Length; col++)
                {
                    var minutes = CampTaskCatalog.DurationOptionsMinutes[col];
                    var btn = CreateChip(rowRt, white, $"{minutes}", new Vector2(48f + col * 48f, 0f),
                        new Vector2(42f, 26f));
                    btnRow.Add(btn);
                }

                _durationBtns.Add(btnRow);
            }

            _startBtnRt = CreateChip(_contentRoot, white, "开始", Vector2.zero, new Vector2(272f, StartBtnHeight));
            SetBtnSelected(_startBtnRt, true, CqShellUiTheme.ChipPrimary);

            var closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            closeGo.transform.SetParent(_panel, false);
            _closeRt = closeGo.GetComponent<RectTransform>();
            _closeRt.anchorMin = _closeRt.anchorMax = new Vector2(1f, 1f);
            _closeRt.pivot = new Vector2(1f, 1f);
            _closeRt.anchoredPosition = new Vector2(-8f, -8f);
            _closeRt.sizeDelta = new Vector2(26f, 26f);
            closeGo.GetComponent<Image>().sprite = white;
            closeGo.GetComponent<Image>().color = CqShellUiTheme.CloseDanger;
            closeGo.AddComponent<ShellForceInteractive>();

            var xGo = CreateLabel(closeGo.transform, "X", "×", 20, FontStyle.Bold,
                Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
            StretchFill(xGo.GetComponent<RectTransform>());

            var resetGo = new GameObject("ResetBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            resetGo.transform.SetParent(_panel, false);
            _resetRt = resetGo.GetComponent<RectTransform>();
            _resetRt.anchorMin = _resetRt.anchorMax = new Vector2(1f, 1f);
            _resetRt.pivot = new Vector2(1f, 1f);
            _resetRt.anchoredPosition = new Vector2(-38f, -8f);
            _resetRt.sizeDelta = new Vector2(26f, 26f);
            resetGo.GetComponent<Image>().sprite = white;
            resetGo.GetComponent<Image>().color = new Color(0.28f, 0.36f, 0.46f, 0.95f);
            resetGo.AddComponent<ShellForceInteractive>();

            var rGo = CreateLabel(resetGo.transform, "R", "↺", 16, FontStyle.Bold,
                Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
            StretchFill(rGo.GetComponent<RectTransform>());
        }

        static GameObject CreateLabel(Transform parent, string name, string text, int fontSize,
            FontStyle style, Vector2 offsetMin, Vector2 offsetMax, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var label = go.GetComponent<Text>();
            label.text = text;
            label.font = CqShellUiAssets.BodyFont;
            label.fontSize = fontSize;
            label.fontStyle = style;
            label.alignment = align;
            label.color = Color.white;
            label.raycastTarget = false;
            return go;
        }

        static RectTransform CreateChip(Transform parent, Sprite white, string text, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(text, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().sprite = white;
            go.GetComponent<Image>().color = CqShellUiTheme.ChipIdle;
            go.AddComponent<ShellForceInteractive>();

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            StretchFill(labelGo.GetComponent<RectTransform>());
            var label = labelGo.GetComponent<Text>();
            label.text = text;
            label.font = CqShellUiAssets.BodyFont;
            label.fontSize = 12;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.92f, 0.94f, 0.96f, 1f);
            label.raycastTarget = false;
            return rt;
        }

        static void SetBtnSelected(RectTransform btn, bool selected, Color? selectedColor = null)
        {
            if (btn == null)
                return;
            var img = btn.GetComponent<Image>();
            if (img == null)
                return;
            img.color = selected
                ? selectedColor ?? CqShellUiTheme.ChipSelected
                : CqShellUiTheme.ChipIdle;
        }

        static void StretchFill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
