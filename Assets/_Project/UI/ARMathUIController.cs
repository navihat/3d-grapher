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
        private const int QuestionCount = 3;

        private static readonly int[] CorrectAnswerIndexes = { 1, 3, 0 };
        private static readonly int[] AnswerOptionCounts = { 3, 4, 4 };

        private static readonly string[] FlowScreenNames =
        {
            "screen-lesson-select",
            "screen-predict-1",
            "screen-predict-2",
            "screen-predict-3",
            "screen-scan-worksheet",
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
            "mock-next-observe",
            "mock-view-result",
            "mock-view-details",
            "mock-explore-ar",
            "mock-back-details"
        };

        private static readonly int[] FlowNavigationDestinations = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 0 };

        private const string HiddenClass = "hidden";
        private const string AxisSelectedClass = "axis-card--selected";
        private const string SegmentActiveClass = "segment-btn--active";
        private const string ExploreTabActiveClass = "explore-tab-active";
        private const string IconSettingsClass = "icon-settings";
        private const string IconMenuClass = "icon-menu";
        private const string LessonSelectedClass = "lesson-card--selected";
        private const string AnswerSelectedClass = "answer-option--selected";
        private const string AnswerReviewCorrectClass = "answer-review--correct";
        private const string AnswerReviewIncorrectClass = "answer-review--incorrect";
        private const string AnswerReviewUnansweredClass = "answer-review--unanswered";
        private const string DetailStatusCorrectClass = "detail-result-status--correct";
        private const string DetailStatusIncorrectClass = "detail-result-status--incorrect";
        private const string FlowAxisSelectedClass = "axis-preview-card--selected";
        private const string Ws01TargetId = "WS-01";
        private const int FlowScanScreenIndex = 4;
        private const int FlowGraphScreenIndex = 5;
        private const int FlowRegionsScreenIndex = 6;
        private const int FlowResultScreenIndex = 7;
        private const int FlowDetailsScreenIndex = 8;
        private const int FlowExploreScreenIndex = 9;

        [Header("UI Toolkit")]
        [SerializeField] private UIDocument _uiDocument;

        [Header("Module Dependencies (Core Interfaces)")]
        [Tooltip("Component cài đặt ITargetOrigin (ví dụ TargetOrigin)")]
        [SerializeField] private MonoBehaviour _targetOriginSource;
        [Tooltip("Component cài đặt IGraphRenderer (ví dụ GraphRenderer)")]
        [SerializeField] private MonoBehaviour _graphRendererSource;

        [Header("Cấu hình mặc định")]
        [SerializeField] private string _defaultExpression = "sin(x)";
        [SerializeField] private float _defaultA = 0f;
        [SerializeField] private float _defaultB = 6.283185f;
        [SerializeField, Range(MinDiskCount, MaxDiskCount)] private int _defaultDiskCount = DefaultDiskCount;
        [SerializeField] private bool _autoAdvanceWhenTracked = true;

        private ITargetOrigin _targetOrigin;
        private IGraphRenderer _graphRenderer;
        private bool _hasDrawnGraph;
        private bool _hasScannedSelectedWorksheet;
        private bool _flowAxisConfirmed;
        private bool _wasTracked;
        private bool _hasStarted;
        private string _selectedWorksheetId;
        private string _selectedExpression;
        private float _selectedA;
        private float _selectedB;
        private int _currentFlowScreenIndex;
        private readonly int[] _selectedAnswerIndexes = { -1, -1, -1 };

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
        private Button _lesson1Button;
        private Button _lesson2Button;
        private Button _lesson3Button;
        private Label _flowScanStatus;
        private Button _flowAxisOxButton;
        private Button _flowAxisOyButton;
        private Button _flowNextObserveButton;
        private Button _exploreTabAreaButton;
        private Button _exploreTabGraphButton;
        private Button _exploreTabDisksButton;
        private VisualElement _exploreDiskControls;
        private SliderInt _exploreDiskSlider;
        private Label _exploreDiskLabel;
        private int _activeExploreTabIndex = 1;
        private Button[][] _answerOptionButtons;
        private Action[][] _answerOptionCallbacks;
        private Label[] _detailStatusLabels;
        private VisualElement[] _detailReviewElements;
        private Label[] _detailSelectedLabels;
        private Label[] _detailCorrectLabels;
        private Label[] _detailLetterLabels;
        private Label[] _detailIconLabels;
        private Label _resultScoreLabel;
        private Label _resultMessageLabel;

        private EventCallback<ChangeEvent<int>> _sliderChangedCallback;

        public VisualElement Root => _root;
        public ARMathUIStep CurrentStep { get; private set; } = ARMathUIStep.ScanWorksheet;
        public RotationAxisOption SelectedAxis { get; private set; } = RotationAxisOption.Ox;
        public SolidViewMode ActiveViewMode { get; private set; } = SolidViewMode.Disks;
        public int DiskCount { get; private set; } = DefaultDiskCount;
        public bool IsScanning { get; private set; }
        public bool IsMenuOpen { get; private set; }
        public string SelectedWorksheetId => _selectedWorksheetId;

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
            if (_hasStarted)
            {
                BindUiDocument();
            }
        }

        private void Start()
        {
            _hasStarted = true;
            BindUiDocument();
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void BindUiDocument()
        {
            if (_uiDocument != null && _uiDocument.rootVisualElement != null)
            {
                Bind(_uiDocument.rootVisualElement);
            }
        }

        private void Update()
        {
            if (_targetOrigin == null)
            {
                return;
            }

            var isTracked = IsSelectedWorksheetTracked;
            if (isTracked != _wasTracked)
            {
                _wasTracked = isTracked;
                HandleTrackingChanged(isTracked);
            }
        }

        /// <summary>
        /// Gán dependency qua code (hữu ích cho khởi tạo runtime hoặc unit test).
        /// </summary>
        public void SetDependencies(ITargetOrigin targetOrigin, IGraphRenderer graphRenderer)
        {
            _targetOrigin = targetOrigin;
            _graphRenderer = graphRenderer;
            _wasTracked = IsSelectedWorksheetTracked;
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
            _resultScoreLabel = RequireFlowElement<Label>("result-score");
            _resultMessageLabel = RequireFlowElement<Label>("result-message");
            _detailStatusLabels = new Label[QuestionCount];
            _detailReviewElements = new VisualElement[QuestionCount];
            _detailSelectedLabels = new Label[QuestionCount];
            _detailCorrectLabels = new Label[QuestionCount];
            _detailLetterLabels = new Label[QuestionCount];
            _detailIconLabels = new Label[QuestionCount];
            for (var questionIndex = 0; questionIndex < QuestionCount; questionIndex++)
            {
                var questionNumber = questionIndex + 1;
                _detailStatusLabels[questionIndex] = RequireFlowElement<Label>($"detail-q{questionNumber}-status");
                _detailReviewElements[questionIndex] = RequireFlowElement<VisualElement>($"detail-q{questionNumber}-review");
                _detailSelectedLabels[questionIndex] = RequireFlowElement<Label>($"detail-q{questionNumber}-selected");
                _detailCorrectLabels[questionIndex] = RequireFlowElement<Label>($"detail-q{questionNumber}-correct");
                _detailLetterLabels[questionIndex] = RequireFlowElement<Label>($"detail-q{questionNumber}-letter");
                _detailIconLabels[questionIndex] = RequireFlowElement<Label>($"detail-q{questionNumber}-icon");
            }

            BindFlowNavigation();
            BindAnswerOptions();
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
            if (_lesson1Button != null) _lesson1Button.clicked -= HandleLesson1Selected;
            if (_lesson2Button != null) _lesson2Button.clicked -= HandleUnsupportedLessonSelected;
            if (_lesson3Button != null) _lesson3Button.clicked -= HandleUnsupportedLessonSelected;
            if (_flowAxisOxButton != null) _flowAxisOxButton.clicked -= HandleFlowAxisOxClicked;
            if (_exploreTabAreaButton != null) _exploreTabAreaButton.clicked -= HandleExploreAreaClicked;
            if (_exploreTabGraphButton != null) _exploreTabGraphButton.clicked -= HandleExploreGraphClicked;
            if (_exploreTabDisksButton != null) _exploreTabDisksButton.clicked -= HandleExploreDisksClicked;
            _exploreDiskSlider?.UnregisterValueChangedCallback(HandleExploreDiskSliderChanged);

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

            if (_answerOptionButtons != null && _answerOptionCallbacks != null)
            {
                for (var questionIndex = 0; questionIndex < _answerOptionButtons.Length; questionIndex++)
                {
                    for (var answerIndex = 0; answerIndex < _answerOptionButtons[questionIndex].Length; answerIndex++)
                    {
                        _answerOptionButtons[questionIndex][answerIndex].clicked -=
                            _answerOptionCallbacks[questionIndex][answerIndex];
                    }
                }
            }

            _flowScreens = null;
            _flowNavigationButtons = null;
            _flowNavigationCallbacks = null;
            _answerOptionButtons = null;
            _answerOptionCallbacks = null;
            _lesson1Button = null;
            _lesson2Button = null;
            _lesson3Button = null;
            _flowScanStatus = null;
            _flowAxisOxButton = null;
            _flowAxisOyButton = null;
            _flowNextObserveButton = null;
            _exploreTabAreaButton = null;
            _exploreTabGraphButton = null;
            _exploreTabDisksButton = null;
            _exploreDiskControls = null;
            _exploreDiskSlider = null;
            _exploreDiskLabel = null;
            _detailStatusLabels = null;
            _detailReviewElements = null;
            _detailSelectedLabels = null;
            _detailCorrectLabels = null;
            _detailLetterLabels = null;
            _detailIconLabels = null;
            _resultScoreLabel = null;
            _resultMessageLabel = null;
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
            _hasScannedSelectedWorksheet = false;
            ResetFlowAxisSelection();
            _selectedWorksheetId = null;
            _selectedExpression = null;
            _selectedA = 0f;
            _selectedB = 0f;
            ResetAnswerSelections();
            _lesson1Button?.RemoveFromClassList(LessonSelectedClass);
            _lesson2Button?.RemoveFromClassList(LessonSelectedClass);
            _lesson3Button?.RemoveFromClassList(LessonSelectedClass);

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
            IsScanning = false;
            _hasScannedSelectedWorksheet = false;
            ResetFlowAxisSelection();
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
            if (EnsureGraphDrawn())
            {
                ApplyStep2Layers();
            }
            else
            {
                HideGraphLayers();
            }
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
            if (EnsureGraphDrawn())
            {
                UpdateDiskCountUI();
                UpdateViewModeUI();
                ApplyStep3Layers();
            }
            else
            {
                HideGraphLayers();
            }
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

            if (_exploreDiskSlider != null && _exploreDiskSlider.value != clamped)
            {
                _exploreDiskSlider.SetValueWithoutNotify(clamped);
            }

            if (_exploreDiskLabel != null)
            {
                _exploreDiskLabel.text = $"Số đĩa: n = {DiskCount}";
            }

            UpdateDiskCountUI();

            var isFlowExploreDisks = _currentFlowScreenIndex == 9 && _activeExploreTabIndex == 2;
            var isLegacyDisks = CurrentStep == ARMathUIStep.ExploreSolid && ActiveViewMode == SolidViewMode.Disks;
            if ((isFlowExploreDisks || isLegacyDisks) && _graphRenderer != null)
            {
                if (_targetOrigin != null && !IsSelectedWorksheetTracked)
                {
                    ShowFeedback("Mất dấu phiếu bài tập, hãy đưa camera hướng về phiếu.");
                    return;
                }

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

            if (!HasSelectedWs01)
            {
                ShowFeedback("Hãy chọn Bài 1 (WS-01) trước khi quét phiếu.");
                return;
            }

            IsScanning = true;
            if (_scanHintText != null)
            {
                _scanHintText.text = "Đang tìm mã trên phiếu...";
            }

            if (IsSelectedWorksheetTracked)
            {
                CompleteSelectedWorksheetScan();
            }
            else
            {
                ShowFeedback("Chưa nhận diện WS-01. Hãy đưa đúng phiếu vào vùng camera.");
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

            if (!_hasScannedSelectedWorksheet)
            {
                ShowFeedback("Hãy quét đúng marker WS-01 trước khi tiếp tục.");
                return;
            }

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
                var buttonName = FlowNavigationButtonNames[i];
                _flowNavigationButtons[i] = RequireFlowElement<Button>(buttonName);
                var destinationIndex = FlowNavigationDestinations[i];
                _flowNavigationCallbacks[i] = buttonName switch
                {
                    "mock-start-lesson" => HandleStartLessonFlow,
                    "mock-scan-continue" => HandleFlowScanContinue,
                    "mock-next-observe" => HandleFlowAxisContinue,
                    _ => () => ShowFlowScreen(destinationIndex)
                };
                _flowNavigationButtons[i].clicked += _flowNavigationCallbacks[i];
            }

            _lesson1Button = RequireFlowElement<Button>("mock-lesson-1");
            _lesson2Button = RequireFlowElement<Button>("mock-lesson-2");
            _lesson3Button = RequireFlowElement<Button>("mock-lesson-3");
            _flowScanStatus = RequireFlowElement<Label>("scan-status-text");
            _lesson1Button.clicked += HandleLesson1Selected;
            _lesson2Button.clicked += HandleUnsupportedLessonSelected;
            _lesson3Button.clicked += HandleUnsupportedLessonSelected;
            _flowAxisOxButton = RequireFlowElement<Button>("flow-axis-ox");
            _flowAxisOyButton = RequireFlowElement<Button>("flow-axis-oy");
            _flowNextObserveButton = RequireFlowElement<Button>("mock-next-observe");
            _flowAxisOxButton.clicked += HandleFlowAxisOxClicked;
            _flowAxisOyButton.SetEnabled(false);
            _flowNextObserveButton.SetEnabled(false);

            _exploreTabAreaButton = RequireFlowElement<Button>("mock-tab-whole");
            _exploreTabGraphButton = RequireFlowElement<Button>("mock-tab-top");
            _exploreTabDisksButton = RequireFlowElement<Button>("mock-tab-bottom");
            _exploreTabAreaButton.clicked += HandleExploreAreaClicked;
            _exploreTabGraphButton.clicked += HandleExploreGraphClicked;
            _exploreTabDisksButton.clicked += HandleExploreDisksClicked;
            _exploreDiskControls = RequireFlowElement<VisualElement>("explore-disk-controls");
            _exploreDiskSlider = RequireFlowElement<SliderInt>("explore-disk-slider");
            _exploreDiskLabel = RequireFlowElement<Label>("explore-disk-label");
            _exploreDiskSlider.lowValue = MinDiskCount;
            _exploreDiskSlider.highValue = MaxDiskCount;
            _exploreDiskSlider.SetValueWithoutNotify(DiskCount);
            _exploreDiskSlider.RegisterValueChangedCallback(HandleExploreDiskSliderChanged);
            UpdateExploreTabUI();
        }

        private void BindAnswerOptions()
        {
            _answerOptionButtons = new Button[QuestionCount][];
            _answerOptionCallbacks = new Action[QuestionCount][];

            for (var questionIndex = 0; questionIndex < QuestionCount; questionIndex++)
            {
                _answerOptionButtons[questionIndex] = new Button[AnswerOptionCounts[questionIndex]];
                _answerOptionCallbacks[questionIndex] = new Action[AnswerOptionCounts[questionIndex]];

                for (var answerIndex = 0; answerIndex < AnswerOptionCounts[questionIndex]; answerIndex++)
                {
                    var question = questionIndex;
                    var answer = answerIndex;
                    var optionName = $"mock-q{question + 1}-{(char)('a' + answer)}";
                    var button = RequireFlowElement<Button>(optionName);
                    Action callback = () => SelectAnswer(question, answer);
                    _answerOptionButtons[questionIndex][answerIndex] = button;
                    _answerOptionCallbacks[questionIndex][answerIndex] = callback;
                    button.clicked += callback;
                }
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

            _currentFlowScreenIndex = screenIndex;
            if (screenIndex == 0)
            {
                _graphRenderer?.Clear();
            }
            else if (screenIndex == 9)
            {
                ApplyExploreModeToGraph();
            }

            if (screenIndex == FlowScanScreenIndex)
            {
                IsScanning = false;
                SetFlowScanStatus("Đưa phiếu WS-01 vào vùng camera rồi nhấn Bắt đầu quét.");
            }
            else if (screenIndex == FlowResultScreenIndex)
            {
                UpdateAnswerSummary();
            }
            else if (screenIndex == FlowDetailsScreenIndex)
            {
                UpdateAnswerDetails();
            }

            if (screenIndex == FlowGraphScreenIndex || screenIndex == FlowRegionsScreenIndex || screenIndex == FlowExploreScreenIndex)
            {
                if (_hasScannedSelectedWorksheet && EnsureGraphDrawn())
                {
                    if (_flowAxisConfirmed)
                    {
                        ApplyFlowSolidLayers();
                    }
                    else if (screenIndex != FlowRegionsScreenIndex)
                    {
                        ApplyStep2Layers();
                    }
                    else
                    {
                        HideGraphLayers();
                    }
                }
                else
                {
                    HideGraphLayers();
                }
            }
            else
            {
                HideGraphLayers();
            }
        }

        private void HandleLesson1Selected()
        {
            ButtonFeedbackRequested?.Invoke();
            _selectedWorksheetId = Ws01TargetId;
            _selectedExpression = _defaultExpression;
            _selectedA = _defaultA;
            _selectedB = _defaultB;
            _hasDrawnGraph = false;
            _hasScannedSelectedWorksheet = false;
            ResetFlowAxisSelection();
            ResetAnswerSelections();
            IsScanning = false;
            _lesson1Button?.AddToClassList(LessonSelectedClass);
            _lesson2Button?.RemoveFromClassList(LessonSelectedClass);
            _lesson3Button?.RemoveFromClassList(LessonSelectedClass);
            _graphRenderer?.Clear();
            HideGraphLayers();
            ClearFeedback();
        }

        private void HandleUnsupportedLessonSelected()
        {
            ButtonFeedbackRequested?.Invoke();
            _selectedWorksheetId = null;
            _selectedExpression = null;
            _hasDrawnGraph = false;
            _hasScannedSelectedWorksheet = false;
            IsScanning = false;
            _lesson1Button?.RemoveFromClassList(LessonSelectedClass);
            _lesson2Button?.RemoveFromClassList(LessonSelectedClass);
            _lesson3Button?.RemoveFromClassList(LessonSelectedClass);
            _graphRenderer?.Clear();
            HideGraphLayers();
            ShowFeedback("Hiện tại ứng dụng chỉ hỗ trợ Bài 1 (WS-01).");
        }

        private void HandleStartLessonFlow()
        {
            if (!HasSelectedWs01)
            {
                ShowFeedback("Hãy chọn Bài 1 (WS-01) trước khi bắt đầu.");
                return;
            }

            ClearFeedback();
            ShowFlowScreen(1);
        }

        private void HandleFlowScanContinue()
        {
            if (!HasSelectedWs01)
            {
                ShowFeedback("Chưa chọn bài tập. Hãy quay lại và chọn Bài 1 (WS-01).");
                return;
            }

            IsScanning = true;
            SetFlowScanStatus("Đang tìm marker WS-01...");
            if (IsSelectedWorksheetTracked)
            {
                CompleteSelectedWorksheetScan();
            }
            else
            {
                ShowFeedback("Chưa nhận diện WS-01. Hãy đưa đúng phiếu vào vùng camera.");
            }
        }

        private void HandleFlowAxisContinue()
        {
            if (!_hasScannedSelectedWorksheet)
            {
                ShowFeedback("Hãy quét đúng marker WS-01 trước khi xem đồ thị.");
                return;
            }

            if (!_flowAxisConfirmed)
            {
                ShowFeedback("Hãy chọn trục Ox để tiếp tục.");
                return;
            }

            ShowFlowScreen(FlowRegionsScreenIndex);
        }

        private void HandleExploreAreaClicked() => SelectExploreMode(0);
        private void HandleExploreGraphClicked() => SelectExploreMode(1);
        private void HandleExploreDisksClicked() => SelectExploreMode(2);

        private void SelectExploreMode(int tabIndex)
        {
            _activeExploreTabIndex = tabIndex;
            UpdateExploreTabUI();
            ApplyExploreModeToGraph();
        }

        private void HandleExploreDiskSliderChanged(ChangeEvent<int> evt)
        {
            SetDiskCount(evt.newValue);
            if (_exploreDiskLabel != null)
            {
                _exploreDiskLabel.text = $"Số đĩa: n = {DiskCount}";
            }
        }

        private void UpdateExploreTabUI()
        {
            SetClass(_exploreTabAreaButton, ExploreTabActiveClass, _activeExploreTabIndex == 0);
            SetClass(_exploreTabGraphButton, ExploreTabActiveClass, _activeExploreTabIndex == 1);
            SetClass(_exploreTabDisksButton, ExploreTabActiveClass, _activeExploreTabIndex == 2);

            var isDisks = _activeExploreTabIndex == 2;
            SetElementVisible(_exploreDiskControls, isDisks);
            if (_exploreDiskLabel != null)
            {
                _exploreDiskLabel.text = $"Số đĩa: n = {DiskCount}";
            }
            _exploreDiskSlider?.SetValueWithoutNotify(DiskCount);
        }

        private void ApplyExploreModeToGraph()
        {
            if (_graphRenderer == null)
            {
                return;
            }

            _graphRenderer.SetLayerVisible(GraphLayer.Curve, true);
            _graphRenderer.SetLayerVisible(GraphLayer.CrossSection, false);

            switch (_activeExploreTabIndex)
            {
                case 0: // Miền
                    _graphRenderer.SetLayerVisible(GraphLayer.Area, true);
                    _graphRenderer.SetLayerVisible(GraphLayer.Solid, false);
                    _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, false);
                    break;
                case 1: // Khối
                    _graphRenderer.SetLayerVisible(GraphLayer.Area, false);
                    _graphRenderer.SetLayerVisible(GraphLayer.Solid, true);
                    _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, false);
                    break;
                case 2: // Đĩa
                    _graphRenderer.SetLayerVisible(GraphLayer.Area, false);
                    _graphRenderer.SetLayerVisible(GraphLayer.Solid, false);
                    var error = _graphRenderer.SetDiskCount(DiskCount);
                    if (!string.IsNullOrEmpty(error))
                    {
                        _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, false);
                        ShowFeedback(error);
                    }
                    else
                    {
                        _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, true);
                    }
                    break;
            }
        }

        private void HandleFlowAxisOxClicked()
        {
            if (!_hasScannedSelectedWorksheet)
            {
                ShowFeedback("Hãy quét đúng marker WS-01 trước khi chọn trục quay.");
                return;
            }

            ButtonFeedbackRequested?.Invoke();
            SelectAxis(RotationAxisOption.Ox);
            _flowAxisConfirmed = true;
            _flowAxisOxButton?.AddToClassList(FlowAxisSelectedClass);
            _flowNextObserveButton?.SetEnabled(true);
            ClearFeedback();
            ApplyFlowSolidLayers();
        }

        private void ResetFlowAxisSelection()
        {
            _flowAxisConfirmed = false;
            _flowAxisOxButton?.RemoveFromClassList(FlowAxisSelectedClass);
            _flowNextObserveButton?.SetEnabled(false);
        }

        private bool HasSelectedWs01 =>
            string.Equals(_selectedWorksheetId, Ws01TargetId, StringComparison.OrdinalIgnoreCase);

        private bool IsSelectedWorksheetTracked =>
            HasSelectedWs01
            && _targetOrigin != null
            && _targetOrigin.IsTracked
            && string.Equals(_targetOrigin.TargetId, _selectedWorksheetId, StringComparison.OrdinalIgnoreCase);

        private void SetFlowScanStatus(string message)
        {
            if (_flowScanStatus != null)
            {
                _flowScanStatus.text = message;
            }
        }

        private void SelectAnswer(int questionIndex, int answerIndex)
        {
            _selectedAnswerIndexes[questionIndex] = answerIndex;
            for (var optionIndex = 0; optionIndex < _answerOptionButtons[questionIndex].Length; optionIndex++)
            {
                SetClass(
                    _answerOptionButtons[questionIndex][optionIndex],
                    AnswerSelectedClass,
                    optionIndex == answerIndex);
            }
        }

        private void ResetAnswerSelections()
        {
            for (var questionIndex = 0; questionIndex < QuestionCount; questionIndex++)
            {
                _selectedAnswerIndexes[questionIndex] = -1;
                if (_answerOptionButtons == null)
                {
                    continue;
                }

                for (var answerIndex = 0; answerIndex < _answerOptionButtons[questionIndex].Length; answerIndex++)
                {
                    SetClass(_answerOptionButtons[questionIndex][answerIndex], AnswerSelectedClass, false);
                }
            }

            UpdateAnswerSummary();
            UpdateAnswerDetails();
        }

        private void UpdateAnswerSummary()
        {
            var answeredCount = 0;
            var correctCount = 0;
            for (var questionIndex = 0; questionIndex < QuestionCount; questionIndex++)
            {
                var answerIndex = _selectedAnswerIndexes[questionIndex];
                if (answerIndex < 0)
                {
                    continue;
                }

                answeredCount++;
                if (answerIndex == CorrectAnswerIndexes[questionIndex])
                {
                    correctCount++;
                }
            }

            if (_resultScoreLabel != null)
            {
                _resultScoreLabel.text = $"{correctCount}/{QuestionCount}";
            }

            if (_resultMessageLabel != null)
            {
                _resultMessageLabel.text = $"{answeredCount}/{QuestionCount} câu đã trả lời.";
            }
        }

        private void UpdateAnswerDetails()
        {
            if (_detailReviewElements == null || _answerOptionButtons == null)
            {
                return;
            }

            for (var questionIndex = 0; questionIndex < QuestionCount; questionIndex++)
            {
                var selectedAnswerIndex = _selectedAnswerIndexes[questionIndex];
                var correctAnswerIndex = CorrectAnswerIndexes[questionIndex];
                var correctButton = _answerOptionButtons[questionIndex][correctAnswerIndex];
                var correctLetter = correctButton.Q<Label>(className: "answer-letter").text;
                var correctText = correctButton.Q<Label>(className: "answer-text").text;
                _detailCorrectLabels[questionIndex].text = $"Đáp án đúng: {correctLetter} — {correctText}";

                var review = _detailReviewElements[questionIndex];
                SetClass(review, AnswerReviewCorrectClass, selectedAnswerIndex == correctAnswerIndex);
                SetClass(review, AnswerReviewIncorrectClass, selectedAnswerIndex >= 0 && selectedAnswerIndex != correctAnswerIndex);
                SetClass(review, AnswerReviewUnansweredClass, selectedAnswerIndex < 0);
                SetClass(_detailStatusLabels[questionIndex], DetailStatusCorrectClass, selectedAnswerIndex == correctAnswerIndex);
                SetClass(_detailStatusLabels[questionIndex], DetailStatusIncorrectClass, selectedAnswerIndex >= 0 && selectedAnswerIndex != correctAnswerIndex);

                if (selectedAnswerIndex < 0)
                {
                    _detailStatusLabels[questionIndex].text = "Chưa trả lời";
                    _detailLetterLabels[questionIndex].text = "—";
                    _detailSelectedLabels[questionIndex].text = "Bạn chưa chọn đáp án.";
                    _detailIconLabels[questionIndex].text = "—";
                    continue;
                }

                var selectedButton = _answerOptionButtons[questionIndex][selectedAnswerIndex];
                var selectedLetter = selectedButton.Q<Label>(className: "answer-letter").text;
                var selectedText = selectedButton.Q<Label>(className: "answer-text").text;
                var isCorrect = selectedAnswerIndex == correctAnswerIndex;
                _detailStatusLabels[questionIndex].text = isCorrect ? "Chính xác!" : "Chưa chính xác";
                _detailLetterLabels[questionIndex].text = selectedLetter;
                _detailSelectedLabels[questionIndex].text = $"Bạn chọn: {selectedText}";
                _detailIconLabels[questionIndex].text = isCorrect ? "✓" : "✕";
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

            if (!EnsureGraphDrawn())
            {
                HideGraphLayers();
                return;
            }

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
                if (IsScanning && _autoAdvanceWhenTracked)
                {
                    CompleteSelectedWorksheetScan();
                    return;
                }

                if (_currentFlowScreenIndex == 9)
                {
                    ClearFeedback();
                    ApplyExploreModeToGraph();
                }
                else if (_currentFlowScreenIndex == FlowGraphScreenIndex || _currentFlowScreenIndex == FlowRegionsScreenIndex)
                {
                    ClearFeedback();
                    _graphRenderer?.SetLayerVisible(GraphLayer.Curve, true);
                    _graphRenderer?.SetLayerVisible(GraphLayer.Area, true);
                }
                else if (CurrentStep != ARMathUIStep.ScanWorksheet)
                {
                    ClearFeedback();
                }
            }
            else if (_currentFlowScreenIndex >= FlowGraphScreenIndex || CurrentStep != ARMathUIStep.ScanWorksheet)
            {
                ShowFeedback("Mất dấu phiếu bài tập, hãy đưa camera hướng về phiếu.");
            }
        }

        private void CompleteSelectedWorksheetScan()
        {
            if (!IsScanning || !IsSelectedWorksheetTracked)
            {
                return;
            }

            if (!DrawSelectedGraph())
            {
                IsScanning = false;
                return;
            }

            _hasScannedSelectedWorksheet = true;
            IsScanning = false;
            ClearFeedback();
            SetFlowScanStatus("Đã nhận diện marker WS-01.");
            HideGraphLayers();

            if (_flowScreens != null && _currentFlowScreenIndex == FlowScanScreenIndex)
            {
                ShowFlowScreen(FlowGraphScreenIndex);
            }
            else if (CurrentStep == ARMathUIStep.ScanWorksheet)
            {
                ShowStep2();
            }
        }

        private bool DrawSelectedGraph()
        {
            if (!HasSelectedWs01)
            {
                ShowFeedback("Chưa chọn cấu hình đồ thị WS-01.");
                return false;
            }

            if (_graphRenderer == null)
            {
                Debug.LogError("Không thể vẽ đồ thị WS-01 vì chưa gán GraphRenderer.", this);
                ShowFeedback("Không thể vẽ đồ thị vì chưa gán GraphRenderer.");
                return false;
            }

            if (_targetOrigin == null)
            {
                ShowFeedback("Không tìm thấy nguồn gốc tọa độ của marker WS-01.");
                return false;
            }

            var error = _graphRenderer.Draw(_selectedExpression, _selectedA, _selectedB, _targetOrigin.OriginTransform);
            if (!string.IsNullOrEmpty(error))
            {
                ShowFeedback(error);
                Debug.LogError($"Không thể vẽ đồ thị WS-01: {error}", this);
                return false;
            }

            _hasDrawnGraph = true;
            return true;
        }

        private bool EnsureGraphDrawn()
        {
            if (!_hasScannedSelectedWorksheet)
            {
                ShowFeedback("Hãy quét đúng marker WS-01 trước khi hiển thị đồ thị.");
                return false;
            }

            if (_hasDrawnGraph)
            {
                return true;
            }

            return DrawSelectedGraph();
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

        private void ApplyFlowSolidLayers()
        {
            if (_graphRenderer == null)
            {
                return;
            }

            _graphRenderer.SetLayerVisible(GraphLayer.Curve, true);
            _graphRenderer.SetLayerVisible(GraphLayer.Area, false);
            _graphRenderer.SetLayerVisible(GraphLayer.Solid, true);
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
