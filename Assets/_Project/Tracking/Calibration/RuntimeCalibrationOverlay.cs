using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Grapher.Tracking.Calibration
{
    /// <summary>
    /// Bảng điều khiển OnGUI ẩn trên thiết bị thật (chạm 3 lần góc kích hoạt — mặc định góc trên trái — trong 1.2 giây hoặc nhấn F9)
    /// để xem marker đang track, tinh chỉnh tọa độ gốc O, bù tỉ lệ in ấn, ghi dữ liệu đo Gate 1 (B1, B2)
    /// và xuất báo cáo JSON / CSV / Markdown kèm sao chép vào clipboard.
    /// </summary>
    [DisallowMultipleComponent]
    public partial class RuntimeCalibrationOverlay : MonoBehaviour
    {
        public enum HotspotCorner
        {
            TopLeft = 0,
            TopRight = 1,
            BottomLeft = 2,
            BottomRight = 3
        }

        public readonly struct MarkerSignalInfo
        {
            public readonly TargetOrigin Target;
            public readonly string TargetId;
            public readonly string VuforiaName;
            public readonly TrackingState State;
            public readonly bool IsDetected;
            public readonly bool IsSelected;

            public MarkerSignalInfo(
                TargetOrigin target,
                string targetId,
                string vuforiaName,
                TrackingState state,
                bool isDetected,
                bool isSelected)
            {
                Target = target;
                TargetId = targetId;
                VuforiaName = vuforiaName;
                State = state;
                IsDetected = isDetected;
                IsSelected = isSelected;
            }
        }

        private enum OverlayTab
        {
            Calibration = 0,
            DistanceRuler = 1,
            TrackingMeasure = 2,
            AlignmentMeasure = 3
        }

        private const float TapWindowSeconds = 1.2f;
        private const int RequiredTapCount = 3;
        private const float HotspotBaseSizePx = 120f;
        private const float StabilitySampleIntervalSeconds = 0.05f;
        private const int StabilityBufferCapacity = 30; // ~1.5 giây
        private const float RelativeScaleRange = 0.10f;
        private const float RelativeScaleStep = 0.01f;

        private static readonly string[] QuickNotes = { "", "Ổn định", "Trễ nhẹ", "Rung", "Mất tracking" };
        private static readonly float[] DeviationPresetsMm = { 0f, 0.5f, 1f, 1.5f, 2f, 2.5f, 3f, 4f };
        private static readonly float[] RealRulerPresetsMm = { 10f, 20f, 30f, 50f, 100f };

        [Header("Cấu hình hiển thị")]
        [SerializeField] private bool _startVisible;
        [SerializeField] private bool _autoEnableRigWhenOpened = true;
        [SerializeField] private bool _autoFollowTrackedMarker = true;
        [SerializeField] private bool _showMiniDistanceHud;
        [Tooltip("Góc chạm 3 lần trong 1.2 giây để mở bảng hiệu chuẩn (mặc định TopLeft để tránh trùng nút menu góc trên phải)")]
        [SerializeField] private HotspotCorner _hotspotCorner = HotspotCorner.TopLeft;

        private readonly Dictionary<string, CalibrationMeasurementSession> _sessionsByTarget =
            new Dictionary<string, CalibrationMeasurementSession>(StringComparer.OrdinalIgnoreCase);
        private readonly CalibrationMeasurementSession _fallbackSession = new CalibrationMeasurementSession();
        private readonly TrackingState[] _stabilityBuffer = new TrackingState[StabilityBufferCapacity];
        private readonly StringBuilder _markerSummaryBuilder = new StringBuilder(128);
        private readonly List<MarkerSignalInfo> _signalSnapshot = new List<MarkerSignalInfo>(8);
        private readonly PaperRulerVisual _rulerVisual = new PaperRulerVisual();
        private readonly MarkerFeatureReferenceOverlay _markerRefOverlay = new MarkerFeatureReferenceOverlay();

        private bool _isVisible;
        private OverlayTab _activeTab = OverlayTab.Calibration;
        private int _selectedTargetIndex;
        private TargetOrigin _cachedTarget;
        private CalibrationTestRig _cachedRig;
        private ActiveTargetOriginRouter _cachedRouter;
        private Camera _cachedCamera;

        private float _stepMeters = 0.0005f;
        private int _tapCount;
        private float _firstTapTime = -10f;
        private string _statusMessage;
        private Vector2 _scrollPosition;

        private bool _isRulerPickMode;
        private bool _hasPointA;
        private Vector2 _pointALocalMeters;
        private bool _hasPointB;
        private Vector2 _pointBLocalMeters;
        private float _referenceRealMm = 50f;
        private Rect _lastOverlayPanelRect;
        private Rect _lastMiniHudRect;

        private int _stabilityWriteIndex;
        private int _stabilityCount;
        private float _nextStabilitySampleTime;

        private int _selectedDistanceIndex = 1; // mặc định 40 cm
        private int _selectedConditionIndex;
        private int _selectedNoteIndex = 1; // "Ổn định"
        private int _selectedViewAngleIndex;
        private int _selectedPointIndex;
        private float _selectedDeviationMm = 1.0f;

        private bool _showMarkerReferenceOverlay;
        private int _selectedFeaturePresetIndex;
        private float _selectedVisualErrorMm = 0.5f;

        private GUIStyle _boxStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _pillStyle;
        private bool _stylesInitialized;

        /// <summary>Trạng thái đang mở hay ẩn bảng hiệu chuẩn.</summary>
        public bool IsOverlayVisible => _isVisible;

        /// <summary>Hiển thị Mini HUD đo khoảng cách camera → mặt giấy ngay cả khi đóng overlay chính.</summary>
        public bool ShowMiniDistanceHud
        {
            get => _showMiniDistanceHud;
            set => _showMiniDistanceHud = value;
        }

        /// <summary>Đang bật chế độ chạm màn hình để chấm 2 điểm A → B trên mặt giấy hay không.</summary>
        public bool IsRulerPickMode => _isRulerPickMode;

        /// <summary>Bật hoặc tắt lớp phủ AR 1:1 đè lên các mốc đặc trưng của marker A1.5-Universal v2.</summary>
        public bool ShowMarkerReferenceOverlay
        {
            get => _showMarkerReferenceOverlay;
            set => SetMarkerReferenceOverlayVisible(value);
        }

        /// <summary>Góc màn hình nhận chạm 3 lần để bật/tắt bảng hiệu chuẩn.</summary>
        public HotspotCorner TriggerCorner
        {
            get => _hotspotCorner;
            set => _hotspotCorner = value;
        }

        /// <summary>Phiên đo đạc Gate 1 của marker đang chọn (tách riêng theo từng TargetId).</summary>
        public CalibrationMeasurementSession Session => GetSessionForTarget(_cachedTarget);

        /// <summary>Lấy hoặc tạo phiên đo đạc riêng cho một TargetId cụ thể.</summary>
        public CalibrationMeasurementSession GetSessionForTargetId(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId))
            {
                return _fallbackSession;
            }

            var key = targetId.Trim();
            if (!_sessionsByTarget.TryGetValue(key, out var session))
            {
                session = new CalibrationMeasurementSession();
                _sessionsByTarget[key] = session;
            }

            return session;
        }

        private CalibrationMeasurementSession GetSessionForTarget(TargetOrigin target)
        {
            if (target == null)
            {
                return _fallbackSession;
            }

            var key = !string.IsNullOrWhiteSpace(target.TargetId) ? target.TargetId : target.name;
            return GetSessionForTargetId(key);
        }

        private void Start()
        {
            _isVisible = _startVisible;
            _cachedCamera = Camera.main;
            RefreshSelectedTarget();
        }

        private void OnDestroy()
        {
            _rulerVisual.Dispose();
            _markerRefOverlay.Dispose();
        }

        private void Update()
        {
            if (IsToggleKeyPressed())
            {
                ToggleVisibility();
            }

            if (TryGetCornerTapThisFrame())
            {
                RegisterCornerTap();
            }
            else
            {
                HandleRulerPickInputThisFrame();
            }

            SampleStabilityIfDue();
            UpdateRulerVisual();
            UpdateMarkerReferenceOverlay();
        }

        private void OnGUI()
        {
            var hasRulerSegment = _hasPointA && _hasPointB;
            if (!_isVisible && !_showMiniDistanceHud && !hasRulerSegment)
            {
                return;
            }

            EnsureStyles();
            RefreshSelectedTarget();

            var scale = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
            var prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            var viewWidth = Screen.width / scale;
            var viewHeight = Screen.height / scale;

            if (hasRulerSegment && _cachedTarget != null && _cachedTarget.IsTracked)
            {
                DrawPaperRulerMidpointLabel(scale, viewWidth, viewHeight);
            }

            if (!_isVisible && _showMiniDistanceHud)
            {
                DrawMiniDistanceHud(viewWidth);
                GUI.matrix = prevMatrix;
                return;
            }

            if (!_isVisible)
            {
                GUI.matrix = prevMatrix;
                return;
            }

            var panelWidth = Mathf.Min(390f, viewWidth - 20f);
            var panelHeight = Mathf.Min(580f, viewHeight - 20f);
            var panelRect = new Rect(viewWidth - panelWidth - 10f, 10f, panelWidth, panelHeight);
            _lastOverlayPanelRect = panelRect;

            GUILayout.BeginArea(panelRect, _boxStyle);
            DrawHeader();

            if (_cachedTarget == null)
            {
                GUILayout.Label("Không tìm thấy TargetOrigin nào trong Scene.", _labelStyle);
                if (GUILayout.Button("Đóng", _buttonStyle))
                {
                    SetOverlayVisible(false);
                }
                GUILayout.EndArea();
                GUI.matrix = prevMatrix;
                return;
            }

            DrawTargetSelector();
            DrawGate1Hud();
            GUILayout.Space(4f);
            DrawTabSelector();
            GUILayout.Space(4f);

            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);
            switch (_activeTab)
            {
                case OverlayTab.Calibration:
                    DrawMarkerSignalBoard();
                    GUILayout.Space(6f);
                    DrawOffsetControls();
                    GUILayout.Space(6f);
                    DrawScaleControls();
                    GUILayout.Space(6f);
                    DrawActionButtons();
                    break;
                case OverlayTab.DistanceRuler:
                    DrawDistanceRulerTab();
                    break;
                case OverlayTab.TrackingMeasure:
                    DrawTrackingMeasureTab();
                    break;
                case OverlayTab.AlignmentMeasure:
                    DrawAlignmentMeasureTab();
                    break;
            }

            if (!string.IsNullOrEmpty(_statusMessage))
            {
                GUILayout.Space(4f);
                var prevColor = GUI.color;
                GUI.color = new Color(0.55f, 1f, 0.65f);
                GUILayout.Label(_statusMessage, _labelStyle);
                GUI.color = prevColor;
            }
            GUILayout.EndScrollView();

            GUILayout.EndArea();
            GUI.matrix = prevMatrix;
        }

        /// <summary>Đặt trạng thái hiển thị bảng hiệu chuẩn.</summary>
        public void SetOverlayVisible(bool visible)
        {
            _isVisible = visible;
            _statusMessage = null;
            _tapCount = 0;
            _firstTapTime = -10f;
            if (!visible)
            {
                _lastOverlayPanelRect = Rect.zero;
            }
            if (visible && _autoEnableRigWhenOpened)
            {
                RefreshSelectedTarget();
                if (_cachedRig != null && !_cachedRig.IsRigVisible)
                {
                    _cachedRig.SetRigVisible(true);
                }
            }
        }

        private void ToggleVisibility()
        {
            SetOverlayVisible(!_isVisible);
        }

        private void RefreshSelectedTarget()
        {
            var targets = TargetOrigin.ActiveTargets;
            if (targets.Count == 0)
            {
                _cachedTarget = null;
                _cachedRig = null;
                return;
            }

            var needsInitialBind = _cachedTarget == null || !_cachedTarget.isActiveAndEnabled;
            if (!needsInitialBind && !_autoFollowTrackedMarker)
            {
                return;
            }

            var router = ResolveRouter();
            if (_autoFollowTrackedMarker && router != null && router.ActiveTarget != null && router.ActiveTarget.isActiveAndEnabled)
            {
                if (needsInitialBind || router.ActiveTarget != _cachedTarget)
                {
                    SelectTarget(router.ActiveTarget, disableAutoFollow: false);
                }
                return;
            }

            var preferred = ActiveTargetOriginRouter.SelectPreferredTarget(targets, _cachedTarget, GetActiveCamera());
            if (preferred == null)
            {
                var fallbackIdx = needsInitialBind ? 0 : Mathf.Clamp(_selectedTargetIndex, 0, targets.Count - 1);
                preferred = targets[fallbackIdx];
            }

            if (needsInitialBind || preferred != _cachedTarget)
            {
                SelectTarget(preferred, disableAutoFollow: false);
            }
        }

        private ActiveTargetOriginRouter ResolveRouter()
        {
            if (_cachedRouter == null)
            {
                _cachedRouter = GetComponent<ActiveTargetOriginRouter>();
            }
            return _cachedRouter;
        }

        /// <summary>Chọn trực tiếp một TargetOrigin làm marker đang hiệu chuẩn/đo kiểm.</summary>
        public void SelectTarget(TargetOrigin target, bool disableAutoFollow = false)
        {
            if (disableAutoFollow)
            {
                _autoFollowTrackedMarker = false;
            }

            if (target != null)
            {
                var targets = TargetOrigin.ActiveTargets;
                for (var i = 0; i < targets.Count; i++)
                {
                    if (targets[i] == target)
                    {
                        _selectedTargetIndex = i;
                        break;
                    }
                }
            }

            BindTarget(target);
        }

        private void BindTarget(TargetOrigin target)
        {
            if (_cachedTarget != target)
            {
                ResetStabilityBuffer();
                ClearRulerPoints();
            }

            _cachedTarget = target;
            _cachedRig = null;
            if (target != null)
            {
                _cachedRig = target.GetComponent<CalibrationTestRig>();
                if (_cachedRig == null)
                {
                    _cachedRig = target.GetComponentInChildren<CalibrationTestRig>(true);
                }

                if (_isVisible && _autoEnableRigWhenOpened && _cachedRig != null && !_cachedRig.IsRigVisible)
                {
                    _cachedRig.SetRigVisible(true);
                }
            }
            UpdateRulerVisual();
            UpdateMarkerReferenceOverlay();
        }

        private void EnsureRigComponent()
        {
            if (_cachedRig != null || _cachedTarget == null)
            {
                return;
            }

            _cachedRig = _cachedTarget.GetComponent<CalibrationTestRig>();
            if (_cachedRig == null)
            {
                _cachedRig = _cachedTarget.gameObject.AddComponent<CalibrationTestRig>();
            }
        }

        private Camera GetActiveCamera()
        {
            if (_cachedCamera == null || !_cachedCamera.isActiveAndEnabled)
            {
                _cachedCamera = Camera.main;
            }
            return _cachedCamera;
        }

        private void EnsureStyles()
        {
            if (_stylesInitialized)
            {
                return;
            }

            _stylesInitialized = true;
            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(10, 10, 10, 10)
            };
            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 14
            };
            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true
            };
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12
            };
            _pillStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }
    }
}
