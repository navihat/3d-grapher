using System;
using Grapher.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Grapher.UI
{
    /// <summary>
    /// Điều khiển giao diện UI Toolkit 3 bước (Quét phiếu -> Chọn trục -> Quan sát đồ thị 3D)
    /// và đồng bộ với ITargetOrigin, IGraphRenderer qua interface trong Grapher.Core.
    /// </summary>
    public class ARMathUIController : MonoBehaviour
    {
        public const int MinDiskCount = 4;
        public const int MaxDiskCount = 32;
        public const int DefaultDiskCount = 12;

        private const string HiddenClass = "hidden";
        private const string AxisSelectedClass = "axis-card--selected";
        private const string SegmentActiveClass = "segment-btn--active";
        private const string IconSettingsClass = "icon-settings";
        private const string IconMenuClass = "icon-menu";

        [Header("UI Toolkit")]
        [SerializeField] private UIDocument _uiDocument;

        [Header("Module Dependencies (Core Interfaces)")]
        [Tooltip("Component cài đặt ITargetOrigin (ví dụ TargetOrigin)")]
        [SerializeField] private MonoBehaviour _targetOriginSource;
        [Tooltip("Component cài đặt IGraphRenderer (ví dụ GraphRenderer)")]
        [SerializeField] private MonoBehaviour _graphRendererSource;

        [Serializable]
        public struct WorksheetGraphPreset
        {
            public string TargetId;
            public string DisplayLabel;
            public string UpperExpression;
            public string LowerExpression;
            public float DomainA;
            public float DomainB;
            public SolidViewMode PreferredStep3Mode;
        }

        private static readonly WorksheetGraphPreset[] BuiltInWorksheetPresets =
        {
            new WorksheetGraphPreset
            {
                TargetId = "WS-01",
                DisplayLabel = "WS-01 · y = sin x",
                UpperExpression = "sin(x)",
                LowerExpression = string.Empty,
                DomainA = 0f,
                DomainB = 2f * Mathf.PI,
                PreferredStep3Mode = SolidViewMode.Area
            },
            new WorksheetGraphPreset
            {
                TargetId = "WS-02",
                DisplayLabel = "WS-02 · y = 2x − x²",
                UpperExpression = "2*x - x^2",
                LowerExpression = string.Empty,
                DomainA = 0f,
                DomainB = 2f,
                PreferredStep3Mode = SolidViewMode.Disks
            },
            new WorksheetGraphPreset
            {
                TargetId = "WS-03",
                DisplayLabel = "WS-03 · y = √x, y = x²",
                UpperExpression = "sqrt(x)",
                LowerExpression = "x^2",
                DomainA = 0f,
                DomainB = 1f,
                PreferredStep3Mode = SolidViewMode.Solid
            }
        };

        [Header("Cấu hình mặc định")]
        [SerializeField] private string _defaultExpression = "x";
        [SerializeField] private float _defaultA = 0f;
        [SerializeField] private float _defaultB = 2f;
        [SerializeField, Range(MinDiskCount, MaxDiskCount)] private int _defaultDiskCount = DefaultDiskCount;
        [SerializeField] private bool _autoAdvanceWhenTracked = true;

        [Header("Đề bài theo từng mã phiếu (WS-01..03)")]
        [SerializeField] private bool _useWorksheetPresets = true;
        [SerializeField] private WorksheetGraphPreset[] _worksheetPresets = CreateDefaultWorksheetPresets();

        private ITargetOrigin _targetOrigin;
        private IGraphRenderer _graphRenderer;
        private bool _hasDrawnGraph;
        private bool _wasTracked;
        private string _drawnTargetId;
        private Transform _drawnOriginTransform;
        private bool _hasMatchedPreset;
        private WorksheetGraphPreset _activePreset;

        private VisualElement _root;
        private Label _headerTitle;
        private Button _headerActionBtn;
        private VisualElement _headerActionIcon;
        private VisualElement _popoverMenu;
        private Button _btnRescan;
        private Button _btnResetGraph;
        private VisualElement _feedbackBanner;
        private Label _feedbackText;
        private VisualElement _scanHintPill;
        private Label _scanHintText;

        private VisualElement _step1Panel;
        private Button _btnStartScan;

        private VisualElement _step2Panel;
        private Button _cardOx;
        private Button _cardOy;
        private Button _btnContinue;

        private VisualElement _step3Panel;
        private Button _tabArea;
        private Button _tabSolid;
        private Button _tabDisks;
        private VisualElement _diskControls;
        private SliderInt _diskSlider;
        private VisualElement _diskSliderFill;
        private Button _btnMinus;
        private Button _btnPlus;
        private Button _btnChangeAxis;
        private Label _diskCountLabel;
        private VisualElement _modeHintCard;
        private Label _modeHintTitle;
        private Label _modeHintDesc;

        private EventCallback<ChangeEvent<int>> _sliderChangedCallback;

        public VisualElement Root => _root;
        public ARMathUIStep CurrentStep { get; private set; } = ARMathUIStep.ScanWorksheet;
        public RotationAxisOption SelectedAxis { get; private set; } = RotationAxisOption.Ox;
        public SolidViewMode ActiveViewMode { get; private set; } = SolidViewMode.Disks;
        public int DiskCount { get; private set; } = DefaultDiskCount;
        public bool IsScanning { get; private set; }
        public bool IsMenuOpen { get; private set; }
        public string ActiveWorksheetLabel => _hasMatchedPreset ? _activePreset.DisplayLabel : string.Empty;

        public event Action<ARMathUIStep> StepChanged;
        public event Action<RotationAxisOption> AxisSelected;
        public event Action<SolidViewMode> ViewModeChanged;
        public event Action<int> DiskCountChanged;
        public event Action SettingsRequested;
        public event Action MenuRequested;
        public event Action ButtonFeedbackRequested;

        private void Awake()
        {
            if (_uiDocument == null)
            {
                _uiDocument = GetComponent<UIDocument>();
            }

            if (_targetOriginSource is ITargetOrigin origin)
            {
                _targetOrigin = origin;
            }

            if (_graphRendererSource is IGraphRenderer renderer)
            {
                _graphRenderer = renderer;
            }

            DiskCount = Mathf.Clamp(_defaultDiskCount, MinDiskCount, MaxDiskCount);
        }

        private void OnEnable()
        {
            if (_uiDocument != null && _uiDocument.rootVisualElement != null)
            {
                Bind(_uiDocument.rootVisualElement);
            }
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void Update()
        {
            if (_targetOrigin == null)
            {
                return;
            }

            var isTracked = _targetOrigin.IsTracked;
            if (isTracked != _wasTracked)
            {
                _wasTracked = isTracked;
                HandleTrackingChanged(isTracked);
            }
            else if (IsScanning && _autoAdvanceWhenTracked && isTracked && CurrentStep == ARMathUIStep.ScanWorksheet)
            {
                IsScanning = false;
                ShowStep2();
            }
            else
            {
                RefreshForTargetChange();
            }
        }

        /// <summary>
        /// Gán dependency qua code (hữu ích cho khởi tạo runtime hoặc unit test).
        /// </summary>
        public void SetDependencies(ITargetOrigin targetOrigin, IGraphRenderer graphRenderer)
        {
            _targetOrigin = targetOrigin;
            _graphRenderer = graphRenderer;
            _wasTracked = _targetOrigin != null && _targetOrigin.IsTracked;
        }

        /// <summary>
        /// Tìm cấu hình hàm số và cận theo mã phiếu (WS-01, WS-02, WS-03).
        /// </summary>
        public bool TryResolvePresetForTarget(string targetId, out WorksheetGraphPreset preset)
        {
            preset = default;
            if (!_useWorksheetPresets || string.IsNullOrWhiteSpace(targetId))
            {
                return false;
            }

            var normalized = targetId.Trim();
            var list = (_worksheetPresets != null && _worksheetPresets.Length > 0)
                ? _worksheetPresets
                : BuiltInWorksheetPresets;

            for (var i = 0; i < list.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(list[i].TargetId)
                    && string.Equals(list[i].TargetId.Trim(), normalized, StringComparison.OrdinalIgnoreCase))
                {
                    preset = list[i];
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Kiểm tra nếu TargetId hoặc OriginTransform đang track đổi sang phiếu khác thì tự vẽ lại đúng đề bài của phiếu đó.
        /// </summary>
        public bool RefreshForTargetChange()
        {
            if (_targetOrigin == null || _graphRenderer == null || !_targetOrigin.IsTracked || CurrentStep == ARMathUIStep.ScanWorksheet)
            {
                return false;
            }

            var currentTargetId = _targetOrigin.TargetId ?? string.Empty;
            var currentOrigin = _targetOrigin.OriginTransform;
            if (_hasDrawnGraph
                && string.Equals(currentTargetId, _drawnTargetId, StringComparison.OrdinalIgnoreCase)
                && currentOrigin == _drawnOriginTransform)
            {
                return false;
            }

            _hasDrawnGraph = false;
            _drawnTargetId = null;
            _drawnOriginTransform = null;
            _hasMatchedPreset = false;
            _activePreset = default;
            ClearFeedback();
            EnsureGraphDrawn();
            if (!_hasDrawnGraph)
            {
                return false;
            }

            if (CurrentStep == ARMathUIStep.SelectAxis)
            {
                UpdateStep2HeaderTitle();
                ApplyStep2Layers();
            }
            else if (CurrentStep == ARMathUIStep.ExploreSolid)
            {
                UpdateStep3HeaderTitle();
                UpdateDiskCountUI();
                UpdateViewModeUI();
                ApplyStep3Layers();
            }

            return true;
        }

        /// <summary>
        /// Gắn controller vào cây VisualElement của ARMathUI.uxml.
        /// </summary>
        public void Bind(VisualElement root)
        {
            if (root == null)
            {
                return;
            }

            Unbind();
            _root = root;

            _headerTitle = _root.Q<Label>("header-title");
            _headerActionBtn = _root.Q<Button>("header-action-btn");
            _headerActionIcon = _root.Q<VisualElement>("header-action-icon");
            _popoverMenu = _root.Q<VisualElement>("popover-menu");
            _btnRescan = _root.Q<Button>("btn-rescan");
            _btnResetGraph = _root.Q<Button>("btn-reset-graph");
            _feedbackBanner = _root.Q<VisualElement>("feedback-banner");
            _feedbackText = _root.Q<Label>("feedback-text");
            _scanHintPill = _root.Q<VisualElement>("scan-hint-pill");
            _scanHintText = _root.Q<Label>("scan-hint-text");

            _step1Panel = _root.Q<VisualElement>("step-1-panel");
            _btnStartScan = _root.Q<Button>("btn-start-scan");

            _step2Panel = _root.Q<VisualElement>("step-2-panel");
            _cardOx = _root.Q<Button>("card-ox");
            _cardOy = _root.Q<Button>("card-oy");
            _btnContinue = _root.Q<Button>("btn-continue");

            _step3Panel = _root.Q<VisualElement>("step-3-panel");
            _tabArea = _root.Q<Button>("tab-mien");
            _tabSolid = _root.Q<Button>("tab-khoi");
            _tabDisks = _root.Q<Button>("tab-latcat");
            _diskControls = _root.Q<VisualElement>("disk-controls");
            _diskSlider = _root.Q<SliderInt>("disk-slider");
            _btnMinus = _root.Q<Button>("btn-minus");
            _btnPlus = _root.Q<Button>("btn-plus");
            _btnChangeAxis = _root.Q<Button>("btn-change-axis");
            _diskCountLabel = _root.Q<Label>("disk-count-label");
            _modeHintCard = _root.Q<VisualElement>("mode-hint-card");
            _modeHintTitle = _root.Q<Label>("mode-hint-title");
            _modeHintDesc = _root.Q<Label>("mode-hint-desc");

            SetupSliderVisualFill();
            RegisterCallbacks();
            ResetState();
        }

        /// <summary>
        /// Gỡ toàn bộ callback đã đăng ký trên cây UI hiện tại.
        /// </summary>
        public void Unbind()
        {
            if (_root == null)
            {
                return;
            }

            if (_btnStartScan != null) _btnStartScan.clicked -= HandleStartScanClicked;
            if (_cardOx != null) _cardOx.clicked -= HandleCardOxClicked;
            if (_cardOy != null) _cardOy.clicked -= HandleCardOyClicked;
            if (_btnContinue != null) _btnContinue.clicked -= HandleContinueClicked;
            if (_tabArea != null) _tabArea.clicked -= HandleTabAreaClicked;
            if (_tabSolid != null) _tabSolid.clicked -= HandleTabSolidClicked;
            if (_tabDisks != null) _tabDisks.clicked -= HandleTabDisksClicked;
            if (_btnMinus != null) _btnMinus.clicked -= HandleMinusClicked;
            if (_btnPlus != null) _btnPlus.clicked -= HandlePlusClicked;
            if (_btnChangeAxis != null) _btnChangeAxis.clicked -= HandleChangeAxisClicked;
            if (_headerActionBtn != null) _headerActionBtn.clicked -= HandleHeaderActionClicked;
            if (_btnRescan != null) _btnRescan.clicked -= HandleRescanClicked;
            if (_btnResetGraph != null) _btnResetGraph.clicked -= HandleResetGraphClicked;

            if (_diskSlider != null && _sliderChangedCallback != null)
            {
                _diskSlider.UnregisterValueChangedCallback(_sliderChangedCallback);
            }

            _root = null;
        }

        /// <summary>
        /// Đặt lại toàn bộ trạng thái UI về bước 1 (Quét phiếu).
        /// </summary>
        public void ResetState()
        {
            IsScanning = false;
            IsMenuOpen = false;
            SelectedAxis = RotationAxisOption.Ox;
            ActiveViewMode = SolidViewMode.Disks;
            DiskCount = Mathf.Clamp(_defaultDiskCount, MinDiskCount, MaxDiskCount);
            _hasDrawnGraph = false;
            _drawnTargetId = null;
            _drawnOriginTransform = null;
            _hasMatchedPreset = false;
            _activePreset = default;

            if (_diskSlider != null)
            {
                _diskSlider.lowValue = MinDiskCount;
                _diskSlider.highValue = MaxDiskCount;
                _diskSlider.SetValueWithoutNotify(DiskCount);
            }

            ClearFeedback();
            SetPopoverMenuOpen(false);
            UpdateAxisCardsUI();
            UpdateDiskCountUI();
            UpdateViewModeUI();
            ShowStep1();
        }

        public void ShowStep1()
        {
            CurrentStep = ARMathUIStep.ScanWorksheet;
            SetPopoverMenuOpen(false);
            ClearFeedback();

            SetElementVisible(_step1Panel, true);
            SetElementVisible(_step2Panel, false);
            SetElementVisible(_step3Panel, false);
            SetElementVisible(_scanHintPill, true);
            SetElementVisible(_headerActionBtn, false);

            if (_headerTitle != null)
            {
                _headerTitle.text = "1 • Quét phiếu";
            }

            if (_scanHintText != null)
            {
                _scanHintText.text = IsScanning
                    ? "Đang tìm mã trên phiếu..."
                    : "Đưa mã trên phiếu vào khung";
            }

            _graphRenderer?.Clear();
            _hasDrawnGraph = false;
            _drawnTargetId = null;
            _drawnOriginTransform = null;
            _hasMatchedPreset = false;
            _activePreset = default;
            StepChanged?.Invoke(CurrentStep);
        }

        public void ShowStep2()
        {
            CurrentStep = ARMathUIStep.SelectAxis;
            IsScanning = false;
            SetPopoverMenuOpen(false);
            ClearFeedback();

            SetElementVisible(_step1Panel, false);
            SetElementVisible(_step2Panel, true);
            SetElementVisible(_step3Panel, false);
            SetElementVisible(_scanHintPill, false);
            SetElementVisible(_headerActionBtn, true);

            SetHeaderIcon(isMenuIcon: false);
            EnsureGraphDrawn();
            UpdateStep2HeaderTitle();
            ApplyStep2Layers();
            UpdateAxisCardsUI();
            StepChanged?.Invoke(CurrentStep);
        }

        public void ShowStep3()
        {
            CurrentStep = ARMathUIStep.ExploreSolid;
            IsScanning = false;
            SetPopoverMenuOpen(false);
            ClearFeedback();

            SetElementVisible(_step1Panel, false);
            SetElementVisible(_step2Panel, false);
            SetElementVisible(_step3Panel, true);
            SetElementVisible(_scanHintPill, false);
            SetElementVisible(_headerActionBtn, true);

            SetHeaderIcon(isMenuIcon: true);
            EnsureGraphDrawn();
            UpdateStep3HeaderTitle();
            UpdateDiskCountUI();
            UpdateViewModeUI();
            ApplyStep3Layers();
            StepChanged?.Invoke(CurrentStep);
        }

        public void SelectAxis(RotationAxisOption axis)
        {
            SelectedAxis = axis;
            UpdateAxisCardsUI();

            if (axis == RotationAxisOption.Oy && _graphRenderer != null)
            {
                ShowFeedback("Chức năng quay quanh trục Oy đang được phát triển; hiện tại ứng dụng hỗ trợ trục Ox.");
            }
            else
            {
                ClearFeedback();
            }

            AxisSelected?.Invoke(axis);
        }

        public void SetViewMode(SolidViewMode mode)
        {
            ActiveViewMode = mode;
            UpdateViewModeUI();

            if (CurrentStep == ARMathUIStep.ExploreSolid)
            {
                ApplyStep3Layers();
            }

            ViewModeChanged?.Invoke(mode);
        }

        public void SetDiskCount(int count)
        {
            var clamped = Mathf.Clamp(count, MinDiskCount, MaxDiskCount);
            DiskCount = clamped;

            if (_diskSlider != null && _diskSlider.value != clamped)
            {
                _diskSlider.SetValueWithoutNotify(clamped);
            }

            UpdateDiskCountUI();

            if (CurrentStep == ARMathUIStep.ExploreSolid && ActiveViewMode == SolidViewMode.Disks && _graphRenderer != null)
            {
                var error = _graphRenderer.SetDiskCount(DiskCount);
                if (!string.IsNullOrEmpty(error))
                {
                    ShowFeedback(error);
                }
                else
                {
                    ClearFeedback();
                    _graphRenderer.SetLayerVisible(GraphLayer.Solid, false);
                    _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, true);
                }
            }

            DiskCountChanged?.Invoke(DiskCount);
        }

        public void ShowFeedback(string message, bool isWarning = true)
        {
            if (_feedbackBanner == null || _feedbackText == null)
            {
                return;
            }

            if (string.IsNullOrEmpty(message))
            {
                ClearFeedback();
                return;
            }

            _feedbackText.text = message;
            SetElementVisible(_feedbackBanner, true);
        }

        public void ClearFeedback()
        {
            if (_feedbackText != null)
            {
                _feedbackText.text = string.Empty;
            }

            SetElementVisible(_feedbackBanner, false);
        }

        public void SetPopoverMenuOpen(bool open)
        {
            IsMenuOpen = open;
            SetElementVisible(_popoverMenu, open);
        }

        private void SetupSliderVisualFill()
        {
            if (_diskSlider == null)
            {
                return;
            }

            var dragContainer = _diskSlider.Q("unity-drag-container");
            if (dragContainer == null)
            {
                return;
            }

            _diskSliderFill = dragContainer.Q("disk-slider-fill");
            if (_diskSliderFill == null)
            {
                _diskSliderFill = new VisualElement
                {
                    name = "disk-slider-fill",
                    pickingMode = PickingMode.Ignore
                };
                _diskSliderFill.AddToClassList("custom-slider-fill");

                var dragger = dragContainer.Q("unity-dragger");
                if (dragger != null)
                {
                    var draggerIndex = dragContainer.IndexOf(dragger);
                    dragContainer.Insert(draggerIndex, _diskSliderFill);
                }
                else
                {
                    dragContainer.Add(_diskSliderFill);
                }
            }
        }

        private void RegisterCallbacks()
        {
            if (_btnStartScan != null) _btnStartScan.clicked += HandleStartScanClicked;
            if (_cardOx != null) _cardOx.clicked += HandleCardOxClicked;
            if (_cardOy != null) _cardOy.clicked += HandleCardOyClicked;
            if (_btnContinue != null) _btnContinue.clicked += HandleContinueClicked;
            if (_tabArea != null) _tabArea.clicked += HandleTabAreaClicked;
            if (_tabSolid != null) _tabSolid.clicked += HandleTabSolidClicked;
            if (_tabDisks != null) _tabDisks.clicked += HandleTabDisksClicked;
            if (_btnMinus != null) _btnMinus.clicked += HandleMinusClicked;
            if (_btnPlus != null) _btnPlus.clicked += HandlePlusClicked;
            if (_btnChangeAxis != null) _btnChangeAxis.clicked += HandleChangeAxisClicked;
            if (_headerActionBtn != null) _headerActionBtn.clicked += HandleHeaderActionClicked;
            if (_btnRescan != null) _btnRescan.clicked += HandleRescanClicked;
            if (_btnResetGraph != null) _btnResetGraph.clicked += HandleResetGraphClicked;

            if (_diskSlider != null)
            {
                _sliderChangedCallback ??= HandleSliderValueChanged;
                _diskSlider.RegisterValueChangedCallback(_sliderChangedCallback);
            }
        }

        private void HandleStartScanClicked()
        {
            ButtonFeedbackRequested?.Invoke();

            if (_targetOrigin == null || _targetOrigin.IsTracked)
            {
                IsScanning = false;
                ShowStep2();
                return;
            }

            IsScanning = true;
            if (_scanHintText != null)
            {
                _scanHintText.text = "Đang tìm mã trên phiếu...";
            }
        }

        private void HandleCardOxClicked()
        {
            ButtonFeedbackRequested?.Invoke();
            SelectAxis(RotationAxisOption.Ox);
        }

        private void HandleCardOyClicked()
        {
            ButtonFeedbackRequested?.Invoke();
            SelectAxis(RotationAxisOption.Oy);
        }

        private void HandleContinueClicked()
        {
            ButtonFeedbackRequested?.Invoke();

            if (SelectedAxis == RotationAxisOption.Oy && _graphRenderer != null)
            {
                ShowFeedback("Hiện tại ứng dụng mới hỗ trợ dựng khối quay quanh trục Ox. Vui lòng chọn trục Ox để tiếp tục.");
                return;
            }

            ShowStep3();
        }

        private void HandleTabAreaClicked()
        {
            ButtonFeedbackRequested?.Invoke();
            SetViewMode(SolidViewMode.Area);
        }

        private void HandleTabSolidClicked()
        {
            ButtonFeedbackRequested?.Invoke();
            SetViewMode(SolidViewMode.Solid);
        }

        private void HandleTabDisksClicked()
        {
            ButtonFeedbackRequested?.Invoke();
            SetViewMode(SolidViewMode.Disks);
        }

        private void HandleSliderValueChanged(ChangeEvent<int> evt)
        {
            SetDiskCount(evt.newValue);
        }

        private void HandleMinusClicked()
        {
            ButtonFeedbackRequested?.Invoke();
            SetDiskCount(DiskCount - 1);
        }

        private void HandlePlusClicked()
        {
            ButtonFeedbackRequested?.Invoke();
            SetDiskCount(DiskCount + 1);
        }

        private void HandleChangeAxisClicked()
        {
            ButtonFeedbackRequested?.Invoke();
            ShowStep2();
        }

        private void HandleHeaderActionClicked()
        {
            ButtonFeedbackRequested?.Invoke();
            SetPopoverMenuOpen(!IsMenuOpen);

            if (CurrentStep == ARMathUIStep.SelectAxis)
            {
                SettingsRequested?.Invoke();
            }
            else if (CurrentStep == ARMathUIStep.ExploreSolid)
            {
                MenuRequested?.Invoke();
            }
        }

        private void HandleRescanClicked()
        {
            ButtonFeedbackRequested?.Invoke();
            ShowStep1();
        }

        private void HandleResetGraphClicked()
        {
            ButtonFeedbackRequested?.Invoke();
            SetPopoverMenuOpen(false);
            ClearFeedback();
            _hasDrawnGraph = false;
            _drawnTargetId = null;
            _drawnOriginTransform = null;
            _hasMatchedPreset = false;
            _activePreset = default;
            DiskCount = Mathf.Clamp(_defaultDiskCount, MinDiskCount, MaxDiskCount);
            if (_diskSlider != null)
            {
                _diskSlider.SetValueWithoutNotify(DiskCount);
            }

            EnsureGraphDrawn();
            if (CurrentStep == ARMathUIStep.SelectAxis)
            {
                SelectedAxis = RotationAxisOption.Ox;
                UpdateAxisCardsUI();
                ApplyStep2Layers();
            }
            else if (CurrentStep == ARMathUIStep.ExploreSolid)
            {
                UpdateDiskCountUI();
                UpdateViewModeUI();
                ApplyStep3Layers();
            }
        }

        private void HandleTrackingChanged(bool isTracked)
        {
            if (isTracked)
            {
                if (CurrentStep == ARMathUIStep.ScanWorksheet && IsScanning && _autoAdvanceWhenTracked)
                {
                    IsScanning = false;
                    ShowStep2();
                    return;
                }

                if (CurrentStep != ARMathUIStep.ScanWorksheet)
                {
                    ClearFeedback();
                    RefreshForTargetChange();
                }
            }
            else if (CurrentStep != ARMathUIStep.ScanWorksheet)
            {
                ShowFeedback("Mất dấu phiếu bài tập, hãy đưa camera hướng về phiếu.");
            }
        }

        private void EnsureGraphDrawn()
        {
            if (_graphRenderer == null || _hasDrawnGraph)
            {
                return;
            }

            var targetId = _targetOrigin != null ? (_targetOrigin.TargetId ?? string.Empty) : string.Empty;
            var parent = _targetOrigin != null ? _targetOrigin.OriginTransform : null;
            var matched = TryResolvePresetForTarget(targetId, out var preset);

            string error;
            if (matched)
            {
                error = string.IsNullOrWhiteSpace(preset.LowerExpression)
                    ? _graphRenderer.Draw(preset.UpperExpression, preset.DomainA, preset.DomainB, parent)
                    : _graphRenderer.Draw(preset.UpperExpression, preset.LowerExpression, preset.DomainA, preset.DomainB, parent);
            }
            else
            {
                error = _graphRenderer.Draw(_defaultExpression, _defaultA, _defaultB, parent);
            }

            if (!string.IsNullOrEmpty(error))
            {
                ShowFeedback(error);
                return;
            }

            _hasDrawnGraph = true;
            _drawnTargetId = targetId;
            _drawnOriginTransform = parent;
            _hasMatchedPreset = matched;
            _activePreset = matched ? preset : default;
            if (matched)
            {
                ActiveViewMode = preset.PreferredStep3Mode;
            }
        }

        private void UpdateStep2HeaderTitle()
        {
            if (_headerTitle != null)
            {
                _headerTitle.text = _hasMatchedPreset
                    ? $"2 • {_activePreset.DisplayLabel}"
                    : "2 • Đồ thị & Chọn trục";
            }
        }

        private void UpdateStep3HeaderTitle()
        {
            if (_headerTitle != null)
            {
                _headerTitle.text = _hasMatchedPreset
                    ? $"3 • {_activePreset.DisplayLabel}"
                    : "3 • Quan sát đồ thị 3D";
            }
        }

        private static WorksheetGraphPreset[] CreateDefaultWorksheetPresets()
        {
            return (WorksheetGraphPreset[])BuiltInWorksheetPresets.Clone();
        }

        private void ApplyStep2Layers()
        {
            if (_graphRenderer == null)
            {
                return;
            }

            _graphRenderer.SetLayerVisible(GraphLayer.Curve, true);
            _graphRenderer.SetLayerVisible(GraphLayer.Area, true);
            _graphRenderer.SetLayerVisible(GraphLayer.Solid, false);
            _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, false);
            _graphRenderer.SetLayerVisible(GraphLayer.CrossSection, false);
        }

        private void ApplyStep3Layers()
        {
            if (_graphRenderer == null)
            {
                return;
            }

            _graphRenderer.SetLayerVisible(GraphLayer.Curve, true);
            _graphRenderer.SetLayerVisible(GraphLayer.CrossSection, false);

            switch (ActiveViewMode)
            {
                case SolidViewMode.Area:
                    _graphRenderer.SetLayerVisible(GraphLayer.Area, true);
                    _graphRenderer.SetLayerVisible(GraphLayer.Solid, false);
                    _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, false);
                    break;
                case SolidViewMode.Solid:
                    _graphRenderer.SetLayerVisible(GraphLayer.Area, false);
                    _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, false);
                    _graphRenderer.SetLayerVisible(GraphLayer.Solid, true);
                    break;
                case SolidViewMode.Disks:
                    _graphRenderer.SetLayerVisible(GraphLayer.Area, false);
                    _graphRenderer.SetLayerVisible(GraphLayer.Solid, false);
                    var error = _graphRenderer.SetDiskCount(DiskCount);
                    if (!string.IsNullOrEmpty(error))
                    {
                        ShowFeedback(error);
                        _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, false);
                    }
                    else
                    {
                        _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, true);
                    }
                    break;
            }
        }

        private void UpdateAxisCardsUI()
        {
            SetClass(_cardOx, AxisSelectedClass, SelectedAxis == RotationAxisOption.Ox);
            SetClass(_cardOy, AxisSelectedClass, SelectedAxis == RotationAxisOption.Oy);
        }

        private void UpdateDiskCountUI()
        {
            if (_diskCountLabel != null)
            {
                _diskCountLabel.text = $"Số đĩa: n = {DiskCount}";
            }

            if (_diskSliderFill != null)
            {
                var ratio = Mathf.InverseLerp(MinDiskCount, MaxDiskCount, DiskCount);
                _diskSliderFill.style.width = Length.Percent(ratio * 100f);
            }

            _btnMinus?.SetEnabled(DiskCount > MinDiskCount);
            _btnPlus?.SetEnabled(DiskCount < MaxDiskCount);
        }

        private void UpdateViewModeUI()
        {
            SetClass(_tabArea, SegmentActiveClass, ActiveViewMode == SolidViewMode.Area);
            SetClass(_tabSolid, SegmentActiveClass, ActiveViewMode == SolidViewMode.Solid);
            SetClass(_tabDisks, SegmentActiveClass, ActiveViewMode == SolidViewMode.Disks);

            var isDiskMode = ActiveViewMode == SolidViewMode.Disks;
            SetElementVisible(_diskControls, isDiskMode);
            SetElementVisible(_modeHintCard, !isDiskMode);

            if (!isDiskMode && _modeHintTitle != null && _modeHintDesc != null)
            {
                var subjectText = _hasMatchedPreset ? _activePreset.DisplayLabel : "y = f(x)";
                if (ActiveViewMode == SolidViewMode.Area)
                {
                    _modeHintTitle.text = "Quan sát miền phẳng";
                    _modeHintDesc.text = $"Đang tô miền phẳng của {subjectText} trên đoạn [a; b].";
                }
                else
                {
                    _modeHintTitle.text = "Quan sát khối tròn xoay";
                    _modeHintDesc.text = $"Đang hiển thị khối tròn xoay của {subjectText} quanh trục Ox.";
                }
            }
        }

        private void SetHeaderIcon(bool isMenuIcon)
        {
            if (_headerActionIcon == null)
            {
                return;
            }

            SetClass(_headerActionIcon, IconMenuClass, isMenuIcon);
            SetClass(_headerActionIcon, IconSettingsClass, !isMenuIcon);
        }

        private static void SetElementVisible(VisualElement element, bool visible)
        {
            SetClass(element, HiddenClass, !visible);
        }

        private static void SetClass(VisualElement element, string className, bool enabled)
        {
            if (element == null)
            {
                return;
            }

            if (enabled)
            {
                element.AddToClassList(className);
            }
            else
            {
                element.RemoveFromClassList(className);
            }
        }
    }
}
