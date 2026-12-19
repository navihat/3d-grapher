using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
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
        private static readonly int[] AnswerOptionCounts = { 4, 4, 4 };

        private sealed class LessonConfig
        {
            public string TargetId;
            public string Expression;
            public string LowerExpression;
            public AxesSpec Axes;
            public float A;
            public float B;
            public string[] QuestionTexts;
            public string[] FormulaTexts;
            public string[] FormulaCaptions;
            public string[][] AnswerOptions;
            public int[] CorrectIndexes;
            public string ObserveGraphTitle;
            public string ObserveGraphDomain;
            public string ObserveGraphNote;
            public string ObserveRegionsNote;
            public string ResultFormula;
            public string ExploreNote;
        }

        private static readonly LessonConfig[] Lessons =
        {
            new LessonConfig
            {
                TargetId = Ws01TargetId,
                Expression = "sin(x)",
                // x_axis_range, y_axis_range trong Worksheets/source/config/exercises.json; Oz = 0,9 × |y| lớn nhất
                Axes = new AxesSpec(-0.6f, 7f, -1.5f, 1.6f, 1.44f,
                    new[] { 1.5707964f, 3.1415927f, 4.712389f, 6.2831855f }, new[] { -1f, 1f }, new[] { 0.5f, 1f }),
                A = 0f,
                B = 6.283185f,
                QuestionTexts = new[]
                {
                    "Bạn học sinh tính ∫₀²π sin x dx = [−cos x]₀²π = 0 rồi kết luận diện tích S = 0. Nhận xét nào đúng?",
                    "Gọi S₁ là diện tích phần miền nằm trên trục Ox. Diện tích S của cả miền bằng bao nhiêu?",
                    "Trên [0, 2π], hai phần đồ thị đối xứng qua (π, 0) làm ∫₀²π sin x dx = 0, nhưng diện tích S ≠ 0 vì:"
                },
                FormulaTexts = new[] { "∫₀²π sin x dx = [−cos x]₀²π = 0", "y = sin x,  x ∈ [0, 2π]", "S = 2S₁" },
                FormulaCaptions = new[]
                {
                    "y = sin x, trục hoành, x = 0, x = 2π",
                    "S₁ là diện tích phần miền nằm trên trục Ox",
                    "Tích phân có dấu có thể triệt tiêu, còn diện tích cộng độ lớn các miền"
                },
                AnswerOptions = new[]
                {
                    new[]
                    {
                        "Đúng, vì tích phân bằng 0.",
                        "Sai, vì diện tích S > 0.",
                        "Sai, vì diện tích S < 0.",
                        "Chưa đủ điều kiện kết luận."
                    },
                    new[] { "0", "½S₁", "S₁", "2S₁" },
                    new[]
                    {
                        "Diện tích luôn cộng giá trị dương.",
                        "Phần dưới Ox không tính diện tích.",
                        "Tích phân chỉ đúng trên [0, π].",
                        "Hai phần có độ rộng khác nhau."
                    }
                },
                CorrectIndexes = new[] { 1, 3, 0 },
                ObserveGraphTitle = "y = sin x",
                ObserveGraphDomain = "x ∈ [0, 2π]",
                ObserveGraphNote = "Đồ thị cắt Ox tại x = π. Hai miền nằm hai phía của trục hoành.",
                ObserveRegionsNote = "Tại x = π/2 và x = 3π/2, hai phần miền có độ lớn bằng nhau nhưng nằm khác phía trục Ox.",
                ResultFormula = "V = π ∫₀²π sin²(x) dx = π²",
                ExploreNote = "Chạm vào các chế độ Miền, Khối, Đĩa để quan sát mô hình AR."
            },
            new LessonConfig
            {
                TargetId = Ws02TargetId,
                Axes = new AxesSpec(-0.5f, 2.6f, -0.5f, 1.5f, 1.35f,
                    new[] { 1f, 2f }, new[] { 1f }, new[] { 0.5f, 1f }),
                Expression = "2*x-x*x",
                A = 0f,
                B = 2f,
                QuestionTexts = new[]
                {
                    "Khi quay miền dưới y = 2x-x² trên [0,2] quanh trục Ox, hình khối tròn xoay có đặc điểm nào?",
                    "Tại vị trí x ∈ [0,2], bán kính R(x) hoặc diện tích mặt cắt S(x) của khối tròn xoay là:",
                    "Lỗi phổ biến nhất khi tính thể tích khối tròn xoay này là gì?"
                },
                FormulaTexts = new[] { "y = 2x-x²", "R(x) = ?,  S(x) = ?", "S(x) = πR²" },
                FormulaCaptions = new[]
                {
                    "x ∈ [0,2]",
                    "Mặt cắt vuông góc với trục Ox",
                    "Lưu ý công thức tính thể tích khối tròn xoay"
                },
                AnswerOptions = new[]
                {
                    new[]
                    {
                        "Hình nón.",
                        "Hình trụ.",
                        "Thắt ở giữa (đồng hồ cát).",
                        "Phình ở giữa, nhọn hai đầu."
                    },
                    new[]
                    {
                        "R(x) = 2x, S(x) = π(2x)²",
                        "R(x) = 2x-x², S(x) = π(2x-x²)²",
                        "R(x) = x², S(x) = πx⁴",
                        "R(x) = 2-x, S(x) = π(2-x)²"
                    },
                    new[]
                    {
                        "Quên bình phương bán kính trong công thức S(x)=πR².",
                        "Tính tích phân từ 0 đến 1 thay vì 0 đến 2.",
                        "Nhân thêm 2π thay vì π.",
                        "Lấy đạo hàm của hàm số thay vì tích phân."
                    }
                },
                CorrectIndexes = new[] { 3, 1, 0 },
                ObserveGraphTitle = "y = 2x-x²",
                ObserveGraphDomain = "x ∈ [0,2]",
                ObserveGraphNote = "Đồ thị là parabol úp ngược trên [0,2], quay quanh trục Ox tạo khối tròn xoay.",
                ObserveRegionsNote = "Mặt cắt tại x có bán kính R(x) = 2x-x², diện tích S(x) = π(2x-x²)².",
                ResultFormula = "V = π ∫₀² (2x-x²)² dx = 16π/15",
                ExploreNote = "Mỗi đĩa có bán kính R(x) = 2x-x² và diện tích S(x) = π(2x-x²)²."
            },
            new LessonConfig
            {
                TargetId = Ws03TargetId,
                Axes = new AxesSpec(-0.3f, 1.35f, -0.25f, 1.25f, 1.125f,
                    new[] { 0.25f, 0.5f, 1f }, new[] { 0.5f, 1f }, new[] { 0.5f, 1f }),
                Expression = "sqrt(x)",
                LowerExpression = "x^2",
                A = 0f,
                B = 1f,
                QuestionTexts = new[]
                {
                    "Khi quay hình phẳng (H) giới hạn bởi y = √x và y = x² quanh trục Ox, khối tạo thành là:",
                    "Công thức V = π ∫₀¹ (√x − x²)² dx của bạn học sinh cho kết quả như thế nào so với thể tích thật?",
                    "Khi cắt khối tròn xoay này vuông góc với Ox tại x ∈ (0; 1), mặt cắt thu được có dạng:"
                },
                FormulaTexts = new[] { "y = √x  và  y = x²,  x ∈ [0, 1]", "V_sai = π ∫₀¹ (√x − x²)² dx", "S(x) = π(R² − r²)" },
                FormulaCaptions = new[]
                {
                    "Miền phẳng (H) quay quanh trục Ox",
                    "So sánh với thể tích thật",
                    "Xác định dạng mặt cắt vuông góc Ox"
                },
                AnswerOptions = new[]
                {
                    new[]
                    {
                        "Khối đặc hoàn toàn.",
                        "Khối có lõi rỗng dạng phễu.",
                        "Hai khối nón tách rời.",
                        "Khối trụ rỗng thành dày đều."
                    },
                    new[]
                    {
                        "Bằng thể tích thật.",
                        "Lớn hơn thể tích thật.",
                        "Nhỏ hơn thể tích thật.",
                        "Luôn bằng 0."
                    },
                    new[]
                    {
                        "Hình tròn bán kính √x − x².",
                        "Hình vành khăn (R = √x, r = x²).",
                        "Hình vành khăn (R = x², r = √x).",
                        "Hình chữ nhật rộng √x − x²."
                    }
                },
                CorrectIndexes = new[] { 1, 2, 1 },
                ObserveGraphTitle = "y = √x và y = x²",
                ObserveGraphDomain = "x ∈ [0, 1]",
                ObserveGraphNote = "Đường cong trên y = √x và đường cong dưới y = x² cắt nhau tại x = 0 và x = 1.",
                ObserveRegionsNote = "Tại x = 0,25: bán kính ngoài R = 0,5, bán kính trong r = 0,0625; mặt cắt là hình vành khăn (không phải hình tròn bán kính R − r).",
                ResultFormula = "S = 1/3  |  V = π ∫₀¹ (x − x⁴) dx = 3π/10",
                ExploreNote = "Mặt cắt vành khăn tại x = 0,25: R = 0,5, r = 0,0625, S(x) = π(R² − r²)."
            }
        };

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
        private const string LessonCompletionPrefsPrefix = "Grapher.UI.LessonCompleted.";
        private const string Ws01TargetId = "WS-01";
        private const string Ws02TargetId = "WS-02";
        private const string Ws03TargetId = "WS-03";
        private const int FlowScanScreenIndex = 4;
        private const int FlowGraphScreenIndex = 5;
        private const int FlowRegionsScreenIndex = 6;
        private const int FlowResultScreenIndex = 7;
        private const int FlowDetailsScreenIndex = 8;
        private const int FlowExploreScreenIndex = 9;
        private const float DragRotationSensitivity = 0.35f;
        private const float MaxArDragYawDegrees = 180f;
        private const float MaxArDragPitchDegrees = 65f;
        private const float MinArZoomScale = 0.5f;
        private const float MaxArZoomScale = 2.5f;
        private const float MinPinchDistancePixels = 10f;
        private const float WheelZoomSensitivity = 0.08f;
        private const float ArTapMovementThreshold = 10f;
        private const float HotspotHitRadius = 64f;
        private const float MaxCanvasDragDegrees = 35f;
        private const float DragReturnDurationSeconds = 0.32f;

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
        private LessonConfig _currentLesson;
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
        private Button[] _flowBackButtons;
        private Action[] _flowBackCallbacks;
        private Button[][] _predictionNavButtons;
        private Action[][] _predictionNavCallbacks;
        private VisualElement _ws01SinCanvas;
        private VisualElement _ws02ParabolaCanvas;
        private VisualElement _ws03TwoCurvesCanvas;
        private VisualElement _regionsWs01Canvas;
        private VisualElement _regionsWs02Canvas;
        private VisualElement _regionsWs03Canvas;
        private Button _lesson1Button;
        private Button _lesson2Button;
        private Button _lesson3Button;
        private Label[] _lessonCompletionBadges;
        private Button _clearProgressButton;
        private Button _confirmClearProgressButton;
        private Button _cancelClearProgressButton;
        private VisualElement _clearProgressDialog;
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

        private Transform _rotatableGraphTransform;
        private Quaternion _graphBaseLocalRotation = Quaternion.identity;
        private bool _hasGraphBasePose;
        private bool _isArDragging;
        private bool _isArReturning;
        private bool _arTapCandidate;
        private int _activeArPointerId = -1;
        private VisualElement _activeArDragSurface;
        private Vector2 _arDragStartPointerPosition;
        private Vector2 _arTapStartPosition;
        private float _arDragStartYaw;
        private float _arDragStartPitch;
        private float _dragYawDegrees;
        private float _dragPitchDegrees;
        private float _arReturnElapsed;
        private float _arReturnStartYaw;
        private float _arReturnStartPitch;
        private VisualElement _regionsArDragSurface;
        private VisualElement _exploreArDragSurface;
        private EventCallback<PointerDownEvent> _arPointerDownCallback;
        private EventCallback<PointerMoveEvent> _arPointerMoveCallback;
        private EventCallback<PointerUpEvent> _arPointerUpCallback;
        private EventCallback<PointerCancelEvent> _arPointerCancelCallback;
        private EventCallback<PointerCaptureOutEvent> _arPointerCaptureOutCallback;
        private EventCallback<WheelEvent> _arWheelCallback;
        private Vector3 _graphBaseLocalScale = Vector3.one;
        private bool _hasGraphBaseScale;
        private float _arZoomScale = 1f;
        private bool _isArPinching;
        private Vector2 _arPointerPosition;
        private int _secondaryArPointerId = -1;
        private Vector2 _secondaryArPointerPosition;
        private float _pinchStartDistance;
        private float _pinchStartZoomScale = 1f;

        private VisualElement[] _regionsPlotTargets;
        private VisualElement[] _regionsPlotCanvases;
        private bool _isCanvasDragging;
        private bool _isCanvasReturning;
        private int _activeCanvasPointerId = -1;
        private VisualElement _activeCanvasPlot;
        private VisualElement _activeCanvasElement;
        private float _canvasDragStartX;
        private float _canvasDragStartDegrees;
        private float _canvasDragDegrees;
        private float _canvasReturnElapsed;
        private float _canvasReturnStartDegrees;
        private EventCallback<PointerDownEvent> _canvasPointerDownCallback;
        private EventCallback<PointerMoveEvent> _canvasPointerMoveCallback;
        private EventCallback<PointerUpEvent> _canvasPointerUpCallback;
        private EventCallback<PointerCancelEvent> _canvasPointerCancelCallback;
        private EventCallback<PointerCaptureOutEvent> _canvasPointerCaptureOutCallback;

        public VisualElement Root => _root;
        public ARMathUIStep CurrentStep { get; private set; } = ARMathUIStep.ScanWorksheet;
        public RotationAxisOption SelectedAxis { get; private set; } = RotationAxisOption.Ox;
        public SolidViewMode ActiveViewMode { get; private set; } = SolidViewMode.Disks;
        public int DiskCount { get; private set; } = DefaultDiskCount;
        public bool IsScanning { get; private set; }
        public bool IsMenuOpen { get; private set; }
        public string SelectedWorksheetId => _selectedWorksheetId;
        public bool IsDraggingArModel => _isArDragging;
        public bool IsReturningArModel => _isArReturning;
        public float DragYawDegrees => _dragYawDegrees;
        public float DragPitchDegrees => _dragPitchDegrees;
        public bool IsPinchingArModel => _isArPinching;
        public float ArZoomScale => _arZoomScale;
        public bool IsDraggingRegionsCanvas => _isCanvasDragging;
        public bool IsReturningRegionsCanvas => _isCanvasReturning;
        public float RegionsCanvasRotationDegrees => _canvasDragDegrees;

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

            CacheRotatableGraphTransform();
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
            StepDragReturn(Time.deltaTime);
            SyncTrackingState();
        }

        /// <summary>
        /// Đồng bộ trạng thái tracking từ ITargetOrigin (gọi tự động mỗi frame và có thể gọi trong EditMode test).
        /// </summary>
        public void SyncTrackingState()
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
            ResetAllDragRotationsImmediate();
            ResetArZoomImmediate();
            _targetOrigin = targetOrigin;
            _graphRenderer = graphRenderer;
            CacheRotatableGraphTransform();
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
            ResetAllDragRotationsImmediate();
            ResetArZoomImmediate();
            UnregisterDragPointerCallbacks();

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
            if (_lesson2Button != null) _lesson2Button.clicked -= HandleLesson2Selected;
            if (_lesson3Button != null) _lesson3Button.clicked -= HandleLesson3Selected;
            if (_clearProgressButton != null) _clearProgressButton.clicked -= HandleClearProgressRequested;
            if (_confirmClearProgressButton != null) _confirmClearProgressButton.clicked -= HandleClearProgressConfirmed;
            if (_cancelClearProgressButton != null) _cancelClearProgressButton.clicked -= HandleClearProgressCancelled;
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

            if (_ws01SinCanvas != null)
            {
                _ws01SinCanvas.generateVisualContent -= HandleWs01SinCanvasGenerateVisualContent;
            }

            if (_ws02ParabolaCanvas != null)
            {
                _ws02ParabolaCanvas.generateVisualContent -= HandleWs02ParabolaCanvasGenerateVisualContent;
            }

            if (_ws03TwoCurvesCanvas != null)
            {
                _ws03TwoCurvesCanvas.generateVisualContent -= HandleWs03TwoCurvesCanvasGenerateVisualContent;
            }

            if (_regionsWs01Canvas != null) _regionsWs01Canvas.generateVisualContent -= HandleWs01SinCanvasGenerateVisualContent;
            if (_regionsWs02Canvas != null) _regionsWs02Canvas.generateVisualContent -= HandleWs02ParabolaCanvasGenerateVisualContent;
            if (_regionsWs03Canvas != null) _regionsWs03Canvas.generateVisualContent -= HandleWs03TwoCurvesCanvasGenerateVisualContent;

            if (_flowBackButtons != null && _flowBackCallbacks != null)
            {
                for (var i = 0; i < _flowBackButtons.Length; i++)
                {
                    if (_flowBackButtons[i] != null && _flowBackCallbacks[i] != null)
                    {
                        _flowBackButtons[i].clicked -= _flowBackCallbacks[i];
                    }
                }
            }

            if (_predictionNavButtons != null && _predictionNavCallbacks != null)
            {
                for (var s = 0; s < _predictionNavButtons.Length; s++)
                {
                    if (_predictionNavButtons[s] == null || _predictionNavCallbacks[s] == null) continue;
                    for (var q = 0; q < _predictionNavButtons[s].Length; q++)
                    {
                        if (_predictionNavButtons[s][q] != null && _predictionNavCallbacks[s][q] != null)
                        {
                            _predictionNavButtons[s][q].clicked -= _predictionNavCallbacks[s][q];
                        }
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
            _lessonCompletionBadges = null;
            _clearProgressButton = null;
            _confirmClearProgressButton = null;
            _cancelClearProgressButton = null;
            _clearProgressDialog = null;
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
            SetElementVisible(_clearProgressDialog, false);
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
            _feedbackBanner.EnableInClassList("feedback-banner--info", !isWarning);
            SetElementVisible(_feedbackBanner, true);
        }

        public void ClearFeedback()
        {
            if (_feedbackText != null)
            {
                _feedbackText.text = string.Empty;
            }

            _feedbackBanner?.RemoveFromClassList("feedback-banner--info");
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

            if (!HasSelectedLesson)
            {
                ShowFeedback("Hãy chọn bài tập trước khi quét phiếu.");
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
                ShowFeedback($"Chưa nhận diện {_selectedWorksheetId}. Hãy đưa đúng phiếu vào vùng camera.");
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
                ShowFeedback($"Hãy quét đúng marker {_selectedWorksheetId} trước khi tiếp tục.");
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
                    "mock-next-q1" => () => NavigateToPredictionQuestion(2),
                    "mock-next-q2" => () => NavigateToPredictionQuestion(3),
                    "mock-finish-prediction" => HandleFinishPrediction,
                    "mock-scan-continue" => HandleFlowScanContinue,
                    "mock-next-observe" => HandleFlowAxisContinue,
                    "mock-explore-ar" => HandleExploreArEntered,
                    _ => () => ShowFlowScreen(destinationIndex)
                };
                _flowNavigationButtons[i].clicked += _flowNavigationCallbacks[i];
            }

            var backBindings = new (string buttonName, int targetScreenIndex)[]
            {
                ("mock-back-predict-1", 0),
                ("mock-back-predict-2", 1),
                ("mock-back-predict-3", 2),
                ("mock-back-scan", 3),
                ("mock-back-graph", FlowScanScreenIndex),
                ("mock-back-regions", FlowGraphScreenIndex),
                ("mock-back-result", FlowRegionsScreenIndex),
                ("mock-back-details-prev", FlowResultScreenIndex),
                ("mock-back-explore", FlowDetailsScreenIndex),
            };

            _flowBackButtons = new Button[backBindings.Length];
            _flowBackCallbacks = new Action[backBindings.Length];
            for (var i = 0; i < backBindings.Length; i++)
            {
                var (buttonName, targetIndex) = backBindings[i];
                Action callback = () =>
                {
                    ButtonFeedbackRequested?.Invoke();
                    if (_currentFlowScreenIndex == FlowScanScreenIndex)
                    {
                        IsScanning = false;
                    }
                    ClearFeedback();
                    ShowFlowScreen(targetIndex);
                };

                _flowBackButtons[i] = RequireFlowElement<Button>(buttonName);
                _flowBackCallbacks[i] = callback;
                _flowBackButtons[i].clicked += _flowBackCallbacks[i];
            }

            _predictionNavButtons = new Button[QuestionCount][];
            _predictionNavCallbacks = new Action[QuestionCount][];
            for (var s = 0; s < QuestionCount; s++)
            {
                _predictionNavButtons[s] = new Button[QuestionCount];
                _predictionNavCallbacks[s] = new Action[QuestionCount];
                for (var q = 0; q < QuestionCount; q++)
                {
                    var targetScreen = q + 1;
                    var btn = _root.Q<Button>($"mock-p{s + 1}-q{q + 1}");
                    if (btn == null) continue;
                    Action cb = () => NavigateToPredictionQuestion(targetScreen);
                    _predictionNavButtons[s][q] = btn;
                    _predictionNavCallbacks[s][q] = cb;
                    btn.clicked += cb;
                }
            }

            _ws01SinCanvas = _root.Q<VisualElement>("ws01-sin-canvas");
            if (_ws01SinCanvas != null)
            {
                _ws01SinCanvas.generateVisualContent += HandleWs01SinCanvasGenerateVisualContent;
                _ws01SinCanvas.MarkDirtyRepaint();
            }

            _ws02ParabolaCanvas = _root.Q<VisualElement>("ws02-parabola-canvas");
            if (_ws02ParabolaCanvas != null)
            {
                _ws02ParabolaCanvas.generateVisualContent += HandleWs02ParabolaCanvasGenerateVisualContent;
                _ws02ParabolaCanvas.MarkDirtyRepaint();
            }

            _ws03TwoCurvesCanvas = _root.Q<VisualElement>("ws03-two-curves-canvas");
            if (_ws03TwoCurvesCanvas != null)
            {
                _ws03TwoCurvesCanvas.generateVisualContent += HandleWs03TwoCurvesCanvasGenerateVisualContent;
                _ws03TwoCurvesCanvas.MarkDirtyRepaint();
            }

            _regionsWs01Canvas = _root.Q<VisualElement>("regions-ws01-canvas");
            if (_regionsWs01Canvas != null) { _regionsWs01Canvas.generateVisualContent += HandleWs01SinCanvasGenerateVisualContent; _regionsWs01Canvas.MarkDirtyRepaint(); }
            _regionsWs02Canvas = _root.Q<VisualElement>("regions-ws02-canvas");
            if (_regionsWs02Canvas != null) { _regionsWs02Canvas.generateVisualContent += HandleWs02ParabolaCanvasGenerateVisualContent; _regionsWs02Canvas.MarkDirtyRepaint(); }
            _regionsWs03Canvas = _root.Q<VisualElement>("regions-ws03-canvas");
            if (_regionsWs03Canvas != null) { _regionsWs03Canvas.generateVisualContent += HandleWs03TwoCurvesCanvasGenerateVisualContent; _regionsWs03Canvas.MarkDirtyRepaint(); }

            RegisterDragPointerCallbacks();

            _lesson1Button = RequireFlowElement<Button>("mock-lesson-1");
            _lesson2Button = RequireFlowElement<Button>("mock-lesson-2");
            _lesson3Button = RequireFlowElement<Button>("mock-lesson-3");
            _lessonCompletionBadges = new[]
            {
                RequireFlowElement<Label>("lesson-1-completion"),
                RequireFlowElement<Label>("lesson-2-completion"),
                RequireFlowElement<Label>("lesson-3-completion")
            };
            RefreshLessonCompletionBadges();
            _clearProgressButton = RequireFlowElement<Button>("mock-clear-progress");
            _clearProgressDialog = RequireFlowElement<VisualElement>("clear-progress-dialog");
            _confirmClearProgressButton = RequireFlowElement<Button>("mock-confirm-clear-progress");
            _cancelClearProgressButton = RequireFlowElement<Button>("mock-cancel-clear-progress");
            _clearProgressButton.clicked += HandleClearProgressRequested;
            _confirmClearProgressButton.clicked += HandleClearProgressConfirmed;
            _cancelClearProgressButton.clicked += HandleClearProgressCancelled;
            _flowScanStatus = RequireFlowElement<Label>("scan-status-text");
            _lesson1Button.clicked += HandleLesson1Selected;
            _lesson2Button.clicked += HandleLesson2Selected;
            _lesson3Button.clicked += HandleLesson3Selected;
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

            if (screenIndex == FlowScanScreenIndex
                && _currentFlowScreenIndex >= 1
                && _currentFlowScreenIndex <= QuestionCount
                && !TryValidateAllPredictionsAnswered(out var missingMessage))
            {
                ShowFeedback(missingMessage);
                return;
            }

            if (screenIndex != _currentFlowScreenIndex)
            {
                ResetAllDragRotationsImmediate();
                ResetArZoomImmediate();
            }

            for (var i = 0; i < _flowScreens.Length; i++)
            {
                SetElementVisible(_flowScreens[i], i == screenIndex);
            }

            _currentFlowScreenIndex = screenIndex;
            UpdatePredictionProgressNodes();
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
                SetFlowScanStatus($"Đưa phiếu {(_selectedWorksheetId ?? Ws01TargetId)} vào vùng camera rồi nhấn Bắt đầu quét.");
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

        private void HandleLesson1Selected() => SelectLesson(0);
        private void HandleLesson2Selected() => SelectLesson(1);
        private void HandleLesson3Selected() => SelectLesson(2);

        private void SelectLesson(int lessonIndex)
        {
            ButtonFeedbackRequested?.Invoke();
            ResetAllDragRotationsImmediate();
            ResetArZoomImmediate();
            var lesson = Lessons[lessonIndex];
            _currentLesson = lesson;
            _selectedWorksheetId = lesson.TargetId;
            _selectedExpression = lesson.Expression;
            _selectedA = lesson.A;
            _selectedB = lesson.B;
            _hasDrawnGraph = false;
            _hasScannedSelectedWorksheet = false;
            ResetFlowAxisSelection();
            ApplyLessonContentToUI(lesson);
            ResetAnswerSelections();
            IsScanning = false;
            SetClass(_lesson1Button, LessonSelectedClass, lessonIndex == 0);
            SetClass(_lesson2Button, LessonSelectedClass, lessonIndex == 1);
            SetClass(_lesson3Button, LessonSelectedClass, lessonIndex == 2);
            _graphRenderer?.Clear();
            HideGraphLayers();
            ClearFeedback();
        }

        private void NavigateToPredictionQuestion(int targetScreenIndex)
        {
            if (targetScreenIndex < 1 || targetScreenIndex > QuestionCount)
            {
                return;
            }

            if (_currentFlowScreenIndex == targetScreenIndex)
            {
                return;
            }

            if (_currentFlowScreenIndex >= 1 && _currentFlowScreenIndex <= QuestionCount)
            {
                var currentQuestionIndex = _currentFlowScreenIndex - 1;
                if (_selectedAnswerIndexes[currentQuestionIndex] < 0)
                {
                    ShowFeedback("Vui lòng chọn đáp án cho câu hiện tại trước khi chuyển câu.");
                    return;
                }
            }

            ClearFeedback();
            ShowFlowScreen(targetScreenIndex);
        }

        private void UpdatePredictionProgressNodes()
        {
            if (_predictionNavButtons == null)
            {
                return;
            }

            for (var s = 0; s < _predictionNavButtons.Length; s++)
            {
                if (_predictionNavButtons[s] == null) continue;
                for (var q = 0; q < _predictionNavButtons[s].Length; q++)
                {
                    var btn = _predictionNavButtons[s][q];
                    if (btn == null) continue;
                    var isActive = _currentFlowScreenIndex == q + 1;
                    var isAnswered = _selectedAnswerIndexes[q] >= 0;
                    SetClass(btn, "progress-node-active", isActive);
                    SetClass(btn, "progress-node-done", !isActive && isAnswered);
                }
            }
        }

        private bool TryValidateAllPredictionsAnswered(out string missingMessage)
        {
            var missing = new System.Collections.Generic.List<int>();
            for (var i = 0; i < QuestionCount; i++)
            {
                if (_selectedAnswerIndexes[i] < 0)
                {
                    missing.Add(i + 1);
                }
            }

            if (missing.Count == 0)
            {
                missingMessage = null;
                return true;
            }

            var labels = new string[missing.Count];
            for (var i = 0; i < missing.Count; i++)
            {
                labels[i] = $"Câu {missing[i]}";
            }

            missingMessage = $"Vui lòng chọn đáp án cho {string.Join(", ", labels)} trước khi sang bước quét phiếu.";
            return false;
        }

        private void HandleFinishPrediction()
        {
            if (!TryValidateAllPredictionsAnswered(out var missingMessage))
            {
                ShowFeedback(missingMessage);
                return;
            }

            ClearFeedback();
            ShowFlowScreen(FlowScanScreenIndex);
        }

        private void HandleWs01SinCanvasGenerateVisualContent(MeshGenerationContext ctx)
        {
            var rect = ctx.visualElement.contentRect;
            if (rect.width <= 1f || rect.height <= 1f)
            {
                return;
            }

            var painter = ctx.painter2D;
            var xOrigin = rect.width * 0.11f;
            var xEnd = rect.width * 0.90f;
            var xAxisEnd = rect.width * 0.95f;
            var yMid = rect.height * 0.50f;
            var yAmp = rect.height * 0.27f;
            var yTop = rect.height * 0.08f;
            var yBottom = rect.height * 0.92f;
            var plotWidth = xEnd - xOrigin;

            // Lightly shaded positive [0, pi] and negative [pi, 2pi] regions
            painter.fillColor = new Color(0.23f, 0.51f, 0.96f, 0.16f);
            painter.BeginPath();
            painter.MoveTo(new Vector2(xOrigin, yMid));
            for (var s = 0; s <= 32; s++)
            {
                var t = 0.5f * s / 32f;
                painter.LineTo(new Vector2(xOrigin + plotWidth * t, yMid - Mathf.Sin(t * Mathf.PI * 2f) * yAmp));
            }
            painter.LineTo(new Vector2(xOrigin + plotWidth * 0.5f, yMid));
            painter.ClosePath();
            painter.Fill();

            painter.fillColor = new Color(0.49f, 0.36f, 0.92f, 0.16f);
            painter.BeginPath();
            painter.MoveTo(new Vector2(xOrigin + plotWidth * 0.5f, yMid));
            for (var s = 0; s <= 32; s++)
            {
                var t = 0.5f + 0.5f * s / 32f;
                painter.LineTo(new Vector2(xOrigin + plotWidth * t, yMid - Mathf.Sin(t * Mathf.PI * 2f) * yAmp));
            }
            painter.LineTo(new Vector2(xEnd, yMid));
            painter.ClosePath();
            painter.Fill();

            // Dashed projection lines from extrema to axes
            painter.strokeColor = new Color(0.62f, 0.65f, 0.72f, 1f);
            painter.lineWidth = 1.5f;
            var xPiHalf = xOrigin + plotWidth * 0.25f;
            var xThreePiHalf = xOrigin + plotWidth * 0.75f;
            var yOne = yMid - yAmp;
            var yMinusOne = yMid + yAmp;
            DrawDashedLine(painter, new Vector2(xOrigin, yOne), new Vector2(xPiHalf, yOne));
            DrawDashedLine(painter, new Vector2(xPiHalf, yOne), new Vector2(xPiHalf, yMid));
            DrawDashedLine(painter, new Vector2(xOrigin, yMinusOne), new Vector2(xThreePiHalf, yMinusOne));
            DrawDashedLine(painter, new Vector2(xThreePiHalf, yMinusOne), new Vector2(xThreePiHalf, yMid));

            // Black Ox and Oy axes with arrowheads
            painter.strokeColor = new Color(0.06f, 0.09f, 0.16f, 1f);
            painter.fillColor = new Color(0.06f, 0.09f, 0.16f, 1f);
            painter.lineWidth = 2f;

            painter.BeginPath();
            painter.MoveTo(new Vector2(xOrigin, yBottom));
            painter.LineTo(new Vector2(xOrigin, yTop));
            painter.Stroke();

            painter.BeginPath();
            painter.MoveTo(new Vector2(xOrigin * 0.75f, yMid));
            painter.LineTo(new Vector2(xAxisEnd, yMid));
            painter.Stroke();

            // Arrowheads
            painter.BeginPath();
            painter.MoveTo(new Vector2(xOrigin, yTop - 4f));
            painter.LineTo(new Vector2(xOrigin - 4f, yTop + 6f));
            painter.LineTo(new Vector2(xOrigin + 4f, yTop + 6f));
            painter.ClosePath();
            painter.Fill();

            painter.BeginPath();
            painter.MoveTo(new Vector2(xAxisEnd + 4f, yMid));
            painter.LineTo(new Vector2(xAxisEnd - 6f, yMid - 4f));
            painter.LineTo(new Vector2(xAxisEnd - 6f, yMid + 4f));
            painter.ClosePath();
            painter.Fill();

            // Smooth y = sin(x) curve on [0, 2pi]
            var curveColor = new Color(0f, 0f, 0.84f, 1f);
            painter.strokeColor = curveColor;
            painter.lineWidth = 3f;
            painter.BeginPath();
            const int segments = 64;
            for (var s = 0; s <= segments; s++)
            {
                var t = (float)s / segments;
                var px = xOrigin + plotWidth * t;
                var py = yMid - Mathf.Sin(t * Mathf.PI * 2f) * yAmp;
                if (s == 0) painter.MoveTo(new Vector2(px, py));
                else painter.LineTo(new Vector2(px, py));
            }
            painter.Stroke();

            // Special points: (0,0), (pi/2,1), (pi,0), (3pi/2,-1), (2pi,0)
            painter.fillColor = curveColor;
            float[] ts = { 0f, 0.25f, 0.5f, 0.75f, 1f };
            for (var k = 0; k < ts.Length; k++)
            {
                var px = xOrigin + plotWidth * ts[k];
                var py = yMid - Mathf.Sin(ts[k] * Mathf.PI * 2f) * yAmp;
                painter.BeginPath();
                painter.Arc(new Vector2(px, py), 4.5f, 0f, 360f);
                painter.Fill();
            }
        }

        private void HandleWs02ParabolaCanvasGenerateVisualContent(MeshGenerationContext ctx)
        {
            var rect = ctx.visualElement.contentRect;
            if (rect.width <= 1f || rect.height <= 1f)
            {
                return;
            }

            var painter = ctx.painter2D;
            var xOrigin = rect.width * 0.14f;
            var xTwo = rect.width * 0.80f;
            var xAxisEnd = rect.width * 0.94f;
            var yZero = rect.height * 0.72f;
            var yOne = rect.height * 0.30f;
            var yTop = rect.height * 0.08f;
            var yBottom = rect.height * 0.92f;
            var unitX = (xTwo - xOrigin) * 0.5f;
            var unitY = yZero - yOne;
            var xOne = xOrigin + unitX;

            // Lightly shaded region under y = 2x - x^2 on [0, 2]
            painter.fillColor = new Color(0.23f, 0.51f, 0.96f, 0.16f);
            painter.BeginPath();
            painter.MoveTo(new Vector2(xOrigin, yZero));
            for (var s = 0; s <= 48; s++)
            {
                var x = 2f * s / 48f;
                var y = 2f * x - x * x;
                painter.LineTo(new Vector2(xOrigin + x * unitX, yZero - y * unitY));
            }
            painter.LineTo(new Vector2(xTwo, yZero));
            painter.ClosePath();
            painter.Fill();

            // Dashed projection lines from vertex (1, 1) to axes
            painter.strokeColor = new Color(0.62f, 0.65f, 0.72f, 1f);
            painter.lineWidth = 1.5f;
            DrawDashedLine(painter, new Vector2(xOrigin, yOne), new Vector2(xOne, yOne));
            DrawDashedLine(painter, new Vector2(xOne, yOne), new Vector2(xOne, yZero));

            // Black Ox and Oy axes with arrowheads
            painter.strokeColor = new Color(0.06f, 0.09f, 0.16f, 1f);
            painter.fillColor = new Color(0.06f, 0.09f, 0.16f, 1f);
            painter.lineWidth = 2f;

            painter.BeginPath();
            painter.MoveTo(new Vector2(xOrigin, yBottom));
            painter.LineTo(new Vector2(xOrigin, yTop));
            painter.Stroke();

            painter.BeginPath();
            painter.MoveTo(new Vector2(xOrigin * 0.45f, yZero));
            painter.LineTo(new Vector2(xAxisEnd, yZero));
            painter.Stroke();

            painter.BeginPath();
            painter.MoveTo(new Vector2(xOrigin, yTop - 4f));
            painter.LineTo(new Vector2(xOrigin - 4f, yTop + 6f));
            painter.LineTo(new Vector2(xOrigin + 4f, yTop + 6f));
            painter.ClosePath();
            painter.Fill();

            painter.BeginPath();
            painter.MoveTo(new Vector2(xAxisEnd + 4f, yZero));
            painter.LineTo(new Vector2(xAxisEnd - 6f, yZero - 4f));
            painter.LineTo(new Vector2(xAxisEnd - 6f, yZero + 4f));
            painter.ClosePath();
            painter.Fill();

            // Smooth parabola y = 2x - x^2 on [0, 2]
            var curveColor = new Color(0f, 0f, 0.84f, 1f);
            painter.strokeColor = curveColor;
            painter.lineWidth = 3f;
            painter.BeginPath();
            const int segments = 48;
            for (var s = 0; s <= segments; s++)
            {
                var x = 2f * s / segments;
                var y = 2f * x - x * x;
                var px = xOrigin + x * unitX;
                var py = yZero - y * unitY;
                if (s == 0) painter.MoveTo(new Vector2(px, py));
                else painter.LineTo(new Vector2(px, py));
            }
            painter.Stroke();

            // Special points: (0,0), (1,1), (2,0)
            painter.fillColor = curveColor;
            float[] xs = { 0f, 1f, 2f };
            for (var k = 0; k < xs.Length; k++)
            {
                var x = xs[k];
                var y = 2f * x - x * x;
                var px = xOrigin + x * unitX;
                var py = yZero - y * unitY;
                painter.BeginPath();
                painter.Arc(new Vector2(px, py), 4.5f, 0f, 360f);
                painter.Fill();
            }
        }

        private void HandleWs03TwoCurvesCanvasGenerateVisualContent(MeshGenerationContext ctx)
        {
            var rect = ctx.visualElement.contentRect;
            if (rect.width <= 1f || rect.height <= 1f)
            {
                return;
            }

            var painter = ctx.painter2D;
            var xOrigin = rect.width * 0.14f;
            var xOne = rect.width * 0.56f;
            var xAxisEnd = rect.width * 0.94f;
            var yZero = rect.height * 0.75f;
            var yOne = rect.height * 0.35f;
            var yTop = rect.height * 0.08f;
            var yBottom = rect.height * 0.92f;
            var unitX = xOne - xOrigin;
            var unitY = yZero - yOne;

            // Lightly shaded region between y = sqrt(x) and y = x^2 on [0, 1]
            painter.fillColor = new Color(0.23f, 0.51f, 0.96f, 0.16f);
            painter.BeginPath();
            const int fillSegments = 32;
            for (var s = 0; s <= fillSegments; s++)
            {
                var x = (float)s / fillSegments;
                var px = xOrigin + x * unitX;
                var py = yZero - Mathf.Sqrt(x) * unitY;
                if (s == 0) painter.MoveTo(new Vector2(px, py));
                else painter.LineTo(new Vector2(px, py));
            }
            for (var s = fillSegments; s >= 0; s--)
            {
                var x = (float)s / fillSegments;
                var px = xOrigin + x * unitX;
                var py = yZero - (x * x) * unitY;
                painter.LineTo(new Vector2(px, py));
            }
            painter.ClosePath();
            painter.Fill();

            // Dashed projection lines from (1, 1) to axes
            painter.strokeColor = new Color(0.62f, 0.65f, 0.72f, 1f);
            painter.lineWidth = 1.5f;
            DrawDashedLine(painter, new Vector2(xOrigin, yOne), new Vector2(xOne, yOne));
            DrawDashedLine(painter, new Vector2(xOne, yOne), new Vector2(xOne, yZero));

            // Black Ox and Oy axes with arrowheads
            painter.strokeColor = new Color(0.06f, 0.09f, 0.16f, 1f);
            painter.fillColor = new Color(0.06f, 0.09f, 0.16f, 1f);
            painter.lineWidth = 2f;

            painter.BeginPath();
            painter.MoveTo(new Vector2(xOrigin, yBottom));
            painter.LineTo(new Vector2(xOrigin, yTop));
            painter.Stroke();

            painter.BeginPath();
            painter.MoveTo(new Vector2(xOrigin * 0.45f, yZero));
            painter.LineTo(new Vector2(xAxisEnd, yZero));
            painter.Stroke();

            painter.BeginPath();
            painter.MoveTo(new Vector2(xOrigin, yTop - 4f));
            painter.LineTo(new Vector2(xOrigin - 4f, yTop + 6f));
            painter.LineTo(new Vector2(xOrigin + 4f, yTop + 6f));
            painter.ClosePath();
            painter.Fill();

            painter.BeginPath();
            painter.MoveTo(new Vector2(xAxisEnd + 4f, yZero));
            painter.LineTo(new Vector2(xAxisEnd - 6f, yZero - 4f));
            painter.LineTo(new Vector2(xAxisEnd - 6f, yZero + 4f));
            painter.ClosePath();
            painter.Fill();

            // Blue curve y = x^2 on [0, 1.35]
            painter.strokeColor = new Color(0f, 0f, 0.84f, 1f);
            painter.lineWidth = 3f;
            painter.BeginPath();
            const int segments = 48;
            for (var s = 0; s <= segments; s++)
            {
                var x = 1.35f * s / segments;
                var px = xOrigin + x * unitX;
                var py = yZero - (x * x) * unitY;
                if (s == 0) painter.MoveTo(new Vector2(px, py));
                else painter.LineTo(new Vector2(px, py));
            }
            painter.Stroke();

            // Red curve y = sqrt(x) on [0, 1.45] (x >= 0 only)
            painter.strokeColor = new Color(0.86f, 0.15f, 0.15f, 1f);
            painter.lineWidth = 3f;
            painter.BeginPath();
            for (var s = 0; s <= segments; s++)
            {
                var x = 1.45f * s / segments;
                var px = xOrigin + x * unitX;
                var py = yZero - Mathf.Sqrt(x) * unitY;
                if (s == 0) painter.MoveTo(new Vector2(px, py));
                else painter.LineTo(new Vector2(px, py));
            }
            painter.Stroke();

            // Intersection points (0, 0) and (1, 1)
            painter.fillColor = new Color(0.06f, 0.09f, 0.16f, 1f);
            painter.BeginPath();
            painter.Arc(new Vector2(xOrigin, yZero), 4f, 0f, 360f);
            painter.Fill();
            painter.BeginPath();
            painter.Arc(new Vector2(xOne, yOne), 4.5f, 0f, 360f);
            painter.Fill();
        }

        private static void DrawDashedLine(Painter2D painter, Vector2 from, Vector2 to)
        {
            var delta = to - from;
            var length = delta.magnitude;
            if (length <= 0.1f) return;
            var dir = delta / length;
            const float dash = 5f;
            const float gap = 4f;
            for (var d = 0f; d < length; d += dash + gap)
            {
                var end = Mathf.Min(d + dash, length);
                painter.BeginPath();
                painter.MoveTo(from + dir * d);
                painter.LineTo(from + dir * end);
                painter.Stroke();
            }
        }

        private void ApplyLessonContentToUI(LessonConfig lesson)
        {
            if (_flowScreens == null || lesson == null)
            {
                return;
            }

            for (var i = 0; i < QuestionCount; i++)
            {
                var predictScreen = _flowScreens[i + 1];
                if (predictScreen == null) continue;

                var headerTitle = predictScreen.Q<Label>(className: "mock-header-title");
                if (headerTitle != null) headerTitle.text = $"{lesson.TargetId} · Dự đoán";

                var questionLabel = predictScreen.Q<Label>(className: "question-text");
                if (questionLabel != null) questionLabel.text = lesson.QuestionTexts[i];
                var isWs01Lesson = string.Equals(lesson.TargetId, Ws01TargetId, StringComparison.Ordinal);
                var useFormattedQuestionPrompt = i == 0 && isWs01Lesson;
                var useFormattedQuestion3Prompt = i == 2 && isWs01Lesson;
                SetClass(
                    questionLabel,
                    HiddenClass,
                    useFormattedQuestionPrompt || useFormattedQuestion3Prompt);
                SetClass(
                    predictScreen.Q<VisualElement>("ws01-q1-formatted-prompt"),
                    HiddenClass,
                    !useFormattedQuestionPrompt);
                SetClass(
                    predictScreen.Q<VisualElement>("ws01-q3-formatted-prompt"),
                    HiddenClass,
                    !useFormattedQuestion3Prompt);

                var integralFormula = predictScreen.Q<VisualElement>("ws01-integral-formula");
                var formulaText = predictScreen.Q<Label>(className: "formula-text");
                if (integralFormula != null)
                {
                    var useIntegralLayout = i == 0 && string.Equals(lesson.TargetId, Ws01TargetId, StringComparison.Ordinal);
                    SetClass(integralFormula, HiddenClass, !useIntegralLayout);
                    if (formulaText != null)
                    {
                        SetClass(formulaText, HiddenClass, useIntegralLayout);
                        formulaText.text = lesson.FormulaTexts[i];
                    }
                }
                else if (formulaText != null)
                {
                    formulaText.text = lesson.FormulaTexts[i];
                }

                var formulaCaption = predictScreen.Q<Label>(className: "formula-caption");
                if (formulaCaption != null) formulaCaption.text = lesson.FormulaCaptions[i];

                var options = lesson.AnswerOptions[i];
                for (var optIdx = 0; optIdx < _answerOptionButtons[i].Length; optIdx++)
                {
                    var btn = _answerOptionButtons[i][optIdx];
                    if (btn == null) continue;
                    var hasOption = optIdx < options.Length;
                    SetClass(btn, HiddenClass, !hasOption);
                    if (hasOption)
                    {
                        var textLabel = btn.Q<Label>(className: "answer-text");
                        if (textLabel != null) textLabel.text = options[optIdx];
                    }
                }
                var equationLabel = predictScreen.Q<Label>(className: "graph-equation");
                if (equationLabel != null) equationLabel.text = lesson.ObserveGraphTitle;

                if (i == 1)
                {
                    var isWs01 = string.Equals(lesson.TargetId, Ws01TargetId, StringComparison.Ordinal);
                    var isWs02 = string.Equals(lesson.TargetId, Ws02TargetId, StringComparison.Ordinal);
                    var isWs03 = string.Equals(lesson.TargetId, Ws03TargetId, StringComparison.Ordinal);
                    var sinPlot = predictScreen.Q<VisualElement>("ws01-sin-plot");
                    var parabolaPlot = predictScreen.Q<VisualElement>("ws02-parabola-plot");
                    var twoCurvesPlot = predictScreen.Q<VisualElement>("ws03-two-curves-plot");
                    var legacyMiniGraph = predictScreen.Q<VisualElement>(className: "mini-graph");
                    SetClass(sinPlot, HiddenClass, !isWs01);
                    SetClass(parabolaPlot, HiddenClass, !isWs02);
                    SetClass(twoCurvesPlot, HiddenClass, !isWs03);
                    SetClass(legacyMiniGraph, HiddenClass, isWs01 || isWs02 || isWs03);
                    SetClass(predictScreen.Q<VisualElement>("ws03-q2-integral-card"), HiddenClass, !isWs03);

                    var graphCaption = predictScreen.Q<Label>(className: "graph-caption");
                    if (graphCaption != null)
                    {
                        graphCaption.text = isWs01
                            ? "Hai phần miền đối xứng qua điểm (π, 0)"
                            : isWs02
                                ? "Parabol y = 2x − x² trên đoạn [0, 2]"
                                : "Miền giới hạn bởi y = √x và y = x² trên [0, 1]";
                    }

                    if (isWs01) _ws01SinCanvas?.MarkDirtyRepaint();
                    else if (isWs02) _ws02ParabolaCanvas?.MarkDirtyRepaint();
                    else if (isWs03) _ws03TwoCurvesCanvas?.MarkDirtyRepaint();
                }

                if (i == 2)
                {
                    var isWs01Q3 = string.Equals(lesson.TargetId, Ws01TargetId, StringComparison.Ordinal);
                    SetClass(predictScreen.Q<VisualElement>("ws01-q3-integral-card"), HiddenClass, !isWs01Q3);
                    var predictNote = predictScreen.Q<Label>(className: "note-copy");
                    if (predictNote != null) predictNote.text = $"Sau khi hoàn tất dự đoán, hãy quét đúng phiếu {lesson.TargetId}.";
                }
            }

            var scanScreen = _flowScreens[FlowScanScreenIndex];
            if (scanScreen != null)
            {
                var scanCounter = scanScreen.Q<Label>(className: "header-counter");
                if (scanCounter != null) scanCounter.text = lesson.TargetId;
                var scanHint = scanScreen.Q<Label>(className: "scan-hint-label");
                if (scanHint != null) scanHint.text = $"Căn chỉnh phiếu {lesson.TargetId} trong khung nhận diện";
                SetFlowScanStatus($"Đưa phiếu {lesson.TargetId} vào vùng camera rồi nhấn Bắt đầu quét.");
            }

            var graphScreen = _flowScreens[FlowGraphScreenIndex];
            if (graphScreen != null)
            {
                var graphCounter = graphScreen.Q<Label>(className: "header-counter");
                if (graphCounter != null) graphCounter.text = lesson.TargetId;
                var equationMain = graphScreen.Q<Label>(className: "equation-main");
                if (equationMain != null) equationMain.text = lesson.ObserveGraphTitle;
                var formulaTitle = graphScreen.Q<Label>(className: "graph-formula-title");
                if (formulaTitle != null) formulaTitle.text = lesson.ObserveGraphTitle;
                var domainLabel = graphScreen.Q<Label>(className: "equation-domain")
                    ?? graphScreen.Q<Label>(className: "graph-domain-text");
                if (domainLabel != null) domainLabel.text = lesson.ObserveGraphDomain;
                var noteLabel = graphScreen.Q<Label>(className: "observe-hint-copy")
                    ?? graphScreen.Q<Label>(className: "note-copy");
                if (noteLabel != null) noteLabel.text = lesson.ObserveGraphNote;
            }

            var regionsScreen = _flowScreens[FlowRegionsScreenIndex];
            if (regionsScreen != null)
            {
                var isWs01 = string.Equals(lesson.TargetId, Ws01TargetId, StringComparison.Ordinal);
                var isWs02 = string.Equals(lesson.TargetId, Ws02TargetId, StringComparison.Ordinal);
                var isWs03 = string.Equals(lesson.TargetId, Ws03TargetId, StringComparison.Ordinal);
                SetClass(regionsScreen.Q<VisualElement>("regions-ws01-plot"), HiddenClass, !isWs01);
                SetClass(regionsScreen.Q<VisualElement>("regions-ws02-plot"), HiddenClass, !isWs02);
                SetClass(regionsScreen.Q<VisualElement>("regions-ws03-plot"), HiddenClass, !isWs03);
                if (isWs01) _regionsWs01Canvas?.MarkDirtyRepaint();
                else if (isWs02) _regionsWs02Canvas?.MarkDirtyRepaint();
                else if (isWs03) _regionsWs03Canvas?.MarkDirtyRepaint();

                var arEq = regionsScreen.Q<Label>(className: "ar-graph-equation");
                if (arEq != null) arEq.text = lesson.ObserveGraphTitle;
                var regionsCaption = regionsScreen.Q<Label>(className: "graph-caption");
                if (regionsCaption != null)
                {
                    regionsCaption.text = isWs01
                        ? "Hai phần miền đối xứng qua điểm (π, 0)"
                        : isWs02
                            ? "Parabol y = 2x − x² trên đoạn [0, 2]"
                            : "Miền giới hạn bởi y = √x và y = x² trên [0, 1]";
                }
            }

            var resultScreen = _flowScreens[FlowResultScreenIndex];
            if (resultScreen != null)
            {
                var headerTitle = resultScreen.Q<Label>(className: "mock-header-title");
                if (headerTitle != null) headerTitle.text = $"{lesson.TargetId} · Kết quả";
                var subheading = resultScreen.Q<Label>(className: "result-subheading");
                if (subheading != null) subheading.text = $"Dự đoán {lesson.TargetId}";
                var formulaLabel = resultScreen.Q<Label>(className: "result-formula-text");
                if (formulaLabel != null) formulaLabel.text = lesson.ResultFormula;
            }

            var detailsScreen = _flowScreens[FlowDetailsScreenIndex];
            if (detailsScreen != null)
            {
                var headerTitle = detailsScreen.Q<Label>(className: "mock-header-title");
                if (headerTitle != null) headerTitle.text = $"{lesson.TargetId} · Chi tiết";
            }

            var exploreScreen = _flowScreens[FlowExploreScreenIndex];
            if (exploreScreen != null)
            {
                var exploreCounter = exploreScreen.Q<Label>(className: "header-counter");
                if (exploreCounter != null) exploreCounter.text = lesson.TargetId;
                var arEq = exploreScreen.Q<Label>(className: "ar-graph-equation");
                if (arEq != null) arEq.text = lesson.ObserveGraphTitle;
                var noteLabel = exploreScreen.Q<Label>(className: "note-copy");
                if (noteLabel != null) noteLabel.text = lesson.ExploreNote;
            }
        }

        private void HandleUnsupportedLessonSelected()
        {
            ButtonFeedbackRequested?.Invoke();
            ResetAllDragRotationsImmediate();
            ResetArZoomImmediate();
            _currentLesson = null;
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
            ShowFeedback("Hiện tại ứng dụng chỉ hỗ trợ Bài 1 (WS-01) và Bài 2 (WS-02).");
        }

        private void HandleStartLessonFlow()
        {
            if (!HasSelectedLesson)
            {
                ShowFeedback("Hãy chọn bài tập trước khi bắt đầu.");
                return;
            }

            ClearFeedback();
            ShowFlowScreen(1);
        }

        private void HandleFlowScanContinue()
        {
            if (!HasSelectedLesson)
            {
                ShowFeedback("Chưa chọn bài tập. Hãy quay lại và chọn bài tập.");
                return;
            }

            IsScanning = true;
            SetFlowScanStatus($"Đang tìm marker {_selectedWorksheetId}...");
            if (IsSelectedWorksheetTracked)
            {
                CompleteSelectedWorksheetScan();
            }
            else
            {
                ShowFeedback($"Chưa nhận diện {_selectedWorksheetId}. Hãy đưa đúng phiếu vào vùng camera.");
            }
        }

        private void HandleFlowAxisContinue()
        {
            if (!_hasScannedSelectedWorksheet)
            {
                ShowFeedback($"Hãy quét đúng marker {_selectedWorksheetId} trước khi xem đồ thị.");
                return;
            }

            if (!_flowAxisConfirmed)
            {
                ShowFeedback("Hãy chọn trục Ox để tiếp tục.");
                return;
            }

            ShowFlowScreen(FlowRegionsScreenIndex);
        }

        private void HandleExploreArEntered()
        {
            ShowFlowScreen(FlowExploreScreenIndex);
            if (_currentFlowScreenIndex == FlowExploreScreenIndex)
            {
                MarkCurrentLessonCompleted();
            }
        }

        private void MarkCurrentLessonCompleted()
        {
            if (_currentLesson == null)
            {
                Debug.LogError("Không thể đánh dấu hoàn thành khi chưa chọn bài tập.", this);
                return;
            }

            var lessonIndex = Array.IndexOf(Lessons, _currentLesson);
            if (lessonIndex < 0 || _lessonCompletionBadges == null || lessonIndex >= _lessonCompletionBadges.Length)
            {
                Debug.LogError($"Không thể cập nhật trạng thái hoàn thành của {_currentLesson.TargetId}.", this);
                return;
            }

            var prefsKey = LessonCompletionPrefsPrefix + _currentLesson.TargetId;
            if (PlayerPrefs.GetInt(prefsKey, 0) != 1)
            {
                PlayerPrefs.SetInt(prefsKey, 1);
                PlayerPrefs.Save();
            }

            SetElementVisible(_lessonCompletionBadges[lessonIndex], true);
        }

        private void RefreshLessonCompletionBadges()
        {
            if (_lessonCompletionBadges == null)
            {
                return;
            }

            for (var i = 0; i < _lessonCompletionBadges.Length && i < Lessons.Length; i++)
            {
                var prefsKey = LessonCompletionPrefsPrefix + Lessons[i].TargetId;
                SetElementVisible(_lessonCompletionBadges[i], PlayerPrefs.GetInt(prefsKey, 0) == 1);
            }
        }

        private void HandleClearProgressRequested()
        {
            ButtonFeedbackRequested?.Invoke();
            SetElementVisible(_clearProgressDialog, true);
        }

        private void HandleClearProgressCancelled()
        {
            ButtonFeedbackRequested?.Invoke();
            SetElementVisible(_clearProgressDialog, false);
        }

        private void HandleClearProgressConfirmed()
        {
            ButtonFeedbackRequested?.Invoke();
            for (var i = 0; i < Lessons.Length; i++)
            {
                PlayerPrefs.DeleteKey(LessonCompletionPrefsPrefix + Lessons[i].TargetId);
            }

            PlayerPrefs.Save();
            RefreshLessonCompletionBadges();
            SetElementVisible(_clearProgressDialog, false);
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
                ShowFeedback($"Hãy quét đúng marker {_selectedWorksheetId} trước khi chọn trục quay.");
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

        private bool HasSelectedLesson => _currentLesson != null;

        private bool IsSelectedWorksheetTracked =>
            HasSelectedLesson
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

            UpdatePredictionProgressNodes();
            ClearFeedback();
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
            UpdatePredictionProgressNodes();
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
                var correctIndexes = _currentLesson != null ? _currentLesson.CorrectIndexes : CorrectAnswerIndexes;
                if (answerIndex == correctIndexes[questionIndex])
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
                var correctIndexes = _currentLesson != null ? _currentLesson.CorrectIndexes : CorrectAnswerIndexes;
                var correctAnswerIndex = correctIndexes[questionIndex];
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
                    _graphRenderer?.SetLayerVisible(GraphLayer.Axes, true);
                    _graphRenderer?.SetLayerVisible(GraphLayer.Area, true);
                }
                else if (CurrentStep != ARMathUIStep.ScanWorksheet)
                {
                    ClearFeedback();
                }
            }
            else if (_currentFlowScreenIndex >= FlowGraphScreenIndex || CurrentStep != ARMathUIStep.ScanWorksheet)
            {
                ResetAllDragRotationsImmediate();
                ShowFeedback("Mất dấu phiếu bài tập, hãy đưa camera hướng về phiếu.");
            }
            else
            {
                ResetAllDragRotationsImmediate();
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
            _wasTracked = true;
            IsScanning = false;
            ClearFeedback();
            SetFlowScanStatus($"Đã nhận diện marker {_selectedWorksheetId}.");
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
            if (!HasSelectedLesson)
            {
                ShowFeedback("Chưa chọn cấu hình đồ thị.");
                return false;
            }

            if (_graphRenderer == null)
            {
                Debug.LogError($"Không thể vẽ đồ thị {_selectedWorksheetId} vì chưa gán GraphRenderer.", this);
                ShowFeedback("Không thể vẽ đồ thị vì chưa gán GraphRenderer.");
                return false;
            }

            if (_targetOrigin == null)
            {
                ShowFeedback($"Không tìm thấy nguồn gốc tọa độ của marker {_selectedWorksheetId}.");
                return false;
            }

            ResetAllDragRotationsImmediate();
            ResetArZoomImmediate();
            var error = string.IsNullOrEmpty(_currentLesson.LowerExpression)
                ? _graphRenderer.Draw(_currentLesson.Expression, _currentLesson.A, _currentLesson.B, _targetOrigin.OriginTransform)
                : _graphRenderer.Draw(_currentLesson.Expression, _currentLesson.LowerExpression, _currentLesson.A, _currentLesson.B, _targetOrigin.OriginTransform);
            if (!string.IsNullOrEmpty(error))
            {
                ShowFeedback(error);
                Debug.LogError($"Không thể vẽ đồ thị {_selectedWorksheetId}: {error}", this);
                return false;
            }

            var axesError = _graphRenderer.SetAxes(_currentLesson.Axes);
            if (!string.IsNullOrEmpty(axesError))
            {
                Debug.LogError($"Không thể vẽ trục tọa độ {_selectedWorksheetId}: {axesError}", this);
            }

            _hasDrawnGraph = true;
            return true;
        }

        private bool EnsureGraphDrawn()
        {
            if (!_hasScannedSelectedWorksheet)
            {
                ShowFeedback($"Hãy quét đúng marker {_selectedWorksheetId} trước khi hiển thị đồ thị.");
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
            _graphRenderer.SetLayerVisible(GraphLayer.Axes, true);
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
            _graphRenderer.SetLayerVisible(GraphLayer.Axes, true);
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
            _graphRenderer.SetLayerVisible(GraphLayer.Radii, false);
            _graphRenderer.SetLayerVisible(GraphLayer.Axes, false);
        }

        private void ApplyStep3Layers()
        {
            if (_graphRenderer == null)
            {
                return;
            }

            _graphRenderer.SetLayerVisible(GraphLayer.Curve, true);
            _graphRenderer.SetLayerVisible(GraphLayer.Axes, true);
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

        private void CacheRotatableGraphTransform()
        {
            var candidate = (_graphRenderer as Component)?.transform;
            if (candidate == null && _graphRendererSource != null)
            {
                candidate = _graphRendererSource.transform;
            }

            if (candidate != null && _targetOrigin != null && candidate == _targetOrigin.OriginTransform)
            {
                _rotatableGraphTransform = null;
                return;
            }

            _rotatableGraphTransform = candidate;
        }

        private void RegisterDragPointerCallbacks()
        {
            _regionsArDragSurface = _root.Q<VisualElement>("regions-ar-drag-surface");
            _exploreArDragSurface = _root.Q<VisualElement>("explore-ar-drag-surface");

            _arPointerDownCallback ??= HandleArPointerDown;
            _arPointerMoveCallback ??= HandleArPointerMove;
            _arPointerUpCallback ??= HandleArPointerUp;
            _arPointerCancelCallback ??= HandleArPointerCancel;
            _arPointerCaptureOutCallback ??= HandleArPointerCaptureOut;
            _arWheelCallback ??= HandleArWheel;

            RegisterArSurface(_regionsArDragSurface);
            RegisterArSurface(_exploreArDragSurface);

            _regionsPlotTargets = new[]
            {
                _root.Q<VisualElement>("regions-ws01-plot"),
                _root.Q<VisualElement>("regions-ws02-plot"),
                _root.Q<VisualElement>("regions-ws03-plot"),
            };
            _regionsPlotCanvases = new[]
            {
                _regionsWs01Canvas,
                _regionsWs02Canvas,
                _regionsWs03Canvas,
            };

            _canvasPointerDownCallback ??= HandleCanvasPointerDown;
            _canvasPointerMoveCallback ??= HandleCanvasPointerMove;
            _canvasPointerUpCallback ??= HandleCanvasPointerUp;
            _canvasPointerCancelCallback ??= HandleCanvasPointerCancel;
            _canvasPointerCaptureOutCallback ??= HandleCanvasPointerCaptureOut;

            for (var i = 0; i < _regionsPlotTargets.Length; i++)
            {
                var plot = _regionsPlotTargets[i];
                if (plot == null) continue;
                plot.RegisterCallback(_canvasPointerDownCallback);
                plot.RegisterCallback(_canvasPointerMoveCallback);
                plot.RegisterCallback(_canvasPointerUpCallback);
                plot.RegisterCallback(_canvasPointerCancelCallback);
                plot.RegisterCallback(_canvasPointerCaptureOutCallback);
            }
        }

        private void RegisterArSurface(VisualElement surface)
        {
            if (surface == null) return;
            surface.RegisterCallback(_arPointerDownCallback);
            surface.RegisterCallback(_arPointerMoveCallback);
            surface.RegisterCallback(_arPointerUpCallback);
            surface.RegisterCallback(_arPointerCancelCallback);
            surface.RegisterCallback(_arPointerCaptureOutCallback);
            surface.RegisterCallback(_arWheelCallback);
        }

        private void UnregisterDragPointerCallbacks()
        {
            UnregisterArSurface(_regionsArDragSurface);
            UnregisterArSurface(_exploreArDragSurface);

            if (_regionsPlotTargets != null && _canvasPointerDownCallback != null)
            {
                for (var i = 0; i < _regionsPlotTargets.Length; i++)
                {
                    var plot = _regionsPlotTargets[i];
                    if (plot == null) continue;
                    plot.UnregisterCallback(_canvasPointerDownCallback);
                    plot.UnregisterCallback(_canvasPointerMoveCallback);
                    plot.UnregisterCallback(_canvasPointerUpCallback);
                    plot.UnregisterCallback(_canvasPointerCancelCallback);
                    plot.UnregisterCallback(_canvasPointerCaptureOutCallback);
                }
            }

            _regionsArDragSurface = null;
            _exploreArDragSurface = null;
            _regionsPlotTargets = null;
            _regionsPlotCanvases = null;
            _activeArDragSurface = null;
            _activeCanvasPlot = null;
            _activeCanvasElement = null;
        }

        private void UnregisterArSurface(VisualElement surface)
        {
            if (surface == null || _arPointerDownCallback == null) return;
            surface.UnregisterCallback(_arPointerDownCallback);
            surface.UnregisterCallback(_arPointerMoveCallback);
            surface.UnregisterCallback(_arPointerUpCallback);
            surface.UnregisterCallback(_arPointerCancelCallback);
            surface.UnregisterCallback(_arPointerCaptureOutCallback);
            if (_arWheelCallback != null)
            {
                surface.UnregisterCallback(_arWheelCallback);
            }
        }

        private bool IsValidArDragSurfaceForCurrentScreen(VisualElement surface)
        {
            if (surface == null) return false;
            if (surface == _regionsArDragSurface) return _currentFlowScreenIndex == FlowRegionsScreenIndex;
            if (surface == _exploreArDragSurface) return _currentFlowScreenIndex == FlowExploreScreenIndex;
            return false;
        }

        private void EnsureGraphBaseScaleCaptured()
        {
            if (_hasGraphBaseScale || _rotatableGraphTransform == null)
            {
                return;
            }

            if (_targetOrigin != null && _rotatableGraphTransform == _targetOrigin.OriginTransform)
            {
                return;
            }

            _graphBaseLocalScale = _rotatableGraphTransform.localScale;
            _hasGraphBaseScale = true;
        }

        private void SetArZoomScale(float scale)
        {
            _arZoomScale = Mathf.Clamp(scale, MinArZoomScale, MaxArZoomScale);
            if (_rotatableGraphTransform == null || !_hasGraphBaseScale)
            {
                return;
            }

            if (_targetOrigin != null && _rotatableGraphTransform == _targetOrigin.OriginTransform)
            {
                return;
            }

            _rotatableGraphTransform.localScale = _graphBaseLocalScale * _arZoomScale;
        }

        private void HandleArPointerDown(PointerDownEvent evt)
        {
            if (evt == null) return;
            if (evt.pointerType == UnityEngine.UIElements.PointerType.mouse && evt.button != 0) return;

            var surface = evt.currentTarget as VisualElement;
            if (!IsValidArDragSurfaceForCurrentScreen(surface) || !IsSelectedWorksheetTracked) return;

            var pointerPos = new Vector2(evt.position.x, evt.position.y);

            if (_activeArPointerId < 0)
            {
                if (!_hasGraphBasePose && _rotatableGraphTransform != null
                    && (_targetOrigin == null || _rotatableGraphTransform != _targetOrigin.OriginTransform))
                {
                    _graphBaseLocalRotation = _rotatableGraphTransform.localRotation;
                    _hasGraphBasePose = true;
                }

                _isArDragging = true;
                _isArPinching = false;
                _isArReturning = false;
                _arTapCandidate = true;
                _activeArPointerId = evt.pointerId;
                _arPointerPosition = pointerPos;
                _activeArDragSurface = surface;
                _arDragStartPointerPosition = pointerPos;
                _arTapStartPosition = pointerPos;
                _arDragStartYaw = _dragYawDegrees;
                _arDragStartPitch = _dragPitchDegrees;
                surface.CapturePointer(evt.pointerId);
                evt.StopPropagation();
                return;
            }

            if (_secondaryArPointerId < 0 && evt.pointerId != _activeArPointerId && surface == _activeArDragSurface)
            {
                _isArDragging = false;
                _isArReturning = false;
                _arTapCandidate = false;
                _secondaryArPointerId = evt.pointerId;
                _secondaryArPointerPosition = pointerPos;
                _isArPinching = true;

                EnsureGraphBaseScaleCaptured();
                _pinchStartDistance = Vector2.Distance(_arPointerPosition, _secondaryArPointerPosition);
                _pinchStartZoomScale = _arZoomScale;

                surface.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            }
        }

        private void HandleArPointerMove(PointerMoveEvent evt)
        {
            if (evt == null) return;

            if (_isArPinching)
            {
                _arTapCandidate = false;
                var pos = new Vector2(evt.position.x, evt.position.y);
                if (evt.pointerId == _activeArPointerId)
                {
                    _arPointerPosition = pos;
                }
                else if (evt.pointerId == _secondaryArPointerId)
                {
                    _secondaryArPointerPosition = pos;
                }
                else
                {
                    return;
                }

                var currentDistance = Vector2.Distance(_arPointerPosition, _secondaryArPointerPosition);
                if (_pinchStartDistance <= MinPinchDistancePixels)
                {
                    if (currentDistance > MinPinchDistancePixels)
                    {
                        _pinchStartDistance = currentDistance;
                        _pinchStartZoomScale = _arZoomScale;
                    }
                }
                else
                {
                    SetArZoomScale(_pinchStartZoomScale * (currentDistance / _pinchStartDistance));
                }

                evt.StopPropagation();
                return;
            }

            if (!_isArDragging || evt.pointerId != _activeArPointerId) return;

            _arPointerPosition = new Vector2(evt.position.x, evt.position.y);
            if ((_arPointerPosition - _arTapStartPosition).sqrMagnitude
                > ArTapMovementThreshold * ArTapMovementThreshold)
            {
                _arTapCandidate = false;
            }

            var deltaX = _arPointerPosition.x - _arDragStartPointerPosition.x;
            var deltaY = _arPointerPosition.y - _arDragStartPointerPosition.y;
            _dragYawDegrees = Mathf.Clamp(
                _arDragStartYaw - deltaX * DragRotationSensitivity,
                -MaxArDragYawDegrees,
                MaxArDragYawDegrees);
            _dragPitchDegrees = Mathf.Clamp(
                _arDragStartPitch + deltaY * DragRotationSensitivity,
                -MaxArDragPitchDegrees,
                MaxArDragPitchDegrees);

            ApplyArDragRotation();
            evt.StopPropagation();
        }

        private void HandleArPointerUp(PointerUpEvent evt)
        {
            if (evt == null) return;
            var pointerPosition = new Vector2(evt.position.x, evt.position.y);
            if (_arTapCandidate
                && !_isArPinching
                && evt.pointerId == _activeArPointerId
                && evt.currentTarget == _activeArDragSurface
                && (pointerPosition - _arTapStartPosition).sqrMagnitude
                    <= ArTapMovementThreshold * ArTapMovementThreshold)
            {
                ShowHotspotAt(pointerPosition);
            }

            if (HandleArPointerEnded(evt.pointerId, evt.currentTarget as VisualElement))
            {
                evt.StopPropagation();
            }
        }

        private void HandleArPointerCancel(PointerCancelEvent evt)
        {
            if (evt == null) return;
            if (HandleArPointerEnded(evt.pointerId, evt.currentTarget as VisualElement))
            {
                evt.StopPropagation();
            }
        }

        private void HandleArPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            if (evt == null) return;
            HandleArPointerEnded(evt.pointerId, evt.currentTarget as VisualElement);
        }

        private bool HandleArPointerEnded(int pointerId, VisualElement eventSurface)
        {
            if (pointerId < 0 || (pointerId != _activeArPointerId && pointerId != _secondaryArPointerId))
            {
                return false;
            }

            if (eventSurface != null && eventSurface != _activeArDragSurface)
            {
                return false;
            }

            _arTapCandidate = false;
            var surface = _activeArDragSurface;
            if (_isArPinching)
            {
                _isArPinching = false;
                if (pointerId == _activeArPointerId)
                {
                    _activeArPointerId = _secondaryArPointerId;
                    _arPointerPosition = _secondaryArPointerPosition;
                }

                _secondaryArPointerId = -1;
                if (surface != null && surface.HasPointerCapture(pointerId))
                {
                    surface.ReleasePointer(pointerId);
                }

                _isArDragging = true;
                _isArReturning = false;
                _arDragStartPointerPosition = _arPointerPosition;
                _arDragStartYaw = _dragYawDegrees;
                _arDragStartPitch = _dragPitchDegrees;
                return true;
            }

            if (!_isArDragging || pointerId != _activeArPointerId)
            {
                return false;
            }

            FinishArDrag();
            return true;
        }

        private void HandleArWheel(WheelEvent evt)
        {
            if (evt == null || Mathf.Approximately(evt.delta.y, 0f)) return;

            var surface = evt.currentTarget as VisualElement;
            if (!IsValidArDragSurfaceForCurrentScreen(surface) || !IsSelectedWorksheetTracked) return;

            EnsureGraphBaseScaleCaptured();
            var factor = 1f - Mathf.Clamp(evt.delta.y, -5f, 5f) * WheelZoomSensitivity;
            SetArZoomScale(_arZoomScale * factor);
            evt.StopPropagation();
        }

        private void ShowHotspotAt(Vector2 panelPosition)
        {
            if (_root?.panel == null)
            {
                return;
            }

            if (!(_graphRenderer is IHotspotProvider provider))
            {
                Debug.LogError("GraphRenderer chưa cung cấp dữ liệu hotspot.", this);
                return;
            }

            if (provider.Space == null)
            {
                Debug.LogError("Không thể xác định vị trí hotspot vì GraphRenderer chưa có không gian tọa độ.", this);
                return;
            }

            var camera = Camera.main;
            if (camera == null)
            {
                Debug.LogError("Không thể hiện thông tin điểm chạm vì không tìm thấy camera chính.", this);
                return;
            }

            var bestDistanceSquared = HotspotHitRadius * HotspotHitRadius;
            var closestHotspot = default(HotspotInfo);
            var hasClosestHotspot = false;
            IReadOnlyList<HotspotInfo> hotspots = provider.GetHotspots();
            if (hotspots == null)
            {
                Debug.LogError("GraphRenderer trả về danh sách hotspot rỗng.", this);
                return;
            }

            foreach (var hotspot in hotspots)
            {
                var worldPosition = provider.Space.TransformPoint(hotspot.LocalPosition);
                var projectedPosition = camera.WorldToScreenPoint(worldPosition);
                if (projectedPosition.z <= 0f)
                {
                    continue;
                }

                var hotspotPanelPosition = RuntimePanelUtils.CameraTransformWorldToPanel(
                    _root.panel,
                    worldPosition,
                    camera);
                var distanceSquared = (hotspotPanelPosition - panelPosition).sqrMagnitude;
                if (distanceSquared > bestDistanceSquared)
                {
                    continue;
                }

                bestDistanceSquared = distanceSquared;
                closestHotspot = hotspot;
                hasClosestHotspot = true;
            }

            if (hasClosestHotspot)
            {
                var message = FormatHotspotMessage(closestHotspot);
                if (!string.IsNullOrEmpty(message))
                {
                    ShowFeedback(message, false);
                }
            }
            else if (_feedbackBanner?.ClassListContains("feedback-banner--info") == true)
            {
                ClearFeedback();
            }
        }

        private static string FormatHotspotMessage(HotspotInfo hotspot)
        {
            switch (hotspot.Kind)
            {
                case HotspotKind.Curve:
                    return $"y = {FormatMathExpression(hotspot.Expression)}\n"
                        + $"{FormatCoordinate("x", hotspot.LocalPosition.x)}, "
                        + FormatCoordinate("y", hotspot.LocalPosition.z);
                case HotspotKind.LowerCurve:
                    return $"Đồ thị dưới: y = {FormatMathExpression(hotspot.Expression)}\n"
                        + $"{FormatCoordinate("x", hotspot.LocalPosition.x)}, "
                        + FormatCoordinate("y", hotspot.LocalPosition.z);
                case HotspotKind.LowerBound:
                    return $"Cận dưới: a = {FormatMathNumber(hotspot.Value)}";
                case HotspotKind.UpperBound:
                    return $"Cận trên: b = {FormatMathNumber(hotspot.Value)}";
                case HotspotKind.OuterRadius:
                    return $"Bán kính ngoài: R = {FormatMathNumber(hotspot.Value)}";
                case HotspotKind.InnerRadius:
                    return $"Bán kính trong: r = {FormatMathNumber(hotspot.Value)}";
                default:
                    return null;
            }
        }

        private static string FormatCoordinate(string name, float value)
        {
            var isExact = Mathf.Abs(value) < 0.00005f
                || Mathf.Abs(value * 4f - Mathf.Round(value * 4f)) <= 0.001f
                || TryFormatPiMultiple(value, out _);
            return $"{name} {(isExact ? "=" : "≈")} {FormatMathNumber(value)}";
        }

        private static string FormatMathNumber(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return value.ToString(CultureInfo.InvariantCulture);
            }

            if (Mathf.Abs(value) < 0.00005f)
            {
                return "0";
            }

            if (TryFormatPiMultiple(value, out var piText))
            {
                return piText;
            }

            var text = value.ToString("0.####", CultureInfo.InvariantCulture);
            if (text == "-0" || text == "0")
            {
                return "0";
            }

            return text.StartsWith("-", StringComparison.Ordinal) ? "−" + text.Substring(1) : text;
        }

        private static bool TryFormatPiMultiple(float value, out string text)
        {
            const float tolerance = 0.001f;
            var magnitude = Mathf.Abs(value);
            string positive;
            if (Mathf.Abs(magnitude - Mathf.PI * 0.25f) <= tolerance)
            {
                positive = "π/4";
            }
            else if (Mathf.Abs(magnitude - Mathf.PI * 0.5f) <= tolerance)
            {
                positive = "π/2";
            }
            else if (Mathf.Abs(magnitude - Mathf.PI) <= tolerance)
            {
                positive = "π";
            }
            else if (Mathf.Abs(magnitude - Mathf.PI * 1.5f) <= tolerance)
            {
                positive = "3π/2";
            }
            else if (Mathf.Abs(magnitude - Mathf.PI * 2f) <= tolerance)
            {
                positive = "2π";
            }
            else
            {
                text = null;
                return false;
            }

            text = value < 0f ? "−" + positive : positive;
            return true;
        }

        private static string FormatMathExpression(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
            {
                return string.Empty;
            }

            return new MathExpressionFormatter(expression).Format();
        }

        private struct MathPart
        {
            public string Text;
            public bool IsNumber;
            public bool IsAtomic;
            public bool IsGrouped;
            public bool IsNegative;
            public string PowerKey;
            public string PowerBaseText;
            public bool PowerBaseIsAtomic;
            public bool PowerBaseIsGrouped;
            public int PowerExponent;
        }

        private sealed class MathExpressionFormatter
        {
            private readonly string _expression;
            private int _position;
            private bool _failed;

            public MathExpressionFormatter(string expression)
            {
                _expression = expression;
            }

            public string Format()
            {
                var part = ParseAddition();
                SkipWhitespace();
                if (_failed || _position != _expression.Length)
                {
                    return _expression.Trim();
                }

                return part.IsNegative ? "−" + part.Text : part.Text;
            }

            private MathPart ParseAddition()
            {
                var first = ParseMultiplication();
                SkipWhitespace();
                if (!IsCurrent('+') && !IsCurrent('-'))
                {
                    return first;
                }

                var text = new StringBuilder();
                text.Append(first.IsNegative ? "−" : string.Empty).Append(first.Text);
                while (true)
                {
                    SkipWhitespace();
                    if (!IsCurrent('+') && !IsCurrent('-'))
                    {
                        break;
                    }

                    var operation = _expression[_position++];
                    var next = ParseMultiplication();
                    var isNegative = next.IsNegative ^ operation == '-';
                    text.Append(isNegative ? " − " : " + ").Append(next.Text);
                }

                return Composite(text.ToString());
            }

            private MathPart ParseMultiplication()
            {
                var first = ParseUnary();
                var factors = new List<MathPart> { first };
                while (true)
                {
                    SkipWhitespace();
                    if (!IsCurrent('*') || IsCurrent('*', 1))
                    {
                        break;
                    }

                    _position++;
                    factors.Add(ParseUnary());
                }

                if (factors.Count == 1)
                {
                    return first;
                }

                var isNegative = false;
                var numericFactors = new List<MathPart>();
                var otherFactors = new List<MathPart>();
                foreach (var factor in factors)
                {
                    isNegative ^= factor.IsNegative;
                    var positiveFactor = factor;
                    positiveFactor.IsNegative = false;
                    if (positiveFactor.IsNumber)
                    {
                        numericFactors.Add(positiveFactor);
                    }
                    else
                    {
                        otherFactors.Add(positiveFactor);
                    }
                }

                var orderedFactors = new List<MathPart>(factors.Count);
                orderedFactors.AddRange(numericFactors);
                orderedFactors.AddRange(otherFactors);
                var reducedFactors = new List<MathPart>(orderedFactors.Count);
                foreach (var factor in orderedFactors)
                {
                    if (!factor.IsNumber && factor.PowerExponent > 0 && reducedFactors.Count > 0)
                    {
                        var previous = reducedFactors[reducedFactors.Count - 1];
                        if (!previous.IsNumber
                            && previous.PowerExponent > 0
                            && string.Equals(previous.PowerKey, factor.PowerKey, StringComparison.Ordinal)
                            && previous.PowerExponent <= int.MaxValue - factor.PowerExponent)
                        {
                            reducedFactors[reducedFactors.Count - 1] =
                                CreatePoweredPart(previous, previous.PowerExponent + factor.PowerExponent);
                            continue;
                        }
                    }

                    reducedFactors.Add(factor);
                }

                var text = new StringBuilder();
                for (var i = 0; i < reducedFactors.Count; i++)
                {
                    if (i > 0)
                    {
                        var previous = reducedFactors[i - 1];
                        var current = reducedFactors[i];
                        if (previous.IsNumber && current.IsNumber)
                        {
                            text.Append(" × ");
                        }
                        else if (!previous.IsAtomic && !previous.IsNumber)
                        {
                            text.Append(' ');
                        }
                    }

                    text.Append(reducedFactors[i].Text);
                }

                var product = Composite(text.ToString());
                product.IsNegative = isNegative;
                return product;
            }

            private MathPart ParseUnary()
            {
                SkipWhitespace();
                if (IsCurrent('+'))
                {
                    _position++;
                    return ParseUnary();
                }

                if (IsCurrent('-'))
                {
                    _position++;
                    var part = ParseUnary();
                    part.IsNegative = !part.IsNegative;
                    return part;
                }

                return ParsePower();
            }

            private MathPart ParsePower()
            {
                var part = ParsePrimary();
                SkipWhitespace();
                var powerLength = IsCurrent('*') && IsCurrent('*', 1) ? 2 : IsCurrent('^') ? 1 : 0;
                if (powerLength == 0)
                {
                    return part;
                }

                _position += powerLength;
                SkipWhitespace();
                var exponentStart = _position;
                while (_position < _expression.Length && char.IsDigit(_expression[_position]))
                {
                    _position++;
                }

                if (exponentStart == _position
                    || !int.TryParse(_expression.Substring(exponentStart, _position - exponentStart),
                        NumberStyles.None, CultureInfo.InvariantCulture, out var exponent))
                {
                    _failed = true;
                    return part;
                }

                return CreatePoweredPart(part, exponent);
            }

            private MathPart ParsePrimary()
            {
                SkipWhitespace();
                if (_position >= _expression.Length)
                {
                    _failed = true;
                    return Atom(string.Empty, false);
                }

                if (IsCurrent('('))
                {
                    _position++;
                    var inner = ParseAddition();
                    SkipWhitespace();
                    if (!IsCurrent(')'))
                    {
                        _failed = true;
                        return inner;
                    }

                    _position++;
                    var innerText = inner.IsNegative ? "−" + inner.Text : inner.Text;
                    var groupedText = "(" + innerText + ")";
                    return new MathPart
                    {
                        Text = groupedText,
                        IsGrouped = true,
                        PowerKey = "group:" + innerText,
                        PowerBaseText = groupedText,
                        PowerBaseIsGrouped = true,
                        PowerExponent = 1
                    };
                }

                if (char.IsDigit(_expression[_position]) || IsCurrent('.'))
                {
                    return ParseNumber();
                }

                if (char.IsLetter(_expression[_position]) || IsCurrent('_'))
                {
                    return ParseIdentifierOrFunction();
                }

                _failed = true;
                return Atom(_expression[_position++].ToString(), false);
            }

            private MathPart ParseNumber()
            {
                var start = _position;
                var foundDecimalPoint = false;
                while (_position < _expression.Length)
                {
                    var current = _expression[_position];
                    if (char.IsDigit(current))
                    {
                        _position++;
                    }
                    else if (current == '.' && !foundDecimalPoint)
                    {
                        foundDecimalPoint = true;
                        _position++;
                    }
                    else
                    {
                        break;
                    }
                }

                return Atom(_expression.Substring(start, _position - start), true);
            }

            private MathPart ParseIdentifierOrFunction()
            {
                var start = _position++;
                while (_position < _expression.Length
                    && (char.IsLetterOrDigit(_expression[_position]) || IsCurrent('_')))
                {
                    _position++;
                }

                var identifier = _expression.Substring(start, _position - start);
                SkipWhitespace();
                if (IsCurrent('('))
                {
                    _position++;
                    var argument = ParseAddition();
                    SkipWhitespace();
                    if (!IsCurrent(')'))
                    {
                        _failed = true;
                        return argument;
                    }

                    _position++;
                    return Function(identifier, argument);
                }

                if (string.Equals(identifier, "pi", StringComparison.OrdinalIgnoreCase))
                {
                    return Atom("π", false);
                }

                return Atom(identifier, false);
            }

            private static MathPart Function(string name, MathPart argument)
            {
                var argumentText = argument.IsNegative ? "−" + argument.Text : argument.Text;
                var isSqrt = string.Equals(name, "sqrt", StringComparison.OrdinalIgnoreCase);
                var isTrig = string.Equals(name, "sin", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, "cos", StringComparison.OrdinalIgnoreCase);
                var isPositiveAtomic = argument.IsAtomic && !argument.IsNegative;
                var isPositiveGrouped = argument.IsGrouped && !argument.IsNegative;
                string text;
                if (isSqrt)
                {
                    text = "√" + (isPositiveAtomic || isPositiveGrouped
                        ? argumentText
                        : "(" + argumentText + ")");
                }
                else if (isTrig)
                {
                    text = name + (isPositiveAtomic
                        ? " " + argumentText
                        : isPositiveGrouped
                            ? argumentText
                            : "(" + argumentText + ")");
                }
                else
                {
                    text = name + "(" + argumentText + ")";
                }

                return new MathPart
                {
                    Text = text,
                    PowerKey = "function:" + name + ":" + argumentText,
                    PowerBaseText = text,
                    PowerExponent = 1
                };
            }

            private static MathPart CreatePoweredPart(MathPart part, int exponent)
            {
                var baseText = part.PowerBaseText ?? part.Text;
                if (!part.PowerBaseIsAtomic && !part.PowerBaseIsGrouped)
                {
                    baseText = "(" + baseText + ")";
                }

                var exponentText = exponent.ToString(CultureInfo.InvariantCulture);
                var superscript = new StringBuilder(exponentText.Length);
                foreach (var digit in exponentText)
                {
                    switch (digit)
                    {
                        case '0': superscript.Append('⁰'); break;
                        case '1': superscript.Append('¹'); break;
                        case '2': superscript.Append('²'); break;
                        case '3': superscript.Append('³'); break;
                        case '4': superscript.Append('⁴'); break;
                        case '5': superscript.Append('⁵'); break;
                        case '6': superscript.Append('⁶'); break;
                        case '7': superscript.Append('⁷'); break;
                        case '8': superscript.Append('⁸'); break;
                        case '9': superscript.Append('⁹'); break;
                    }
                }

                return new MathPart
                {
                    Text = baseText + superscript,
                    IsNumber = part.IsNumber,
                    PowerKey = part.PowerKey,
                    PowerBaseText = part.PowerBaseText ?? part.Text,
                    PowerBaseIsAtomic = part.PowerBaseIsAtomic,
                    PowerBaseIsGrouped = part.PowerBaseIsGrouped,
                    PowerExponent = exponent
                };
            }

            private static MathPart Atom(string text, bool isNumber)
            {
                var key = isNumber ? "number:" + text : "symbol:" + text;
                return new MathPart
                {
                    Text = text,
                    IsNumber = isNumber,
                    IsAtomic = true,
                    PowerKey = key,
                    PowerBaseText = text,
                    PowerBaseIsAtomic = true,
                    PowerExponent = 1
                };
            }

            private static MathPart Composite(string text)
            {
                return new MathPart
                {
                    Text = text,
                    PowerKey = "composite:" + text,
                    PowerBaseText = text,
                    PowerExponent = 1
                };
            }

            private bool IsCurrent(char value, int offset = 0)
            {
                return _position + offset < _expression.Length && _expression[_position + offset] == value;
            }

            private void SkipWhitespace()
            {
                while (_position < _expression.Length && char.IsWhiteSpace(_expression[_position]))
                {
                    _position++;
                }
            }
        }

        private void FinishArDrag()
        {
            var surface = _activeArDragSurface;
            var pointerId = _activeArPointerId;
            _isArDragging = false;
            _arTapCandidate = false;
            _activeArPointerId = -1;
            _activeArDragSurface = null;

            if (surface != null && pointerId >= 0 && surface.HasPointerCapture(pointerId))
            {
                surface.ReleasePointer(pointerId);
            }

            if (!Mathf.Approximately(_dragYawDegrees, 0f) || !Mathf.Approximately(_dragPitchDegrees, 0f))
            {
                _isArReturning = true;
                _arReturnElapsed = 0f;
                _arReturnStartYaw = _dragYawDegrees;
                _arReturnStartPitch = _dragPitchDegrees;
            }
            else
            {
                RestoreBaseGraphPose();
            }
        }

        private void HandleCanvasPointerDown(PointerDownEvent evt)
        {
            if (evt == null || _isCanvasDragging || _currentFlowScreenIndex != FlowRegionsScreenIndex) return;
            if (evt.pointerType == UnityEngine.UIElements.PointerType.mouse && evt.button != 0) return;

            var plot = evt.currentTarget as VisualElement;
            if (plot == null || plot.ClassListContains(HiddenClass) || _regionsPlotTargets == null || _regionsPlotCanvases == null) return;

            VisualElement canvas = null;
            for (var i = 0; i < _regionsPlotTargets.Length; i++)
            {
                if (_regionsPlotTargets[i] == plot)
                {
                    canvas = _regionsPlotCanvases[i];
                    break;
                }
            }

            if (canvas == null) return;

            _isCanvasDragging = true;
            _isCanvasReturning = false;
            _activeCanvasPointerId = evt.pointerId;
            _activeCanvasPlot = plot;
            _activeCanvasElement = canvas;
            _canvasDragStartX = evt.position.x;
            _canvasDragStartDegrees = _canvasDragDegrees;
            plot.CapturePointer(evt.pointerId);
            evt.StopPropagation();
        }

        private void HandleCanvasPointerMove(PointerMoveEvent evt)
        {
            if (!_isCanvasDragging || evt == null || evt.pointerId != _activeCanvasPointerId || _activeCanvasElement == null) return;

            var deltaX = evt.position.x - _canvasDragStartX;
            _canvasDragDegrees = Mathf.Clamp(
                _canvasDragStartDegrees + deltaX * DragRotationSensitivity,
                -MaxCanvasDragDegrees,
                MaxCanvasDragDegrees);
            ApplyCanvasDragRotation(_activeCanvasElement, _canvasDragDegrees);
            evt.StopPropagation();
        }

        private void HandleCanvasPointerUp(PointerUpEvent evt)
        {
            if (!_isCanvasDragging || evt == null || evt.pointerId != _activeCanvasPointerId) return;
            FinishCanvasDrag();
            evt.StopPropagation();
        }

        private void HandleCanvasPointerCancel(PointerCancelEvent evt)
        {
            if (!_isCanvasDragging || evt == null || evt.pointerId != _activeCanvasPointerId) return;
            FinishCanvasDrag();
            evt.StopPropagation();
        }

        private void HandleCanvasPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            if (!_isCanvasDragging) return;
            if (evt != null && evt.currentTarget as VisualElement != _activeCanvasPlot) return;
            FinishCanvasDrag();
        }

        private void FinishCanvasDrag()
        {
            var plot = _activeCanvasPlot;
            var pointerId = _activeCanvasPointerId;
            _isCanvasDragging = false;
            _activeCanvasPointerId = -1;
            _activeCanvasPlot = null;

            if (plot != null && pointerId >= 0 && plot.HasPointerCapture(pointerId))
            {
                plot.ReleasePointer(pointerId);
            }

            if (!Mathf.Approximately(_canvasDragDegrees, 0f))
            {
                _isCanvasReturning = true;
                _canvasReturnElapsed = 0f;
                _canvasReturnStartDegrees = _canvasDragDegrees;
            }
            else if (_activeCanvasElement != null)
            {
                ApplyCanvasDragRotation(_activeCanvasElement, 0f);
                _activeCanvasElement = null;
            }
        }

        /// <summary>
        /// Cập nhật chuyển động hồi về góc ban đầu sau khi người dùng nhấc tay.
        /// </summary>
        public void StepDragReturn(float deltaTime)
        {
            if ((!_isArReturning && !_isCanvasReturning) || deltaTime <= 0f)
            {
                return;
            }

            if (_isArReturning)
            {
                _arReturnElapsed += deltaTime;
                var t = Mathf.Clamp01(_arReturnElapsed / DragReturnDurationSeconds);
                var inv = 1f - t;
                var eased = 1f - inv * inv * inv;
                if (t >= 1f)
                {
                    _dragYawDegrees = 0f;
                    _dragPitchDegrees = 0f;
                    _isArReturning = false;
                    RestoreBaseGraphPose();
                }
                else
                {
                    _dragYawDegrees = Mathf.Lerp(_arReturnStartYaw, 0f, eased);
                    _dragPitchDegrees = Mathf.Lerp(_arReturnStartPitch, 0f, eased);
                    ApplyArDragRotation();
                }
            }

            if (_isCanvasReturning)
            {
                _canvasReturnElapsed += deltaTime;
                var t = Mathf.Clamp01(_canvasReturnElapsed / DragReturnDurationSeconds);
                var inv = 1f - t;
                var eased = 1f - inv * inv * inv;
                if (t >= 1f)
                {
                    _canvasDragDegrees = 0f;
                    _isCanvasReturning = false;
                    if (_activeCanvasElement != null)
                    {
                        ApplyCanvasDragRotation(_activeCanvasElement, 0f);
                        _activeCanvasElement = null;
                    }
                }
                else
                {
                    _canvasDragDegrees = Mathf.Lerp(_canvasReturnStartDegrees, 0f, eased);
                    if (_activeCanvasElement != null)
                    {
                        ApplyCanvasDragRotation(_activeCanvasElement, _canvasDragDegrees);
                    }
                }
            }
        }

        private void ApplyArDragRotation()
        {
            if (_rotatableGraphTransform == null || !_hasGraphBasePose)
            {
                return;
            }

            if (_targetOrigin != null && _rotatableGraphTransform == _targetOrigin.OriginTransform)
            {
                return;
            }

            var yawRotation = Quaternion.AngleAxis(_dragYawDegrees, Vector3.up);
            var pitchRotation = Quaternion.AngleAxis(_dragPitchDegrees, Vector3.right);
            _rotatableGraphTransform.localRotation = _graphBaseLocalRotation * yawRotation * pitchRotation;
        }

        private void RestoreBaseGraphPose()
        {
            if (_hasGraphBasePose && _rotatableGraphTransform != null
                && (_targetOrigin == null || _rotatableGraphTransform != _targetOrigin.OriginTransform))
            {
                _rotatableGraphTransform.localRotation = _graphBaseLocalRotation;
            }

            _hasGraphBasePose = false;
        }

        private static void ApplyCanvasDragRotation(VisualElement canvas, float degrees)
        {
            if (canvas == null) return;
            canvas.style.rotate = new StyleRotate(new Rotate(new Angle(degrees, AngleUnit.Degree)));
        }

        private void ResetArZoomImmediate()
        {
            if (_hasGraphBaseScale && _rotatableGraphTransform != null
                && (_targetOrigin == null || _rotatableGraphTransform != _targetOrigin.OriginTransform))
            {
                _rotatableGraphTransform.localScale = _graphBaseLocalScale;
            }

            _hasGraphBaseScale = false;
            _arZoomScale = 1f;
            _pinchStartDistance = 0f;
            _pinchStartZoomScale = 1f;
        }

        private void ResetAllDragRotationsImmediate()
        {
            var surface = _activeArDragSurface;
            var primaryPointerId = _activeArPointerId;
            var secondaryPointerId = _secondaryArPointerId;
            _isArDragging = false;
            _isArPinching = false;
            _isArReturning = false;
            _arTapCandidate = false;
            _activeArPointerId = -1;
            _secondaryArPointerId = -1;
            _activeArDragSurface = null;

            if (surface != null && primaryPointerId >= 0 && surface.HasPointerCapture(primaryPointerId))
            {
                surface.ReleasePointer(primaryPointerId);
            }

            if (surface != null && secondaryPointerId >= 0 && surface.HasPointerCapture(secondaryPointerId))
            {
                surface.ReleasePointer(secondaryPointerId);
            }

            if (_activeCanvasPlot != null && _activeCanvasPointerId >= 0 && _activeCanvasPlot.HasPointerCapture(_activeCanvasPointerId))
            {
                _activeCanvasPlot.ReleasePointer(_activeCanvasPointerId);
            }

            _dragYawDegrees = 0f;
            _dragPitchDegrees = 0f;
            RestoreBaseGraphPose();

            _isCanvasDragging = false;
            _isCanvasReturning = false;
            _activeCanvasPointerId = -1;
            _activeCanvasPlot = null;
            _activeCanvasElement = null;
            _canvasDragDegrees = 0f;
            ApplyCanvasDragRotation(_regionsWs01Canvas, 0f);
            ApplyCanvasDragRotation(_regionsWs02Canvas, 0f);
            ApplyCanvasDragRotation(_regionsWs03Canvas, 0f);
        }
    }
}
