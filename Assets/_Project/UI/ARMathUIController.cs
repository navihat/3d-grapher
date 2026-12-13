using System;
using Grapher.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Grapher.UI
{
    /// <summary>
    /// Điều khiển điều hướng các màn UI mẫu, luồng AR 3 bước và đồng bộ với các module Core.
    /// </summary>
    public class ARMathUIController : MonoBehaviour
    {
        public const int MinDiskCount = 4;
        public const int MaxDiskCount = 32;
        public const int DefaultDiskCount = 12;

        private static readonly string[] FlowScreenNames =
        {
            "screen-lesson-select",
            "screen-predict-1",
            "screen-predict-2",
            "screen-predict-3",
            "screen-scan-worksheet",
            "screen-select-axis",
            "screen-observe-graph",
            "screen-observe-regions",
            "screen-result",
            "screen-answer-details",
            "screen-ar-explore"
        };

        private static readonly string[] FlowNavigationButtonNames =
        {
            "mock-start-lesson",
            "mock-next-q1",
            "mock-next-q2",
            "mock-finish-prediction",
            "mock-scan-continue",
            "mock-axis-continue",
            "mock-next-observe",
            "mock-view-result",
            "mock-view-details",
            "mock-explore-ar",
            "mock-back-details"
        };

        private static readonly int[] FlowNavigationDestinations = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 9 };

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

        [Header("Cấu hình mặc định")]
        [SerializeField] private string _defaultExpression = "x";
        [SerializeField] private float _defaultA = 0f;
        [SerializeField] private float _defaultB = 2f;
        [SerializeField, Range(MinDiskCount, MaxDiskCount)] private int _defaultDiskCount = DefaultDiskCount;
        [SerializeField] private bool _autoAdvanceWhenTracked = true;

        private ITargetOrigin _targetOrigin;
        private IGraphRenderer _graphRenderer;
        private bool _hasDrawnGraph;
        private bool _wasTracked;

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

        private VisualElement[] _flowScreens;
        private Button[] _flowNavigationButtons;
        private Action[] _flowNavigationCallbacks;

        private EventCallback<ChangeEvent<int>> _sliderChangedCallback;

        public VisualElement Root => _root;
        public ARMathUIStep CurrentStep { get; private set; } = ARMathUIStep.ScanWorksheet;
        public RotationAxisOption SelectedAxis { get; private set; } = RotationAxisOption.Ox;
        public SolidViewMode ActiveViewMode { get; private set; } = SolidViewMode.Disks;
        public int DiskCount { get; private set; } = DefaultDiskCount;
        public bool IsScanning { get; private set; }
        public bool IsMenuOpen { get; private set; }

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

            BindFlowNavigation();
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

            if (_flowNavigationButtons != null && _flowNavigationCallbacks != null)
            {
                for (var i = 0; i < _flowNavigationButtons.Length; i++)
                {
                    if (_flowNavigationButtons[i] != null && _flowNavigationCallbacks[i] != null)
                    {
                        _flowNavigationButtons[i].clicked -= _flowNavigationCallbacks[i];
                    }
                }
            }

            _flowScreens = null;
            _flowNavigationButtons = null;
            _flowNavigationCallbacks = null;
            _root = null;
        }

        /// <summary>
        /// Đặt lại trạng thái về màn chọn bài và bước AR ban đầu.
        /// </summary>
        public void ResetState()
        {
            IsScanning = false;
            IsMenuOpen = false;
            SelectedAxis = RotationAxisOption.Ox;
            ActiveViewMode = SolidViewMode.Disks;
            DiskCount = Mathf.Clamp(_defaultDiskCount, MinDiskCount, MaxDiskCount);
            _hasDrawnGraph = false;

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
            if (_flowScreens != null)
            {
                ShowFlowScreen(0);
            }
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

            if (_headerTitle != null)
            {
                _headerTitle.text = "2 • Đồ thị & Chọn trục";
            }

            SetHeaderIcon(isMenuIcon: false);
            EnsureGraphDrawn();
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

            if (_headerTitle != null)
            {
                _headerTitle.text = "3 • Quan sát đồ thị 3D";
            }

            SetHeaderIcon(isMenuIcon: true);
            EnsureGraphDrawn();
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

        private void BindFlowNavigation()
        {
            _flowScreens = new VisualElement[FlowScreenNames.Length];
            for (var i = 0; i < FlowScreenNames.Length; i++)
            {
                _flowScreens[i] = RequireFlowElement<VisualElement>(FlowScreenNames[i]);
            }

            _flowNavigationButtons = new Button[FlowNavigationButtonNames.Length];
            _flowNavigationCallbacks = new Action[FlowNavigationButtonNames.Length];
            for (var i = 0; i < FlowNavigationButtonNames.Length; i++)
            {
                _flowNavigationButtons[i] = RequireFlowElement<Button>(FlowNavigationButtonNames[i]);
                var destinationIndex = FlowNavigationDestinations[i];
                _flowNavigationCallbacks[i] = () => ShowFlowScreen(destinationIndex);
                _flowNavigationButtons[i].clicked += _flowNavigationCallbacks[i];
            }
        }

        private T RequireFlowElement<T>(string elementName) where T : VisualElement
        {
            var element = _root.Q<T>(elementName);
            if (element == null)
            {
                throw new InvalidOperationException($"Không tìm thấy phần tử UI '{elementName}'.");
            }

            return element;
        }

        private void ShowFlowScreen(int screenIndex)
        {
            if (_flowScreens == null || screenIndex < 0 || screenIndex >= _flowScreens.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(screenIndex));
            }

            for (var i = 0; i < _flowScreens.Length; i++)
            {
                SetElementVisible(_flowScreens[i], i == screenIndex);
            }

            if (screenIndex == 6 || screenIndex == 7 || screenIndex == 10)
            {
                EnsureGraphDrawn();
                ApplyStep2Layers();
            }
            else
            {
                HideGraphLayers();
            }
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
                }
            }
            else if (CurrentStep != ARMathUIStep.ScanWorksheet)
            {
                ShowFeedback("Mất dấu phiếu bài tập, hãy đưa camera hướng về phiếu.");
            }
        }

        private void EnsureGraphDrawn()
        {
            if (_graphRenderer == null)
            {
                Debug.LogError("Không thể vẽ đồ thị WS-01 vì chưa gán GraphRenderer.", this);
                return;
            }

            if (_hasDrawnGraph)
            {
                return;
            }

            var parent = _targetOrigin != null ? _targetOrigin.OriginTransform : null;
            var error = _graphRenderer.Draw(_defaultExpression, _defaultA, _defaultB, parent);
            if (!string.IsNullOrEmpty(error))
            {
                ShowFeedback(error);
                Debug.LogError($"Không thể vẽ đồ thị WS-01: {error}", this);
                return;
            }

            _hasDrawnGraph = true;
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

        private void HideGraphLayers()
        {
            if (_graphRenderer == null)
            {
                return;
            }

            _graphRenderer.SetLayerVisible(GraphLayer.Curve, false);
            _graphRenderer.SetLayerVisible(GraphLayer.Area, false);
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
                if (ActiveViewMode == SolidViewMode.Area)
                {
                    _modeHintTitle.text = "Quan sát miền phẳng";
                    _modeHintDesc.text = "Đang tô miền phẳng giới hạn bởi đồ thị y = f(x) và trục Ox trên đoạn [a; b].";
                }
                else
                {
                    _modeHintTitle.text = "Quan sát khối tròn xoay";
                    _modeHintDesc.text = "Đang hiển thị khối tròn xoay khi quay miền phẳng quanh trục Ox.";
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
