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
        private const float DragReturnDurationSeconds = 0.32f;
        public const float DefaultDirectConfirmDelaySeconds = 0.1f;
        private const float DirectConfirmDelayEpsilon = 1e-5f;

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
        [Tooltip("Thời gian giữ liên tục trạng thái nhận diện trực tiếp (giây) trước khi xác nhận marker để chống nhận nhầm")]
        [SerializeField, Range(0f, 1.5f)] private float _directConfirmDelaySeconds = DefaultDirectConfirmDelaySeconds;

        public float DirectConfirmDelaySeconds => Mathf.Max(0f, _directConfirmDelaySeconds);

        private enum ScanStatusKind
        {
            None,
            IdlePrompt,
            IdleReady,
            IdleExtendedOnly,
            ScanningSearching,
            ScanningExtendedOnly,
            ScanCompleted,
            TrackingLost
        }

        private readonly struct TrackingSnapshot
        {
            public TrackingSnapshot(
                bool hasOrigin,
                string activeTargetId,
                bool isTargetMatch,
                bool isDirectTracked,
                bool isExtendedTracked,
                Transform originTransform,
                bool canStartOrCompleteFreshScan,
                bool isMaintained)
            {
                HasOrigin = hasOrigin;
                ActiveTargetId = activeTargetId;
                IsTargetMatch = isTargetMatch;
                IsDirectTracked = isDirectTracked;
                IsExtendedTracked = isExtendedTracked;
                OriginTransform = originTransform;
                CanStartOrCompleteFreshScan = canStartOrCompleteFreshScan;
                IsMaintained = isMaintained;
            }

            public bool HasOrigin { get; }
            public string ActiveTargetId { get; }
            public bool IsTargetMatch { get; }
            public bool IsDirectTracked { get; }
            public bool IsExtendedTracked { get; }
            public Transform OriginTransform { get; }
            public bool CanStartOrCompleteFreshScan { get; }
            public bool IsMaintained { get; }
        }

        private ITargetOrigin _targetOrigin;
        private IWorksheetTracking _worksheetTracking;
        private Transform _activeOriginTransform;
        private IGraphRenderer _graphRenderer;
        private bool _hasDrawnGraph;
        private bool _hasScannedSelectedWorksheet;
        private bool _isGraphVisible;
        private bool _hasAppliedDiskCount;
        private int _lastAppliedDiskCount = -1;
        private string _lastDiskStackLessonId;
        private bool _flowAxisConfirmed;
        private bool _wasTracked;
        private bool _hasStarted;
        private bool _loggedMissingWorksheetTracking;
        private ScanStatusKind _lastScanStatusKind;
        private string _lastScanStatusTargetId;
        private string _pendingDirectWorksheetId;
        private float _pendingDirectSinceTime = -1f;
        private bool _isDirectConfirmed;
        private float? _trackingClockOverride;
        private bool? _trackingConfirmDelayOverride;
        private string _lastFlowScanStatusText;
        private string _lastFeedbackText;
        private bool _lastFeedbackIsWarning;
        private bool _lastFeedbackVisible;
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
        private readonly List<VisualElement> _ws01SinCanvases = new List<VisualElement>();
        private readonly List<VisualElement> _ws02ParabolaCanvases = new List<VisualElement>();
        private readonly List<VisualElement> _ws03TwoCurvesCanvases = new List<VisualElement>();
        private Button _lesson1Button;
        private Button _lesson2Button;
        private Button _lesson3Button;
        private Label[] _lessonCompletionBadges;
        private VisualElement _completedLessonDialog;
        private Label _completedDialogTitle;
        private Button _retryLessonButton;
        private Button _directExploreArButton;
        private Button _closeCompletedDialogButton;
        private EventCallback<PointerDownEvent> _completedDialogBackdropCallback;
        private bool _directExploreAfterScan;
        private bool _isDirectExploreSession;
        private Button _clearProgressButton;
        private Button _confirmClearProgressButton;
        private Button _cancelClearProgressButton;
        private VisualElement _clearProgressDialog;
        private Label _flowScanStatus;
        private Button _flowAxisOxButton;
        private Button _flowNextObserveButton;
        private Button _exploreTabAreaButton;
        private Button _exploreTabGraphButton;
        private Button _exploreTabDisksButton;
        private VisualElement _exploreDiskControls;
        private SliderInt _exploreDiskSlider;
        private Label _exploreDiskLabel;
        private Label _exploreModeNoteLabel;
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
        private VisualElement _regionsHotspotOverlay;
        private VisualElement _exploreHotspotOverlay;
        private VisualElement _hotspotPopover;
        private Label _hotspotPopoverText;
        private bool _isHotspotPopoverVisible;
        private Vector2 _hotspotPopoverAnchorPanelPos;
        private EventCallback<PointerDownEvent> _rootPointerDownCallback;
        private EventCallback<GeometryChangedEvent> _hotspotPopoverGeometryCallback;
        private readonly List<HotspotMarkerView> _regionsHotspotMarkers = new List<HotspotMarkerView>();
        private readonly List<HotspotMarkerView> _exploreHotspotMarkers = new List<HotspotMarkerView>();
        private int _selectedHotspotIndex = -1;

        private sealed class HotspotMarkerView
        {
            public VisualElement Root;
            public VisualElement Ring;
            public VisualElement Dot;
            public bool HasCachedData;
            public HotspotKind CachedKind;
            public bool CachedSelected;
        }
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

        public VisualElement Root => _root;
        public ARMathUIStep CurrentStep { get; private set; } = ARMathUIStep.ScanWorksheet;
        public RotationAxisOption SelectedAxis { get; private set; } = RotationAxisOption.Ox;
        public SolidViewMode ActiveViewMode { get; private set; } = SolidViewMode.Disks;
        public int DiskCount { get; private set; } = DefaultDiskCount;
        public bool IsScanning { get; private set; }
        public bool IsGraphVisible => _isGraphVisible;
        public bool IsMenuOpen { get; private set; }
        public string SelectedWorksheetId => _selectedWorksheetId;
        public bool IsDraggingArModel => _isArDragging;
        public bool IsReturningArModel => _isArReturning;
        public float DragYawDegrees => _dragYawDegrees;
        public float DragPitchDegrees => _dragPitchDegrees;
        public bool IsPinchingArModel => _isArPinching;
        public float ArZoomScale => _arZoomScale;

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

            if (_targetOriginSource is IWorksheetTracking worksheetTracking)
            {
                _worksheetTracking = worksheetTracking;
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
                if (HasSelectedLesson && _currentFlowScreenIndex != 0)
                {
                    _worksheetTracking?.RequestWorksheet(_selectedWorksheetId);
                }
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
            SyncHotspotMarkers();
        }

        private void LateUpdate()
        {
            if (!_isGraphVisible)
            {
                HideGraphLayers();
                HideAllHotspotMarkers();
            }
        }

        /// <summary>
        /// Đọc ảnh chụp trạng thái tracking từ IWorksheetTracking.
        /// Không fallback về ITargetOrigin.IsTracked vì IsTracked gộp cả ExtendedTracked.
        /// </summary>
        private TrackingSnapshot ReadTrackingSnapshot()
        {
            if (_worksheetTracking == null || !HasSelectedLesson)
            {
                return default;
            }

            var ws = _worksheetTracking.GetWorksheetSnapshot();
            var isRequestMatch = string.Equals(ws.RequestedId, _selectedWorksheetId, StringComparison.OrdinalIgnoreCase);
            var isResolvedMatch = !string.IsNullOrEmpty(ws.ResolvedId)
                && string.Equals(ws.ResolvedId, _selectedWorksheetId, StringComparison.OrdinalIgnoreCase);
            var now = _trackingClockOverride ?? Time.unscaledTime;
            var applyConfirmDelay = _trackingConfirmDelayOverride ?? Application.isPlaying;
            var hasActiveOrigin = ws.Origin != null && ws.Origin.gameObject.activeInHierarchy;
            var rawDirect = isRequestMatch && isResolvedMatch && ws.State == WorksheetTrackingState.Direct;
            var isDirect = EvaluateDirectConfirmation(
                rawDirect,
                _selectedWorksheetId,
                now,
                applyConfirmDelay,
                ref _pendingDirectWorksheetId,
                ref _pendingDirectSinceTime,
                ref _isDirectConfirmed);
            var isExtended = isRequestMatch && isResolvedMatch && ws.State == WorksheetTrackingState.Extended;
            var canCompleteFreshScan = isRequestMatch && ws.CanScan && isDirect;
            var isMaintained = isRequestMatch
                && isResolvedMatch
                && hasActiveOrigin
                && isDirect;

            return new TrackingSnapshot(
                hasOrigin: true,
                activeTargetId: ws.ResolvedId,
                isTargetMatch: isResolvedMatch,
                isDirectTracked: isDirect,
                isExtendedTracked: isExtended,
                originTransform: ws.Origin,
                canStartOrCompleteFreshScan: canCompleteFreshScan,
                isMaintained: isMaintained);
        }

        private void ResetDirectConfirmationState()
        {
            _pendingDirectWorksheetId = null;
            _pendingDirectSinceTime = -1f;
            _isDirectConfirmed = false;
        }

        private bool EvaluateDirectConfirmation(
            bool rawDirect,
            string targetId,
            float now,
            bool applyDelay,
            ref string pendingId,
            ref float pendingSinceTime,
            ref bool isConfirmed)
        {
            if (!rawDirect || string.IsNullOrEmpty(targetId))
            {
                pendingId = null;
                pendingSinceTime = -1f;
                isConfirmed = false;
                return false;
            }

            if (!applyDelay || DirectConfirmDelaySeconds <= 0f)
            {
                pendingId = targetId;
                pendingSinceTime = -1f;
                isConfirmed = true;
                return true;
            }

            if (!string.Equals(pendingId, targetId, StringComparison.OrdinalIgnoreCase))
            {
                pendingId = targetId;
                pendingSinceTime = now;
                isConfirmed = false;
                return false;
            }

            if (isConfirmed)
            {
                return true;
            }

            if (pendingSinceTime < 0f)
            {
                pendingSinceTime = now;
                return false;
            }

            if (now - pendingSinceTime + DirectConfirmDelayEpsilon < DirectConfirmDelaySeconds)
            {
                return false;
            }

            isConfirmed = true;
            return true;
        }

        private bool HasTrackingProvider => _worksheetTracking != null;

        private bool IsTrackingOriginTransform(Transform candidate)
        {
            return candidate != null
                && ((_targetOrigin != null && candidate == _targetOrigin.OriginTransform)
                    || (_activeOriginTransform != null && candidate == _activeOriginTransform));
        }

        /// <summary>
        /// Đồng bộ trạng thái tracking từ IWorksheetTracking (gọi tự động mỗi frame và có thể gọi trong EditMode test).
        /// </summary>
        public void SyncTrackingState()
        {
            SyncTrackingStateInternal();
        }

        /// <summary>
        /// Đồng bộ trạng thái tracking tại thời điểm unscaledTime với tùy chọn áp dụng độ trễ xác nhận Direct (dùng cho EditMode test).
        /// </summary>
        public void SyncTrackingState(float unscaledTime, bool applyConfirmDelay)
        {
            var previousClock = _trackingClockOverride;
            var previousDelay = _trackingConfirmDelayOverride;
            _trackingClockOverride = unscaledTime;
            _trackingConfirmDelayOverride = applyConfirmDelay;
            try
            {
                SyncTrackingStateInternal();
            }
            finally
            {
                _trackingClockOverride = previousClock;
                _trackingConfirmDelayOverride = previousDelay;
            }
        }

        private void SyncTrackingStateInternal()
        {
            if (!HasTrackingProvider)
            {
                return;
            }

            var snapshot = ReadTrackingSnapshot();
            if (IsScanning && _autoAdvanceWhenTracked)
            {
                TryCompleteScan(snapshot);
                if (!IsScanning)
                {
                    return;
                }
            }

            if (IsOnScanScreen())
            {
                _wasTracked = snapshot.IsMaintained;
                UpdateScanStatusFromSnapshot(snapshot);
                return;
            }

            var isMaintained = snapshot.IsMaintained;
            if (HasSelectedLesson && _hasScannedSelectedWorksheet && _hasDrawnGraph && IsOnGraphDisplayScreen())
            {
                if (isMaintained)
                {
                    if (!_wasTracked || !_isGraphVisible)
                    {
                        _wasTracked = true;
                        if (_lastScanStatusKind == ScanStatusKind.TrackingLost)
                        {
                            ClearFeedback();
                            ResetScanStatusCache();
                        }

                        ApplyCurrentGraphVisibility();
                    }
                }
                else if (_wasTracked || _isGraphVisible || _lastScanStatusKind != ScanStatusKind.TrackingLost)
                {
                    _wasTracked = false;
                    ApplyCurrentGraphVisibility();
                    SetScanStatusKey(ScanStatusKind.TrackingLost, _selectedWorksheetId);
                    ShowFeedback("Mất dấu phiếu bài tập, hãy đưa camera hướng về phiếu.");
                }
                else
                {
                    HideGraphLayers();
                    HideAllHotspotMarkers();
                }

                return;
            }

            if (isMaintained != _wasTracked)
            {
                _wasTracked = isMaintained;
                if (!isMaintained)
                {
                    ResetAllDragRotationsImmediate();
                }
                else if (_lastScanStatusKind == ScanStatusKind.TrackingLost)
                {
                    ClearFeedback();
                    ResetScanStatusCache();
                }
            }
        }

        /// <summary>
        /// Gán dependency qua code (hữu ích cho khởi tạo runtime hoặc unit test).
        /// </summary>
        public void SetDependencies(ITargetOrigin targetOrigin, IGraphRenderer graphRenderer)
        {
            ResetAllDragRotationsImmediate();
            ResetArZoomImmediate();
            if (_worksheetTracking != null && !ReferenceEquals(_worksheetTracking, targetOrigin))
            {
                _worksheetTracking.ClearWorksheetRequest();
            }

            _targetOrigin = targetOrigin;
            _worksheetTracking = targetOrigin as IWorksheetTracking;
            _loggedMissingWorksheetTracking = false;
            _activeOriginTransform = null;
            _graphRenderer = graphRenderer;
            _hasAppliedDiskCount = false;
            _lastAppliedDiskCount = -1;
            _lastDiskStackLessonId = null;
            ResetScanStatusCache();
            ResetDirectConfirmationState();
            CacheRotatableGraphTransform();
            if (HasSelectedLesson && _currentFlowScreenIndex != 0)
            {
                _worksheetTracking?.RequestWorksheet(_selectedWorksheetId);
            }

            _wasTracked = ReadTrackingSnapshot().IsMaintained;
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
            if (_retryLessonButton != null) _retryLessonButton.clicked -= HandleRetryLessonClicked;
            if (_directExploreArButton != null) _directExploreArButton.clicked -= HandleDirectExploreArClicked;
            if (_closeCompletedDialogButton != null) _closeCompletedDialogButton.clicked -= HandleCloseCompletedDialogClicked;
            if (_completedLessonDialog != null && _completedDialogBackdropCallback != null)
            {
                _completedLessonDialog.UnregisterCallback(_completedDialogBackdropCallback);
            }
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

            for (var i = 0; i < _ws01SinCanvases.Count; i++)
            {
                if (_ws01SinCanvases[i] != null)
                {
                    _ws01SinCanvases[i].generateVisualContent -= HandleWs01SinCanvasGenerateVisualContent;
                }
            }
            _ws01SinCanvases.Clear();

            for (var i = 0; i < _ws02ParabolaCanvases.Count; i++)
            {
                if (_ws02ParabolaCanvases[i] != null)
                {
                    _ws02ParabolaCanvases[i].generateVisualContent -= HandleWs02ParabolaCanvasGenerateVisualContent;
                }
            }
            _ws02ParabolaCanvases.Clear();

            for (var i = 0; i < _ws03TwoCurvesCanvases.Count; i++)
            {
                if (_ws03TwoCurvesCanvases[i] != null)
                {
                    _ws03TwoCurvesCanvases[i].generateVisualContent -= HandleWs03TwoCurvesCanvasGenerateVisualContent;
                }
            }
            _ws03TwoCurvesCanvases.Clear();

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
            _completedLessonDialog = null;
            _completedDialogTitle = null;
            _retryLessonButton = null;
            _directExploreArButton = null;
            _closeCompletedDialogButton = null;
            _directExploreAfterScan = false;
            _isDirectExploreSession = false;
            _clearProgressButton = null;
            _confirmClearProgressButton = null;
            _cancelClearProgressButton = null;
            _clearProgressDialog = null;
            _flowScanStatus = null;
            _flowAxisOxButton = null;
            _flowNextObserveButton = null;
            _exploreTabAreaButton = null;
            _exploreTabGraphButton = null;
            _exploreTabDisksButton = null;
            _exploreDiskControls = null;
            _exploreDiskSlider = null;
            _exploreDiskLabel = null;
            _exploreModeNoteLabel = null;
            _detailStatusLabels = null;
            _detailReviewElements = null;
            _detailSelectedLabels = null;
            _detailCorrectLabels = null;
            _detailLetterLabels = null;
            _detailIconLabels = null;
            _resultScoreLabel = null;
            _resultMessageLabel = null;
            _activeOriginTransform = null;
            _worksheetTracking?.ClearWorksheetRequest();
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
            _isGraphVisible = false;
            _hasAppliedDiskCount = false;
            _lastAppliedDiskCount = -1;
            _lastDiskStackLessonId = null;
            _activeOriginTransform = null;
            _worksheetTracking?.ClearWorksheetRequest();
            ResetScanStatusCache();
            ResetDirectConfirmationState();
            _lastFlowScanStatusText = null;
            _lastFeedbackText = null;
            _lastFeedbackIsWarning = false;
            _lastFeedbackVisible = false;
            ResetFlowAxisSelection();
            _currentLesson = null;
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

            _selectedHotspotIndex = -1;
            _directExploreAfterScan = false;
            _isDirectExploreSession = false;
            SetElementVisible(_completedLessonDialog, false);
            HideAllHotspotMarkers();
            ClearFeedback();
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
            _hasAppliedDiskCount = false;
            _lastAppliedDiskCount = -1;
            _lastDiskStackLessonId = null;
            _activeOriginTransform = null;
            if (HasSelectedLesson && _currentFlowScreenIndex == 0)
            {
                _worksheetTracking?.RequestWorksheet(_selectedWorksheetId);
            }
            else
            {
                _worksheetTracking?.ClearWorksheetRequest();
            }

            ResetScanStatusCache();
            ApplyCurrentGraphVisibility();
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
            ApplyCurrentGraphVisibility();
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
            }
            ApplyCurrentGraphVisibility();
            StepChanged?.Invoke(CurrentStep);
        }

        public void SelectAxis(RotationAxisOption axis)
        {
            SelectedAxis = RotationAxisOption.Ox;
            UpdateAxisCardsUI();
            ClearFeedback();
            AxisSelected?.Invoke(SelectedAxis);
        }

        public void SetViewMode(SolidViewMode mode)
        {
            if (mode == SolidViewMode.Disks && !SupportsDiskStackForCurrentLesson)
            {
                mode = SolidViewMode.Solid;
            }

            ActiveViewMode = mode;
            UpdateViewModeUI();

            if (CurrentStep == ARMathUIStep.ExploreSolid)
            {
                ApplyCurrentGraphVisibility();
            }

            ViewModeChanged?.Invoke(mode);
        }

        public void SetDiskCount(int count)
        {
            var clamped = Mathf.Clamp(count, MinDiskCount, MaxDiskCount);
            var diskCountChanged = clamped != _lastAppliedDiskCount
                || !string.Equals(_lastDiskStackLessonId, _selectedWorksheetId, StringComparison.Ordinal);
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

            if (diskCountChanged)
            {
                _hasAppliedDiskCount = false;
            }

            var isFlowExploreDisks = _currentFlowScreenIndex == FlowExploreScreenIndex && _activeExploreTabIndex == 2;
            var isLegacyDisks = CurrentStep == ARMathUIStep.ExploreSolid && ActiveViewMode == SolidViewMode.Disks;
            if ((isFlowExploreDisks || isLegacyDisks) && _graphRenderer != null)
            {
                if (HasTrackingProvider && !ReadTrackingSnapshot().IsMaintained)
                {
                    ApplyCurrentGraphVisibility();
                    SetScanStatusKey(ScanStatusKind.TrackingLost, _selectedWorksheetId);
                    ShowFeedback("Mất dấu phiếu bài tập, hãy đưa camera hướng về phiếu.");
                    return;
                }

                ApplyCurrentGraphVisibility();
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

            if (_lastFeedbackVisible
                && _lastFeedbackIsWarning == isWarning
                && string.Equals(_lastFeedbackText, message, StringComparison.Ordinal)
                && string.Equals(_feedbackText.text, message, StringComparison.Ordinal))
            {
                return;
            }

            _feedbackText.text = message;
            _lastFeedbackText = message;
            _lastFeedbackIsWarning = isWarning;
            _lastFeedbackVisible = true;
            _feedbackBanner.EnableInClassList("feedback-banner--info", !isWarning);
            SetElementVisible(_feedbackBanner, true);
        }

        public void ClearFeedback()
        {
            if (!_lastFeedbackVisible
                && string.IsNullOrEmpty(_lastFeedbackText)
                && (_feedbackText == null || string.IsNullOrEmpty(_feedbackText.text))
                && (_feedbackBanner == null || _feedbackBanner.ClassListContains(HiddenClass)))
            {
                if (_isHotspotPopoverVisible || _selectedHotspotIndex != -1)
                {
                    HideHotspotPopover();
                }

                return;
            }

            if (_feedbackText != null)
            {
                _feedbackText.text = string.Empty;
            }

            _lastFeedbackText = string.Empty;
            _lastFeedbackIsWarning = false;
            _lastFeedbackVisible = false;
            _feedbackBanner?.RemoveFromClassList("feedback-banner--info");
            SetElementVisible(_feedbackBanner, false);
            if (_isHotspotPopoverVisible || _selectedHotspotIndex != -1)
            {
                HideHotspotPopover();
            }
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
            BeginWorksheetScan(isLegacyStep1: true);
        }

        private void HandleCardOxClicked()
        {
            ButtonFeedbackRequested?.Invoke();
            SelectAxis(RotationAxisOption.Ox);
        }

        private void HandleContinueClicked()
        {
            ButtonFeedbackRequested?.Invoke();

            if (!_hasScannedSelectedWorksheet)
            {
                ShowFeedback($"Hãy quét đúng marker {_selectedWorksheetId} trước khi tiếp tục.");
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
                        ResetScanStatusCache();
                    }
                    var destination = targetIndex;
                    if (buttonName == "mock-back-scan" && (_directExploreAfterScan || _isDirectExploreSession))
                    {
                        _directExploreAfterScan = false;
                        _isDirectExploreSession = false;
                        destination = 0;
                    }
                    else if (buttonName == "mock-back-explore" && _isDirectExploreSession)
                    {
                        _directExploreAfterScan = false;
                        _isDirectExploreSession = false;
                        destination = 0;
                    }
                    ClearFeedback();
                    ShowFlowScreen(destination);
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

            RegisterPlotCanvases(
                _ws01SinCanvases,
                HandleWs01SinCanvasGenerateVisualContent,
                "q1-ws01-sin-canvas",
                "ws01-sin-canvas",
                "q3-ws01-sin-canvas");
            RegisterPlotCanvases(
                _ws02ParabolaCanvases,
                HandleWs02ParabolaCanvasGenerateVisualContent,
                "q1-ws02-parabola-canvas",
                "ws02-parabola-canvas",
                "q3-ws02-parabola-canvas");
            RegisterPlotCanvases(
                _ws03TwoCurvesCanvases,
                HandleWs03TwoCurvesCanvasGenerateVisualContent,
                "q1-ws03-two-curves-canvas",
                "ws03-two-curves-canvas",
                "q3-ws03-two-curves-canvas");

            RegisterDragPointerCallbacks();

            _lesson1Button = RequireFlowElement<Button>("mock-lesson-1");
            _lesson2Button = RequireFlowElement<Button>("mock-lesson-2");
            _lesson3Button = RequireFlowElement<Button>("mock-lesson-3");
            _completedLessonDialog = RequireFlowElement<VisualElement>("completed-lesson-dialog");
            _completedDialogTitle = RequireFlowElement<Label>("completed-dialog-title");
            _retryLessonButton = RequireFlowElement<Button>("mock-retry-lesson");
            _directExploreArButton = RequireFlowElement<Button>("mock-direct-explore-ar");
            _closeCompletedDialogButton = RequireFlowElement<Button>("mock-close-completed-dialog");
            _retryLessonButton.clicked += HandleRetryLessonClicked;
            _directExploreArButton.clicked += HandleDirectExploreArClicked;
            _closeCompletedDialogButton.clicked += HandleCloseCompletedDialogClicked;
            _completedDialogBackdropCallback ??= HandleCompletedDialogBackdropPointerDown;
            _completedLessonDialog.RegisterCallback(_completedDialogBackdropCallback);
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
            _flowNextObserveButton = RequireFlowElement<Button>("mock-next-observe");
            _flowAxisOxButton.clicked += HandleFlowAxisOxClicked;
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
            _exploreModeNoteLabel = _root.Q<Label>("explore-mode-note")
                ?? _root.Q<VisualElement>("screen-ar-explore")?.Q<Label>(className: "hotspot-copy");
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
                HideHotspotPopover();
                ClearFeedback();
                ResetScanStatusCache();
                HideAllHotspotMarkers();
            }

            for (var i = 0; i < _flowScreens.Length; i++)
            {
                SetElementVisible(_flowScreens[i], i == screenIndex);
            }

            _currentFlowScreenIndex = screenIndex;
            UpdatePredictionProgressNodes();

            if (screenIndex == 0 || screenIndex == FlowScanScreenIndex)
            {
                IsScanning = false;
                _hasScannedSelectedWorksheet = false;
                _hasDrawnGraph = false;
                _hasAppliedDiskCount = false;
                _lastAppliedDiskCount = -1;
                _lastDiskStackLessonId = null;
                _activeOriginTransform = null;
                ResetScanStatusCache();
                _graphRenderer?.Clear();
                if (screenIndex == 0)
                {
                    ResetDirectConfirmationState();
                    _directExploreAfterScan = false;
                    _isDirectExploreSession = false;
                    _worksheetTracking?.ClearWorksheetRequest();
                    SetElementVisible(_completedLessonDialog, false);
                }
                else
                {
                    SetElementVisible(_completedLessonDialog, false);
                    if (HasSelectedLesson)
                    {
                        _worksheetTracking?.RequestWorksheet(_selectedWorksheetId);
                    }

                    SetFlowScanStatus($"Đưa phiếu {(_selectedWorksheetId ?? Ws01TargetId)} vào vùng camera rồi nhấn Bắt đầu quét.");
                }
            }
            else if (screenIndex == FlowResultScreenIndex)
            {
                UpdateAnswerSummary();
            }
            else if (screenIndex == FlowDetailsScreenIndex)
            {
                UpdateAnswerDetails();
            }
            else if (screenIndex == FlowExploreScreenIndex)
            {
                UpdateExploreTabUI();
            }

            if (IsOnGraphDisplayScreen() && _hasScannedSelectedWorksheet)
            {
                EnsureGraphDrawn();
            }

            ApplyCurrentGraphVisibility();

            if (screenIndex == FlowScanScreenIndex)
            {
                SyncTrackingState();
            }
            else if (screenIndex >= 1 && screenIndex <= QuestionCount && HasSelectedLesson)
            {
                MarkPlotCanvasesDirty(_selectedWorksheetId);
            }
        }

        private void RegisterPlotCanvases(
            List<VisualElement> list,
            Action<MeshGenerationContext> handler,
            params string[] names)
        {
            for (var i = 0; i < names.Length; i++)
            {
                var canvas = _root.Q<VisualElement>(names[i]);
                if (canvas == null)
                {
                    continue;
                }

                canvas.generateVisualContent += handler;
                list.Add(canvas);
                canvas.MarkDirtyRepaint();
            }
        }

        private void MarkPlotCanvasesDirty(string targetId)
        {
            List<VisualElement> list = null;
            if (string.Equals(targetId, Ws01TargetId, StringComparison.Ordinal))
            {
                list = _ws01SinCanvases;
            }
            else if (string.Equals(targetId, Ws02TargetId, StringComparison.Ordinal))
            {
                list = _ws02ParabolaCanvases;
            }
            else if (string.Equals(targetId, Ws03TargetId, StringComparison.Ordinal))
            {
                list = _ws03TwoCurvesCanvases;
            }

            if (list == null)
            {
                return;
            }

            for (var i = 0; i < list.Count; i++)
            {
                list[i]?.MarkDirtyRepaint();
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
            _hasAppliedDiskCount = false;
            _lastAppliedDiskCount = -1;
            _lastDiskStackLessonId = null;
            _activeOriginTransform = null;
            _activeExploreTabIndex = 1;
            _worksheetTracking?.RequestWorksheet(_selectedWorksheetId);
            ResetDirectConfirmationState();
            ResetScanStatusCache();
            ResetFlowAxisSelection();
            ApplyLessonContentToUI(lesson);
            UpdateExploreTabUI();
            ResetAnswerSelections();
            IsScanning = false;
            SetClass(_lesson1Button, LessonSelectedClass, lessonIndex == 0);
            SetClass(_lesson2Button, LessonSelectedClass, lessonIndex == 1);
            SetClass(_lesson3Button, LessonSelectedClass, lessonIndex == 2);
            _graphRenderer?.Clear();
            _selectedHotspotIndex = -1;
            _directExploreAfterScan = false;
            _isDirectExploreSession = false;
            HideAllHotspotMarkers();
            if (_currentFlowScreenIndex == 0 && IsLessonCompleted(lesson))
            {
                if (_completedDialogTitle != null)
                {
                    _completedDialogTitle.text = $"Bài {lessonIndex + 1} · {lesson.TargetId} đã hoàn thành";
                }

                SetElementVisible(_completedLessonDialog, true);
            }
            else
            {
                SetElementVisible(_completedLessonDialog, false);
            }
            ApplyCurrentGraphVisibility();
            _wasTracked = ReadTrackingSnapshot().IsMaintained;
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

            if (_currentFlowScreenIndex >= 1
                && _currentFlowScreenIndex <= QuestionCount
                && targetScreenIndex > _currentFlowScreenIndex)
            {
                var currentQuestionIndex = _currentFlowScreenIndex - 1;
                if (_selectedAnswerIndexes[currentQuestionIndex] < 0)
                {
                    ShowFeedback("Vui lòng chọn đáp án cho câu hiện tại trước khi chuyển sang câu tiếp theo.");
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

                var isWs01 = string.Equals(lesson.TargetId, Ws01TargetId, StringComparison.Ordinal);
                var isWs02 = string.Equals(lesson.TargetId, Ws02TargetId, StringComparison.Ordinal);
                var isWs03 = string.Equals(lesson.TargetId, Ws03TargetId, StringComparison.Ordinal);
                var plotPrefix = i == 0 ? "q1-" : i == 2 ? "q3-" : string.Empty;
                var sinPlot = predictScreen.Q<VisualElement>(plotPrefix + "ws01-sin-plot");
                var parabolaPlot = predictScreen.Q<VisualElement>(plotPrefix + "ws02-parabola-plot");
                var twoCurvesPlot = predictScreen.Q<VisualElement>(plotPrefix + "ws03-two-curves-plot");
                var legacyMiniGraph = predictScreen.Q<VisualElement>(className: "mini-graph");
                SetClass(sinPlot, HiddenClass, !isWs01);
                SetClass(parabolaPlot, HiddenClass, !isWs02);
                SetClass(twoCurvesPlot, HiddenClass, !isWs03);
                SetClass(legacyMiniGraph, HiddenClass, isWs01 || isWs02 || isWs03);

                var graphCaption = predictScreen.Q<Label>(className: "graph-caption");
                if (graphCaption != null)
                {
                    graphCaption.text = isWs01
                        ? "Hai phần miền đối xứng qua điểm (π, 0)"
                        : isWs02
                            ? "Parabol y = 2x − x² trên đoạn [0, 2]"
                            : "Miền giới hạn bởi y = √x và y = x² trên [0, 1]";
                }

                if (i == 1)
                {
                    SetClass(predictScreen.Q<VisualElement>("ws03-q2-integral-card"), HiddenClass, !isWs03);
                }

                if (i == 2)
                {
                    SetClass(predictScreen.Q<VisualElement>("ws01-q3-integral-card"), HiddenClass, !isWs01);
                    var predictNote = predictScreen.Q<Label>(className: "note-copy");
                    if (predictNote != null) predictNote.text = $"Sau khi hoàn tất dự đoán, hãy quét đúng phiếu {lesson.TargetId}.";
                }
            }

            MarkPlotCanvasesDirty(lesson.TargetId);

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
                var arEq = regionsScreen.Q<Label>(className: "ar-graph-equation");
                if (arEq != null) arEq.text = lesson.ObserveGraphTitle;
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

        private void HandleStartLessonFlow()
        {
            if (!HasSelectedLesson)
            {
                ShowFeedback("Hãy chọn bài tập trước khi bắt đầu.");
                return;
            }

            _directExploreAfterScan = false;
            _isDirectExploreSession = false;
            SetElementVisible(_completedLessonDialog, false);
            _worksheetTracking?.RequestWorksheet(_selectedWorksheetId);
            ClearFeedback();
            ShowFlowScreen(1);
        }

        private static bool IsLessonCompleted(LessonConfig lesson)
        {
            return lesson != null
                && PlayerPrefs.GetInt(LessonCompletionPrefsPrefix + lesson.TargetId, 0) == 1;
        }

        private void HandleCloseCompletedDialogClicked()
        {
            ButtonFeedbackRequested?.Invoke();
            SetElementVisible(_completedLessonDialog, false);
        }

        private void HandleCompletedDialogBackdropPointerDown(PointerDownEvent evt)
        {
            if (evt != null && evt.target == _completedLessonDialog)
            {
                SetElementVisible(_completedLessonDialog, false);
            }
        }

        private void HandleRetryLessonClicked()
        {
            if (!HasSelectedLesson)
            {
                return;
            }

            ButtonFeedbackRequested?.Invoke();
            _directExploreAfterScan = false;
            _isDirectExploreSession = false;
            SetElementVisible(_completedLessonDialog, false);
            IsScanning = false;
            _hasScannedSelectedWorksheet = false;
            _hasDrawnGraph = false;
            _hasAppliedDiskCount = false;
            _lastAppliedDiskCount = -1;
            _lastDiskStackLessonId = null;
            _activeOriginTransform = null;
            _activeExploreTabIndex = 1;
            ResetScanStatusCache();
            ResetFlowAxisSelection();
            ResetAnswerSelections();
            UpdateExploreTabUI();
            _graphRenderer?.Clear();
            _worksheetTracking?.RequestWorksheet(_selectedWorksheetId);
            ClearFeedback();
            ShowFlowScreen(1);
        }

        private void HandleDirectExploreArClicked()
        {
            if (!HasSelectedLesson)
            {
                return;
            }

            ButtonFeedbackRequested?.Invoke();
            _directExploreAfterScan = true;
            _isDirectExploreSession = true;
            SetElementVisible(_completedLessonDialog, false);
            _activeExploreTabIndex = 1;
            UpdateExploreTabUI();
            _flowAxisConfirmed = true;
            SelectAxis(RotationAxisOption.Ox);
            ClearFeedback();
            ShowFlowScreen(FlowScanScreenIndex);
            BeginWorksheetScan(isLegacyStep1: false);
        }

        private void HandleFlowScanContinue()
        {
            BeginWorksheetScan(isLegacyStep1: false);
        }

        private void BeginWorksheetScan(bool isLegacyStep1)
        {
            if (_hasScannedSelectedWorksheet)
            {
                return;
            }

            if (IsScanning)
            {
                var currentSnapshot = ReadTrackingSnapshot();
                TryCompleteScan(currentSnapshot);
                if (IsScanning)
                {
                    UpdateScanStatusFromSnapshot(currentSnapshot);
                }

                return;
            }

            if (!HasSelectedLesson)
            {
                ShowFeedback(isLegacyStep1
                    ? "Hãy chọn bài tập trước khi quét phiếu."
                    : "Chưa chọn bài tập. Hãy quay lại và chọn bài tập.");
                return;
            }

            if (_worksheetTracking == null)
            {
                IsScanning = false;
                ShowFeedback("Chưa kết nối được bộ nhận diện phiếu.");
                if (!_loggedMissingWorksheetTracking)
                {
                    _loggedMissingWorksheetTracking = true;
                    Debug.LogError("ARMathUIController thiếu IWorksheetTracking trên Target Origin Source.", this);
                }

                return;
            }

            _worksheetTracking.RequestWorksheet(_selectedWorksheetId);
            IsScanning = true;
            _hasScannedSelectedWorksheet = false;
            _hasDrawnGraph = false;
            _hasAppliedDiskCount = false;
            _activeOriginTransform = null;
            ResetScanStatusCache();
            ApplyCurrentGraphVisibility();
            if (isLegacyStep1 && _scanHintText != null)
            {
                _scanHintText.text = "Đang tìm mã trên phiếu...";
            }

            var snapshot = ReadTrackingSnapshot();
            TryCompleteScan(snapshot);
            if (IsScanning)
            {
                UpdateScanStatusFromSnapshot(snapshot);
            }
        }

        private void TryCompleteScan(TrackingSnapshot snapshot)
        {
            if (!IsScanning || _hasScannedSelectedWorksheet || !snapshot.CanStartOrCompleteFreshScan)
            {
                return;
            }

            CompleteSelectedWorksheetScan(snapshot);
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
            SetElementVisible(_completedLessonDialog, false);
            SetElementVisible(_clearProgressDialog, false);
        }

        private void HandleExploreAreaClicked() => SelectExploreMode(0);
        private void HandleExploreGraphClicked() => SelectExploreMode(1);
        private void HandleExploreDisksClicked() => SelectExploreMode(2);

        private bool SupportsDiskStackForCurrentLesson =>
            _currentLesson == null || string.IsNullOrWhiteSpace(_currentLesson.LowerExpression);

        private void SelectExploreMode(int tabIndex)
        {
            if (tabIndex == 2 && !SupportsDiskStackForCurrentLesson)
            {
                return;
            }

            if (_isHotspotPopoverVisible
                || _selectedHotspotIndex != -1
                || _feedbackBanner?.ClassListContains("feedback-banner--info") == true)
            {
                HideHotspotPopover();
                if (_feedbackBanner?.ClassListContains("feedback-banner--info") == true)
                {
                    ClearFeedback();
                }
            }

            _activeExploreTabIndex = tabIndex;
            UpdateExploreTabUI();
            ApplyCurrentGraphVisibility();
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
            var supportsDisks = SupportsDiskStackForCurrentLesson;
            if (!supportsDisks && _activeExploreTabIndex == 2)
            {
                _activeExploreTabIndex = 1;
            }

            SetClass(_exploreTabAreaButton, ExploreTabActiveClass, _activeExploreTabIndex == 0);
            SetClass(_exploreTabGraphButton, ExploreTabActiveClass, _activeExploreTabIndex == 1);
            SetClass(_exploreTabDisksButton, ExploreTabActiveClass, supportsDisks && _activeExploreTabIndex == 2);
            SetElementVisible(_exploreTabDisksButton, supportsDisks);

            var isDisks = supportsDisks && _activeExploreTabIndex == 2;
            SetElementVisible(_exploreDiskControls, isDisks);
            if (_exploreDiskLabel != null)
            {
                _exploreDiskLabel.text = $"Số đĩa: n = {DiskCount}";
            }
            _exploreDiskSlider?.SetValueWithoutNotify(DiskCount);
            if (_exploreModeNoteLabel != null)
            {
                _exploreModeNoteLabel.text = _activeExploreTabIndex switch
                {
                    0 => "Quan sát miền phẳng giới hạn trên [a; b] để xác định cận tích phân và vị trí đồ thị so với trục Ox.",
                    2 when supportsDisks => "Kéo thanh trượt tăng số đĩa n để thấy tổng thể tích các hình trụ mỏng tiến dần tới thể tích khối tròn xoay.",
                    _ => "Mỗi lát cắt vuông góc Ox là hình tròn (hoặc vành khăn); thể tích bằng tích phân diện tích mặt cắt S(x)."
                };
            }
        }

        private void ApplyExploreModeToGraph()
        {
            _graphRenderer.SetLayerVisible(GraphLayer.Curve, true);
            _graphRenderer.SetLayerVisible(GraphLayer.Axes, true);
            _graphRenderer.SetLayerVisible(GraphLayer.CrossSection, false);
            _graphRenderer.SetLayerVisible(GraphLayer.Radii, false);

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
                    if (!SupportsDiskStackForCurrentLesson)
                    {
                        _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, false);
                        _graphRenderer.SetLayerVisible(GraphLayer.Solid, true);
                    }
                    else
                    {
                        _graphRenderer.SetLayerVisible(GraphLayer.Solid, false);
                        ApplyDiskStackLayer();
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
            ApplyCurrentGraphVisibility();
        }

        private void ResetFlowAxisSelection()
        {
            _flowAxisConfirmed = false;
            _flowAxisOxButton?.RemoveFromClassList(FlowAxisSelectedClass);
            _flowNextObserveButton?.SetEnabled(false);
        }

        private bool HasSelectedLesson => _currentLesson != null && !string.IsNullOrWhiteSpace(_selectedWorksheetId);

        private bool IsSelectedWorksheetTracked => ReadTrackingSnapshot().IsMaintained;

        private bool IsOnScanScreen()
        {
            return _currentFlowScreenIndex == FlowScanScreenIndex
                || (_currentFlowScreenIndex == 0 && CurrentStep == ARMathUIStep.ScanWorksheet && HasSelectedLesson);
        }

        private bool IsOnGraphDisplayScreen()
        {
            return _currentFlowScreenIndex == FlowGraphScreenIndex
                || _currentFlowScreenIndex == FlowRegionsScreenIndex
                || _currentFlowScreenIndex == FlowExploreScreenIndex
                || (_currentFlowScreenIndex == 0
                    && (CurrentStep == ARMathUIStep.SelectAxis || CurrentStep == ARMathUIStep.ExploreSolid));
        }

        private bool CanInteractWithArModel =>
            _isGraphVisible
            && _hasScannedSelectedWorksheet
            && _hasDrawnGraph
            && IsOnGraphDisplayScreen()
            && (!HasTrackingProvider || ReadTrackingSnapshot().IsMaintained);

        private void ResetScanStatusCache()
        {
            _lastScanStatusKind = ScanStatusKind.None;
            _lastScanStatusTargetId = null;
        }

        private bool SetScanStatusKey(ScanStatusKind kind, string targetId)
        {
            if (_lastScanStatusKind == kind
                && string.Equals(_lastScanStatusTargetId, targetId, StringComparison.Ordinal))
            {
                return false;
            }

            _lastScanStatusKind = kind;
            _lastScanStatusTargetId = targetId;
            return true;
        }

        private void UpdateScanStatusFromSnapshot(TrackingSnapshot snapshot)
        {
            if (!HasSelectedLesson)
            {
                return;
            }

            var targetId = _selectedWorksheetId;
            if (IsScanning)
            {
                if (snapshot.IsTargetMatch && snapshot.IsExtendedTracked && !snapshot.IsDirectTracked)
                {
                    if (SetScanStatusKey(ScanStatusKind.ScanningExtendedOnly, targetId))
                    {
                        var message = $"Phiếu {targetId} chỉ đang giữ bám. Hãy đưa phiếu vào rõ khung camera.";
                        SetFlowScanStatus(message);
                        ShowFeedback(message);
                    }
                }
                else if (SetScanStatusKey(ScanStatusKind.ScanningSearching, targetId))
                {
                    SetFlowScanStatus($"Đang tìm marker {targetId}...");
                    ShowFeedback($"Chưa nhận diện {targetId}. Hãy đưa đúng phiếu vào vùng camera.");
                }

                return;
            }

            if (snapshot.CanStartOrCompleteFreshScan)
            {
                if (SetScanStatusKey(ScanStatusKind.IdleReady, targetId))
                {
                    SetFlowScanStatus($"Đã thấy phiếu {targetId}. Nhấn Bắt đầu quét để tiếp tục.");
                }
            }
            else if (snapshot.IsTargetMatch && snapshot.IsExtendedTracked && !snapshot.IsDirectTracked)
            {
                if (SetScanStatusKey(ScanStatusKind.IdleExtendedOnly, targetId))
                {
                    SetFlowScanStatus($"Phiếu {targetId} chỉ đang giữ bám. Hãy đưa phiếu vào rõ khung camera.");
                }
            }
            else if (SetScanStatusKey(ScanStatusKind.IdlePrompt, targetId))
            {
                SetFlowScanStatus($"Đưa phiếu {targetId} vào vùng camera rồi nhấn Bắt đầu quét.");
            }
        }

        private void SetFlowScanStatus(string message)
        {
            if (_flowScanStatus == null)
            {
                return;
            }

            if (string.Equals(_lastFlowScanStatusText, message, StringComparison.Ordinal)
                && string.Equals(_flowScanStatus.text, message, StringComparison.Ordinal))
            {
                return;
            }

            _flowScanStatus.text = message;
            _lastFlowScanStatusText = message;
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
            _hasAppliedDiskCount = false;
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
            }
            else if (CurrentStep == ARMathUIStep.ExploreSolid)
            {
                UpdateDiskCountUI();
                UpdateViewModeUI();
            }

            ApplyCurrentGraphVisibility();
        }

        private void CompleteSelectedWorksheetScan(TrackingSnapshot snapshot)
        {
            if (!IsScanning || _hasScannedSelectedWorksheet || !snapshot.CanStartOrCompleteFreshScan)
            {
                return;
            }

            // Tắt chờ quét trước khi vẽ để tránh gọi lặp hoặc tự retry mỗi khung hình khi Draw báo lỗi.
            IsScanning = false;
            if (!DrawSelectedGraph(snapshot.OriginTransform))
            {
                _hasScannedSelectedWorksheet = false;
                _hasDrawnGraph = false;
                ApplyCurrentGraphVisibility();
                return;
            }

            _hasScannedSelectedWorksheet = true;
            _wasTracked = true;
            ClearFeedback();
            SetScanStatusKey(ScanStatusKind.ScanCompleted, _selectedWorksheetId);
            SetFlowScanStatus($"Đã nhận diện marker {_selectedWorksheetId}.");

            if (_flowScreens != null && _currentFlowScreenIndex == FlowScanScreenIndex)
            {
                if (_directExploreAfterScan)
                {
                    _directExploreAfterScan = false;
                    _flowAxisConfirmed = true;
                    SelectAxis(RotationAxisOption.Ox);
                    ShowFlowScreen(FlowExploreScreenIndex);
                }
                else
                {
                    ShowFlowScreen(FlowGraphScreenIndex);
                }
            }
            else if (CurrentStep == ARMathUIStep.ScanWorksheet)
            {
                ShowStep2();
            }
            else
            {
                ApplyCurrentGraphVisibility();
            }
        }

        private bool DrawSelectedGraph(Transform originTransform)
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

            if (!HasTrackingProvider)
            {
                ShowFeedback($"Không tìm thấy nguồn gốc tọa độ của marker {_selectedWorksheetId}.");
                return false;
            }

            if (_worksheetTracking != null && (originTransform == null || !originTransform.gameObject.activeInHierarchy))
            {
                ShowFeedback("Không tìm thấy gốc tọa độ hợp lệ của phiếu đang chọn.");
                return false;
            }

            ResetAllDragRotationsImmediate();
            ResetArZoomImmediate();
            var error = string.IsNullOrEmpty(_currentLesson.LowerExpression)
                ? _graphRenderer.Draw(_currentLesson.Expression, _currentLesson.A, _currentLesson.B, originTransform)
                : _graphRenderer.Draw(_currentLesson.Expression, _currentLesson.LowerExpression, _currentLesson.A, _currentLesson.B, originTransform);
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

            _activeOriginTransform = originTransform;
            _hasDrawnGraph = true;
            _hasAppliedDiskCount = false;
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

            var snapshot = ReadTrackingSnapshot();
            if (!snapshot.IsMaintained
                || snapshot.OriginTransform == null
                || !snapshot.OriginTransform.gameObject.activeInHierarchy)
            {
                ApplyCurrentGraphVisibility();
                return false;
            }

            return DrawSelectedGraph(snapshot.OriginTransform);
        }

        /// <summary>
        /// Hàm trung tâm duy nhất quyết định bật/tắt các lớp đồ thị dựa trên trạng thái hiện tại của ứng dụng.
        /// </summary>
        private void ApplyCurrentGraphVisibility()
        {
            if (_graphRenderer == null)
            {
                _isGraphVisible = false;
                return;
            }

            if (!HasSelectedLesson || !_hasScannedSelectedWorksheet || !_hasDrawnGraph || !IsOnGraphDisplayScreen())
            {
                SetGraphHiddenForState();
                return;
            }

            if (HasTrackingProvider && !ReadTrackingSnapshot().IsMaintained)
            {
                SetGraphHiddenForState();
                return;
            }

            _isGraphVisible = true;

            if (_currentFlowScreenIndex == FlowExploreScreenIndex)
            {
                ApplyExploreModeToGraph();
            }
            else if (_currentFlowScreenIndex == FlowGraphScreenIndex || _currentFlowScreenIndex == FlowRegionsScreenIndex)
            {
                if (_flowAxisConfirmed)
                {
                    ApplyFlowSolidLayers();
                }
                else if (_currentFlowScreenIndex == FlowGraphScreenIndex)
                {
                    ApplyStep2Layers();
                }
                else
                {
                    SetGraphHiddenForState();
                }
            }
            else if (CurrentStep == ARMathUIStep.SelectAxis)
            {
                ApplyStep2Layers();
            }
            else if (CurrentStep == ARMathUIStep.ExploreSolid)
            {
                ApplyStep3Layers();
            }
            else
            {
                SetGraphHiddenForState();
            }

            SyncHotspotMarkers();
        }

        private void SetGraphHiddenForState()
        {
            _isGraphVisible = false;
            HideHotspotPopover();
            HideAllHotspotMarkers();
            HideGraphLayers();
            ResetAllDragRotationsImmediate();
            if (_feedbackBanner?.ClassListContains("feedback-banner--info") == true)
            {
                ClearFeedback();
            }
        }

        private void ApplyStep2Layers()
        {
            _graphRenderer.SetLayerVisible(GraphLayer.Curve, true);
            _graphRenderer.SetLayerVisible(GraphLayer.Area, true);
            _graphRenderer.SetLayerVisible(GraphLayer.Solid, false);
            _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, false);
            _graphRenderer.SetLayerVisible(GraphLayer.CrossSection, false);
            _graphRenderer.SetLayerVisible(GraphLayer.Radii, false);
            _graphRenderer.SetLayerVisible(GraphLayer.Axes, true);
        }

        private void ApplyFlowSolidLayers()
        {
            _graphRenderer.SetLayerVisible(GraphLayer.Curve, true);
            _graphRenderer.SetLayerVisible(GraphLayer.Area, false);
            _graphRenderer.SetLayerVisible(GraphLayer.Solid, true);
            _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, false);
            _graphRenderer.SetLayerVisible(GraphLayer.CrossSection, false);
            _graphRenderer.SetLayerVisible(GraphLayer.Radii, false);
            _graphRenderer.SetLayerVisible(GraphLayer.Axes, true);
        }

        private void ApplyDiskStackLayer()
        {
            if (!_hasAppliedDiskCount
                || _lastAppliedDiskCount != DiskCount
                || !string.Equals(_lastDiskStackLessonId, _selectedWorksheetId, StringComparison.Ordinal))
            {
                var error = _graphRenderer.SetDiskCount(DiskCount);
                if (!string.IsNullOrEmpty(error))
                {
                    _hasAppliedDiskCount = false;
                    _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, false);
                    ShowFeedback(error);
                    return;
                }

                _hasAppliedDiskCount = true;
                _lastAppliedDiskCount = DiskCount;
                _lastDiskStackLessonId = _selectedWorksheetId;
                ClearFeedback();
            }

            _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, true);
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
            _graphRenderer.SetLayerVisible(GraphLayer.Curve, true);
            _graphRenderer.SetLayerVisible(GraphLayer.Axes, true);
            _graphRenderer.SetLayerVisible(GraphLayer.CrossSection, false);
            _graphRenderer.SetLayerVisible(GraphLayer.Radii, false);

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
                    if (!SupportsDiskStackForCurrentLesson)
                    {
                        _graphRenderer.SetLayerVisible(GraphLayer.DiskStack, false);
                        _graphRenderer.SetLayerVisible(GraphLayer.Solid, true);
                    }
                    else
                    {
                        _graphRenderer.SetLayerVisible(GraphLayer.Solid, false);
                        ApplyDiskStackLayer();
                    }
                    break;
            }
        }

        private void UpdateAxisCardsUI()
        {
            SetClass(_cardOx, AxisSelectedClass, SelectedAxis == RotationAxisOption.Ox);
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
            var supportsDisks = SupportsDiskStackForCurrentLesson;
            if (!supportsDisks && ActiveViewMode == SolidViewMode.Disks)
            {
                ActiveViewMode = SolidViewMode.Solid;
            }

            SetClass(_tabArea, SegmentActiveClass, ActiveViewMode == SolidViewMode.Area);
            SetClass(_tabSolid, SegmentActiveClass, ActiveViewMode == SolidViewMode.Solid);
            SetClass(_tabDisks, SegmentActiveClass, supportsDisks && ActiveViewMode == SolidViewMode.Disks);
            SetElementVisible(_tabDisks, supportsDisks);

            var isDiskMode = supportsDisks && ActiveViewMode == SolidViewMode.Disks;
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

            if (IsTrackingOriginTransform(candidate))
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
            _regionsHotspotOverlay = _root.Q<VisualElement>("regions-hotspot-overlay");
            _exploreHotspotOverlay = _root.Q<VisualElement>("explore-hotspot-overlay");
            _hotspotPopover = _root.Q<VisualElement>("hotspot-popover");
            _hotspotPopoverText = _root.Q<Label>("hotspot-popover-text");

            _rootPointerDownCallback ??= HandleRootPointerDown;
            _hotspotPopoverGeometryCallback ??= HandleHotspotPopoverGeometryChanged;
            _root.RegisterCallback(_rootPointerDownCallback, TrickleDown.TrickleDown);
            _hotspotPopover?.RegisterCallback(_hotspotPopoverGeometryCallback);

            _arPointerDownCallback ??= HandleArPointerDown;
            _arPointerMoveCallback ??= HandleArPointerMove;
            _arPointerUpCallback ??= HandleArPointerUp;
            _arPointerCancelCallback ??= HandleArPointerCancel;
            _arPointerCaptureOutCallback ??= HandleArPointerCaptureOut;
            _arWheelCallback ??= HandleArWheel;

            RegisterArSurface(_regionsArDragSurface);
            RegisterArSurface(_exploreArDragSurface);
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

            if (_root != null && _rootPointerDownCallback != null)
            {
                _root.UnregisterCallback(_rootPointerDownCallback, TrickleDown.TrickleDown);
            }

            if (_hotspotPopover != null && _hotspotPopoverGeometryCallback != null)
            {
                _hotspotPopover.UnregisterCallback(_hotspotPopoverGeometryCallback);
            }

            HideHotspotPopover();
            _hotspotPopover = null;
            _hotspotPopoverText = null;
            ClearHotspotOverlay(_regionsHotspotOverlay, _regionsHotspotMarkers);
            ClearHotspotOverlay(_exploreHotspotOverlay, _exploreHotspotMarkers);
            _regionsHotspotOverlay = null;
            _exploreHotspotOverlay = null;
            _selectedHotspotIndex = -1;
            _regionsArDragSurface = null;
            _exploreArDragSurface = null;
            _activeArDragSurface = null;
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

            if (IsTrackingOriginTransform(_rotatableGraphTransform))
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

            if (IsTrackingOriginTransform(_rotatableGraphTransform))
            {
                return;
            }

            _rotatableGraphTransform.localScale = _graphBaseLocalScale * _arZoomScale;
            SyncHotspotMarkers();
        }

        private void HandleArPointerDown(PointerDownEvent evt)
        {
            if (evt == null) return;
            if (evt.pointerType == UnityEngine.UIElements.PointerType.mouse && evt.button != 0) return;

            var surface = evt.currentTarget as VisualElement;
            if (!IsValidArDragSurfaceForCurrentScreen(surface) || !CanInteractWithArModel) return;

            var pointerPos = new Vector2(evt.position.x, evt.position.y);

            if (_activeArPointerId < 0)
            {
                if (!_hasGraphBasePose && _rotatableGraphTransform != null
                    && !IsTrackingOriginTransform(_rotatableGraphTransform))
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
                if (_isHotspotPopoverVisible)
                {
                    HideHotspotPopover();
                }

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
            if (!CanInteractWithArModel)
            {
                if (_isArDragging || _isArPinching)
                {
                    ResetAllDragRotationsImmediate();
                }

                return;
            }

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
                if (_arTapCandidate && _isHotspotPopoverVisible)
                {
                    HideHotspotPopover();
                }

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
            if (CanInteractWithArModel
                && _arTapCandidate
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
            if (!IsValidArDragSurfaceForCurrentScreen(surface) || !CanInteractWithArModel) return;

            if (_isHotspotPopoverVisible)
            {
                HideHotspotPopover();
            }

            EnsureGraphBaseScaleCaptured();
            var factor = 1f - Mathf.Clamp(evt.delta.y, -5f, 5f) * WheelZoomSensitivity;
            SetArZoomScale(_arZoomScale * factor);
            evt.StopPropagation();
        }

        private void ShowHotspotAt(Vector2 panelPosition)
        {
            if (!CanInteractWithArModel || _root?.panel == null)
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
            var closestIndex = -1;
            var hasClosestHotspot = false;
            IReadOnlyList<HotspotInfo> hotspots = provider.GetHotspots();
            if (hotspots == null)
            {
                Debug.LogError("GraphRenderer trả về danh sách hotspot rỗng.", this);
                return;
            }

            for (var i = 0; i < hotspots.Count; i++)
            {
                var hotspot = hotspots[i];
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
                closestIndex = i;
                hasClosestHotspot = true;
            }

            if (hasClosestHotspot)
            {
                _selectedHotspotIndex = closestIndex;
                var message = FormatHotspotMessage(closestHotspot);
                if (!string.IsNullOrEmpty(message))
                {
                    ShowHotspotPopover(message, panelPosition);
                }
                else
                {
                    HideHotspotPopover();
                }

                SyncHotspotMarkers();
            }
            else
            {
                HideHotspotPopover();
            }
        }

        private void ShowHotspotPopover(string message, Vector2 panelPosition)
        {
            if (_hotspotPopover == null || _hotspotPopoverText == null || string.IsNullOrEmpty(message))
            {
                HideHotspotPopover();
                return;
            }

            _hotspotPopoverAnchorPanelPos = panelPosition;
            _hotspotPopoverText.text = message;
            _isHotspotPopoverVisible = true;
            PositionHotspotPopover(panelPosition);
            SetElementVisible(_hotspotPopover, true);
        }

        private void HideHotspotPopover()
        {
            _isHotspotPopoverVisible = false;
            if (_hotspotPopoverText != null)
            {
                _hotspotPopoverText.text = string.Empty;
            }

            SetElementVisible(_hotspotPopover, false);
            if (_selectedHotspotIndex != -1)
            {
                _selectedHotspotIndex = -1;
                SyncHotspotMarkers();
            }
        }

        private void PositionHotspotPopover(Vector2 anchorPanelPos)
        {
            if (_root == null || _hotspotPopover == null)
            {
                return;
            }

            var hasRootLayout = _root.layout.width > 0f && _root.layout.height > 0f;
            if (!hasRootLayout)
            {
                _hotspotPopover.style.left = anchorPanelPos.x;
                _hotspotPopover.style.top = anchorPanelPos.y;
                return;
            }

            var localAnchor = _root.WorldToLocal(anchorPanelPos);
            var cardWidth = _hotspotPopover.resolvedStyle.width;
            if (float.IsNaN(cardWidth) || cardWidth <= 1f)
            {
                cardWidth = 360f;
            }

            var cardHeight = _hotspotPopover.resolvedStyle.height;
            if (float.IsNaN(cardHeight) || cardHeight <= 1f)
            {
                cardHeight = 96f;
            }

            const float margin = 20f;
            const float verticalOffset = 36f;

            var left = localAnchor.x - cardWidth * 0.5f;
            var maxLeft = Mathf.Max(margin, _root.layout.width - cardWidth - margin);
            left = Mathf.Clamp(left, margin, maxLeft);

            var top = localAnchor.y - cardHeight - verticalOffset;
            if (top < margin)
            {
                top = localAnchor.y + verticalOffset;
            }

            var maxTop = Mathf.Max(margin, _root.layout.height - cardHeight - margin);
            top = Mathf.Clamp(top, margin, maxTop);

            _hotspotPopover.style.left = left;
            _hotspotPopover.style.top = top;
        }

        private void HandleHotspotPopoverGeometryChanged(GeometryChangedEvent evt)
        {
            if (_isHotspotPopoverVisible)
            {
                PositionHotspotPopover(_hotspotPopoverAnchorPanelPos);
            }
        }

        private void HandleRootPointerDown(PointerDownEvent evt)
        {
            if (!_isHotspotPopoverVisible)
            {
                return;
            }

            if (IsInsideActiveArDragSurface(evt?.target as VisualElement))
            {
                return;
            }

            HideHotspotPopover();
        }

        private bool IsInsideActiveArDragSurface(VisualElement element)
        {
            if (element == null)
            {
                return false;
            }

            VisualElement activeSurface = null;
            if (_currentFlowScreenIndex == FlowRegionsScreenIndex)
            {
                activeSurface = _regionsArDragSurface;
            }
            else if (_currentFlowScreenIndex == FlowExploreScreenIndex)
            {
                activeSurface = _exploreArDragSurface;
            }

            return activeSurface != null && (element == activeSurface || activeSurface.Contains(element));
        }

        public void SyncHotspotMarkers()
        {
            VisualElement activeOverlay;
            VisualElement inactiveOverlay;
            List<HotspotMarkerView> activePool;

            if (_currentFlowScreenIndex == FlowRegionsScreenIndex)
            {
                activeOverlay = _regionsHotspotOverlay;
                inactiveOverlay = _exploreHotspotOverlay;
                activePool = _regionsHotspotMarkers;
            }
            else if (_currentFlowScreenIndex == FlowExploreScreenIndex)
            {
                activeOverlay = _exploreHotspotOverlay;
                inactiveOverlay = _regionsHotspotOverlay;
                activePool = _exploreHotspotMarkers;
            }
            else
            {
                HideAllHotspotMarkers();
                return;
            }

            SetElementVisible(inactiveOverlay, false);

            if (activeOverlay == null
                || !CanInteractWithArModel
                || _root?.panel == null
                || !(_graphRenderer is IHotspotProvider provider)
                || provider.Space == null)
            {
                SetElementVisible(activeOverlay, false);
                return;
            }

            var camera = Camera.main;
            if (camera == null)
            {
                SetElementVisible(activeOverlay, false);
                return;
            }

            var hotspots = provider.GetHotspots();
            if (hotspots == null || hotspots.Count == 0)
            {
                _selectedHotspotIndex = -1;
                SetElementVisible(activeOverlay, false);
                return;
            }

            if (_selectedHotspotIndex >= hotspots.Count)
            {
                _selectedHotspotIndex = -1;
            }

            var hasLayout = activeOverlay.layout.width > 0f && activeOverlay.layout.height > 0f;
            var visibleCount = 0;

            for (var i = 0; i < hotspots.Count; i++)
            {
                if (i >= activePool.Count)
                {
                    var created = CreateHotspotMarker();
                    activePool.Add(created);
                    activeOverlay.Add(created.Root);
                }

                var marker = activePool[i];
                var hotspot = hotspots[i];
                var worldPosition = provider.Space.TransformPoint(hotspot.LocalPosition);
                var projectedPosition = camera.WorldToScreenPoint(worldPosition);
                if (projectedPosition.z <= 0f)
                {
                    SetElementVisible(marker.Root, false);
                    continue;
                }

                var panelPosition = RuntimePanelUtils.CameraTransformWorldToPanel(
                    _root.panel,
                    worldPosition,
                    camera);
                var localPosition = hasLayout ? activeOverlay.WorldToLocal(panelPosition) : panelPosition;

                if (hasLayout
                    && (float.IsNaN(localPosition.x)
                        || float.IsNaN(localPosition.y)
                        || localPosition.x < 0f
                        || localPosition.x > activeOverlay.layout.width
                        || localPosition.y < 0f
                        || localPosition.y > activeOverlay.layout.height))
                {
                    SetElementVisible(marker.Root, false);
                    continue;
                }

                marker.Root.style.left = localPosition.x;
                marker.Root.style.top = localPosition.y;

                var dataChanged = !marker.HasCachedData
                    || marker.CachedKind != hotspot.Kind;

                if (dataChanged)
                {
                    ApplyHotspotKindClass(marker.Root, hotspot.Kind);
                    marker.HasCachedData = true;
                    marker.CachedKind = hotspot.Kind;
                }

                var isSelected = i == _selectedHotspotIndex;
                if (marker.CachedSelected != isSelected || !marker.HasCachedData)
                {
                    SetClass(marker.Root, "hotspot-marker--selected", isSelected);
                    marker.CachedSelected = isSelected;
                }

                SetElementVisible(marker.Root, true);
                visibleCount++;
            }

            for (var i = hotspots.Count; i < activePool.Count; i++)
            {
                SetElementVisible(activePool[i].Root, false);
            }

            SetElementVisible(activeOverlay, visibleCount > 0);
        }

        private void HideAllHotspotMarkers()
        {
            SetElementVisible(_regionsHotspotOverlay, false);
            SetElementVisible(_exploreHotspotOverlay, false);
        }

        private static void ClearHotspotOverlay(VisualElement overlay, List<HotspotMarkerView> pool)
        {
            if (pool != null)
            {
                for (var i = 0; i < pool.Count; i++)
                {
                    pool[i].Root?.RemoveFromHierarchy();
                }

                pool.Clear();
            }

            SetElementVisible(overlay, false);
        }

        private static HotspotMarkerView CreateHotspotMarker()
        {
            var root = new VisualElement { pickingMode = PickingMode.Ignore };
            root.AddToClassList("hotspot-marker");

            var ring = new VisualElement { pickingMode = PickingMode.Ignore };
            ring.AddToClassList("hotspot-marker-ring");

            var dot = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.AddToClassList("hotspot-marker-dot");

            root.Add(ring);
            root.Add(dot);

            return new HotspotMarkerView
            {
                Root = root,
                Ring = ring,
                Dot = dot
            };
        }

        private static void ApplyHotspotKindClass(VisualElement markerRoot, HotspotKind kind)
        {
            markerRoot.RemoveFromClassList("hotspot-marker--curve");
            markerRoot.RemoveFromClassList("hotspot-marker--lower-curve");
            markerRoot.RemoveFromClassList("hotspot-marker--bound");
            markerRoot.RemoveFromClassList("hotspot-marker--outer-radius");
            markerRoot.RemoveFromClassList("hotspot-marker--inner-radius");

            switch (kind)
            {
                case HotspotKind.Curve:
                    markerRoot.AddToClassList("hotspot-marker--curve");
                    break;
                case HotspotKind.LowerCurve:
                    markerRoot.AddToClassList("hotspot-marker--lower-curve");
                    break;
                case HotspotKind.LowerBound:
                case HotspotKind.UpperBound:
                    markerRoot.AddToClassList("hotspot-marker--bound");
                    break;
                case HotspotKind.OuterRadius:
                    markerRoot.AddToClassList("hotspot-marker--outer-radius");
                    break;
                case HotspotKind.InnerRadius:
                    markerRoot.AddToClassList("hotspot-marker--inner-radius");
                    break;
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

        /// <summary>
        /// Cập nhật chuyển động hồi về góc ban đầu sau khi người dùng nhấc tay.
        /// </summary>
        public void StepDragReturn(float deltaTime)
        {
            if (!_isArReturning || deltaTime <= 0f)
            {
                return;
            }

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

        private void ApplyArDragRotation()
        {
            if (_rotatableGraphTransform == null || !_hasGraphBasePose)
            {
                return;
            }

            if (IsTrackingOriginTransform(_rotatableGraphTransform))
            {
                return;
            }

            var yawRotation = Quaternion.AngleAxis(_dragYawDegrees, Vector3.up);
            var pitchRotation = Quaternion.AngleAxis(_dragPitchDegrees, Vector3.right);
            _rotatableGraphTransform.localRotation = _graphBaseLocalRotation * yawRotation * pitchRotation;
            SyncHotspotMarkers();
        }

        private void RestoreBaseGraphPose()
        {
            if (_hasGraphBasePose && _rotatableGraphTransform != null
                && !IsTrackingOriginTransform(_rotatableGraphTransform))
            {
                _rotatableGraphTransform.localRotation = _graphBaseLocalRotation;
            }

            _hasGraphBasePose = false;
        }

        private void ResetArZoomImmediate()
        {
            if (_hasGraphBaseScale && _rotatableGraphTransform != null
                && !IsTrackingOriginTransform(_rotatableGraphTransform))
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

            _dragYawDegrees = 0f;
            _dragPitchDegrees = 0f;
            RestoreBaseGraphPose();
        }
    }
}
