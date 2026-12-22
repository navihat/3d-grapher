using System;
using System.Collections.Generic;
using UnityEngine;
using Vuforia;
using Grapher.Core;
using Grapher.Tracking.Calibration;

namespace Grapher.Tracking
{
    /// <summary>
    /// Thành phần gắn trên ImageTarget của Vuforia để cung cấp Transform gốc O đã chuẩn hóa (1cm = 1 đơn vị)
    /// và quản lý cấu hình căn chỉnh mặc định lẫn tinh chỉnh runtime.
    /// </summary>
    [RequireComponent(typeof(ObserverBehaviour))]
    public class TargetOrigin : MonoBehaviour, ITargetOrigin
    {
        public const float MinMetersPerUnit = 0.005f;
        public const float MaxMetersPerUnit = 0.050f;
        public const float DefaultSurfaceLiftMeters = 0.0005f;

        private static readonly List<TargetOrigin> ActiveInstances = new List<TargetOrigin>();

        [Header("Target Identity")]
        [Tooltip("Mã định danh của phiếu bài tập")]
        [SerializeField] private string _targetId = "worksheet_lesson13_01";

        [Header("Coordinate Origin")]
        [Tooltip("Transform gốc O(0,0,0) trùng khít hệ trục in trên giấy")]
        [SerializeField] private Transform _graphRoot;

        [Header("Calibration Defaults")]
        [Tooltip("Độ lệch gốc O (mét) trên mặt phẳng XZ so với tâm ImageTarget")]
        [SerializeField] private Vector2 _defaultOriginOffsetMeters;

        [Tooltip("Tỉ lệ mét cho mỗi đơn vị đồ thị (mặc định 0.01 = 1 cm)")]
        [SerializeField] private float _defaultMetersPerUnit = 0.01f;

        [Tooltip("Độ nâng khỏi mặt giấy (mét) để tránh z-fighting, mặc định 0.5 mm")]
        [SerializeField] private float _surfaceLiftMeters = DefaultSurfaceLiftMeters;

        [Tooltip("Tự động áp cấu hình căn chỉnh lên GraphRoot khi khởi chạy")]
        [SerializeField] private bool _applyCalibrationOnAwake = true;

        [Tooltip("Tự động nạp bản tinh chỉnh đã lưu trong PlayerPrefs khi khởi chạy")]
        [SerializeField] private bool _loadSavedCalibrationOnAwake = true;

        [SerializeField, HideInInspector] private bool _hasConfiguredDefault;

        private const float ExtendedSlotReleaseDelaySeconds = 0.2f;

        private ObserverBehaviour _observer;
        private VuforiaApplication _application;
        private World _world;
        private bool _appPaused;
        private bool _enginePaused;
        private bool _awaitingFrame;
        private float _extendedSinceTime = -1f;
        private bool _reEnableObserverNextFrame;
        private bool _observerSuppressedByRouter;
        private bool _disabledObserverByRouter;
        private Status _rawStatus;
        private StatusInfo _statusInfo;
        private TrackingState _currentState = TrackingState.Unknown;
        private Vector2 _runtimeOffsetMeters;
        private float _runtimeMetersPerUnit = 0.01f;

        /// <summary>
        /// Danh sách các TargetOrigin đang hoạt động trên Scene (tránh gọi FindObjects trong Update/OnGUI).
        /// </summary>
        public static IReadOnlyList<TargetOrigin> ActiveTargets => ActiveInstances;

        /// <summary>
        /// Sự kiện bắn ra khi trạng thái tracking thay đổi (Tracked, ExtendedTracked, Lost).
        /// </summary>
        public event Action<TrackingStatusChangedEventArgs> OnTrackingStatusChanged;

        public string TargetId => _targetId;

        public Transform OriginTransform => _graphRoot != null ? _graphRoot : transform;

        public Transform GraphRoot => _graphRoot;

        public bool IsTracked => CurrentState == TrackingState.Tracked || CurrentState == TrackingState.ExtendedTracked;

        internal bool ObserverAvailable => isActiveAndEnabled && _observer != null && _observer.isActiveAndEnabled;

        public TrackingState CurrentState => ObserverAvailable ? _currentState : TrackingState.Unknown;

        public float? LastDirectTime { get; private set; }

        public bool HasSavedOverride { get; private set; }

        public Vector2 DefaultOriginOffsetMeters => _defaultOriginOffsetMeters;

        public float DefaultMetersPerUnit => _defaultMetersPerUnit;

        public float SurfaceLiftMeters => _surfaceLiftMeters;

        public Vector2 ActiveOriginOffsetMeters => _runtimeOffsetMeters;

        public float ActiveMetersPerUnit => _runtimeMetersPerUnit;

        private void Awake()
        {
            _observer = GetComponent<ObserverBehaviour>();
            InitializeCalibration();
        }

        private void OnEnable()
        {
            _appPaused = false;
            if (!ActiveInstances.Contains(this))
            {
                ActiveInstances.Add(this);
            }

            if (_observer == null)
            {
                _observer = GetComponent<ObserverBehaviour>();
            }
            if (_observer != null)
            {
                _observer.OnTargetStatusChanged += HandleTargetStatusChanged;
            }

            // Instance khởi tạo dịch vụ Vuforia, chỉ dùng khi đang chạy ứng dụng.
            if (!Application.isPlaying)
            {
                return;
            }
            _application = VuforiaApplication.Instance;
            _application.OnVuforiaStarted += BindWorld;
            _application.OnVuforiaPaused += HandleEnginePause;
            _application.OnVuforiaStopped += UnbindWorld;
            _enginePaused = !_application.IsRunning;
            if (_application.IsRunning)
            {
                BindWorld();
            }
        }

        private void OnDisable()
        {
            _reEnableObserverNextFrame = false;
            _extendedSinceTime = -1f;
            _observerSuppressedByRouter = false;
            _disabledObserverByRouter = false;
            ActiveInstances.Remove(this);
            if (_application != null)
            {
                _application.OnVuforiaStarted -= BindWorld;
                _application.OnVuforiaPaused -= HandleEnginePause;
                _application.OnVuforiaStopped -= UnbindWorld;
                _application = null;
            }
            if (_observer != null)
            {
                _observer.OnTargetStatusChanged -= HandleTargetStatusChanged;
            }

            UnbindWorld();
        }

        private void BindWorld()
        {
            _enginePaused = false;
            var behaviour = VuforiaBehaviour.Instance;
            var world = behaviour != null ? behaviour.World : null;
            if (_world == world)
            {
                return;
            }

            if (_world != null)
            {
                _world.OnStateUpdated -= HandleWorldUpdated;
            }
            _world = world;
            if (_world != null)
            {
                _world.OnStateUpdated += HandleWorldUpdated;
                if (!_awaitingFrame && !_appPaused && ObserverAvailable)
                {
                    ReadStatus(_observer.TargetStatus);
                }
            }
        }

        private void UnbindWorld()
        {
            _enginePaused = true;
            if (_world != null)
            {
                _world.OnStateUpdated -= HandleWorldUpdated;
                _world = null;
            }
            InvalidateObservation();
        }

        private void OnApplicationPause(bool paused)
        {
            if (_appPaused == paused)
            {
                return;
            }
            _appPaused = paused;
            InvalidateObservation();
        }

        private void HandleEnginePause(bool paused)
        {
            _enginePaused = paused;
            InvalidateObservation();
            if (!paused && _application != null && _world == null)
            {
                BindWorld();
            }
        }

        private void Update()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (_reEnableObserverNextFrame)
            {
                _reEnableObserverNextFrame = false;
                if (!_observerSuppressedByRouter && _observer != null && isActiveAndEnabled)
                {
                    _observer.enabled = true;
                }

                return;
            }

            if (_observerSuppressedByRouter)
            {
                _extendedSinceTime = -1f;
                return;
            }

            if (_currentState == TrackingState.ExtendedTracked)
            {
                if (_extendedSinceTime < 0f)
                {
                    _extendedSinceTime = Time.unscaledTime;
                }
                else if (Time.unscaledTime - _extendedSinceTime >= ExtendedSlotReleaseDelaySeconds)
                {
                    ReleaseExtendedTrackingSlot();
                }
            }
            else
            {
                _extendedSinceTime = -1f;
            }
        }

        internal void SetObserverSuppressedByRouter(bool suppressed)
        {
            if (_observer == null)
            {
                _observer = GetComponent<ObserverBehaviour>();
            }

            if (_observerSuppressedByRouter == suppressed)
            {
                if (!suppressed && _disabledObserverByRouter && _observer != null && isActiveAndEnabled)
                {
                    _disabledObserverByRouter = false;
                    _observer.enabled = true;
                }

                return;
            }

            _observerSuppressedByRouter = suppressed;
            _reEnableObserverNextFrame = false;
            _extendedSinceTime = -1f;

            if (suppressed)
            {
                if (_observer != null && _observer.enabled)
                {
                    _observer.enabled = false;
                    _disabledObserverByRouter = true;
                }

                InvalidateObservation();
            }
            else
            {
                if (_disabledObserverByRouter && _observer != null && isActiveAndEnabled)
                {
                    _disabledObserverByRouter = false;
                    _observer.enabled = true;
                }

                InvalidateObservation();
            }
        }

        internal void ReleaseExtendedTrackingSlot()
        {
            if (!Application.isPlaying
                || _observerSuppressedByRouter
                || _observer == null
                || !_observer.enabled
                || _currentState != TrackingState.ExtendedTracked)
            {
                return;
            }

            _observer.enabled = false;
            _reEnableObserverNextFrame = true;
            _extendedSinceTime = -1f;
            InvalidateObservation();
        }

        private void InvalidateObservation()
        {
            _awaitingFrame = true;
            LastDirectTime = null;
            ApplyState(TrackingState.Unknown, Time.unscaledTime);
        }

        private void HandleWorldUpdated()
        {
            if (BeginObservation())
            {
                ReadStatus(_observer.TargetStatus);
            }
        }

        private bool BeginObservation()
        {
            if (!ObserverAvailable || _appPaused || _enginePaused)
            {
                if (!_awaitingFrame)
                {
                    InvalidateObservation();
                }
                return false;
            }

            // Sau khi trở lại từ nền, chỉ tin trạng thái trong khung hình mới.
            _awaitingFrame = false;
            return true;
        }

        /// <summary>
        /// Trả về chữ ký của bộ thông số mặc định hiện tại để đối chiếu với PlayerPrefs.
        /// </summary>
        public string GetDefaultSignature()
        {
            return CalibrationPersistence.ComputeDefaultSignature(_defaultOriginOffsetMeters, _defaultMetersPerUnit);
        }

        /// <summary>
        /// Trả về tên target khai báo trên ObserverBehaviour của Vuforia (nếu có).
        /// </summary>
        public string GetVuforiaTargetName()
        {
            if (_observer == null)
            {
                _observer = GetComponent<ObserverBehaviour>();
            }
            return _observer != null ? _observer.TargetName : string.Empty;
        }

        /// <summary>
        /// Trả về chiều rộng vật lý (mét) của ImageTargetBehaviour nếu có, ngược lại trả về 0.
        /// </summary>
        public float GetVuforiaTargetWidthMeters()
        {
            var imageTarget = _observer as ImageTargetBehaviour ?? GetComponent<ImageTargetBehaviour>();
            return imageTarget != null ? imageTarget.GetSize().x : 0f;
        }

        /// <summary>
        /// Áp dụng giá trị offset và scale mới tại runtime và cập nhật Transform của GraphRoot ngay lập tức.
        /// </summary>
        public void ApplyRuntimeCalibration(Vector2 offsetMeters, float unitScaleMeters)
        {
            _runtimeOffsetMeters = offsetMeters;
            _runtimeMetersPerUnit = ClampScale(unitScaleMeters);
            ApplyTransformToGraphRoot();
        }

        /// <summary>
        /// Lưu bộ giá trị tinh chỉnh runtime hiện tại vào PlayerPrefs kèm chữ ký mặc định.
        /// </summary>
        public void SaveRuntimeCalibration()
        {
            CalibrationPersistence.Save(_targetId, _runtimeOffsetMeters, _runtimeMetersPerUnit, GetDefaultSignature());
            HasSavedOverride = true;
        }

        /// <summary>
        /// Khôi phục thông số runtime về giá trị mặc định, đồng thời xóa bản lưu cục bộ nếu clearSaved = true.
        /// </summary>
        public void ResetRuntimeCalibration(bool clearSaved = true)
        {
            if (clearSaved)
            {
                CalibrationPersistence.Clear(_targetId);
                HasSavedOverride = false;
            }

            _runtimeOffsetMeters = _defaultOriginOffsetMeters;
            _runtimeMetersPerUnit = ClampScale(_defaultMetersPerUnit);
            ApplyTransformToGraphRoot();
        }

        /// <summary>
        /// Cập nhật giá trị mặc định trong Editor (từ Inspector, Scene Picker hoặc Sync Manifest) và căn chỉnh GraphRoot.
        /// </summary>
        public void SetDefaultCalibrationInEditor(Vector2 offsetMeters, float unitScaleMeters)
        {
            _defaultOriginOffsetMeters = offsetMeters;
            _defaultMetersPerUnit = ClampScale(unitScaleMeters);
            _hasConfiguredDefault = true;
            _runtimeOffsetMeters = _defaultOriginOffsetMeters;
            _runtimeMetersPerUnit = _defaultMetersPerUnit;
            ApplyTransformToGraphRoot();
        }

        /// <summary>
        /// Lấy tọa độ và tỉ lệ hiện có trên GraphRoot để lưu làm thông số mặc định.
        /// </summary>
        public bool CaptureDefaultCalibrationFromGraphRoot()
        {
            if (_graphRoot == null)
            {
                return false;
            }

            var pos = _graphRoot.localPosition;
            var scale = _graphRoot.localScale.x > 0f ? _graphRoot.localScale.x : 0.01f;
            SetDefaultCalibrationInEditor(new Vector2(pos.x, pos.z), scale);
            return true;
        }

        /// <summary>
        /// Tìm Transform con tên "GraphRoot" hoặc tạo mới nếu chưa tồn tại.
        /// </summary>
        public Transform EnsureGraphRootExists()
        {
            if (_graphRoot != null)
            {
                return _graphRoot;
            }

            var existing = transform.Find("GraphRoot");
            if (existing != null)
            {
                _graphRoot = existing;
                return _graphRoot;
            }

            var rootObject = new GameObject("GraphRoot");
            rootObject.transform.SetParent(transform, false);
            rootObject.transform.localPosition = new Vector3(
                _defaultOriginOffsetMeters.x,
                _surfaceLiftMeters,
                _defaultOriginOffsetMeters.y);
            rootObject.transform.localRotation = Quaternion.identity;
            rootObject.transform.localScale = Vector3.one * ClampScale(_defaultMetersPerUnit);
            _graphRoot = rootObject.transform;
            return _graphRoot;
        }

        private void InitializeCalibration()
        {
            // Giữ nguyên vị trí GraphRoot đặt tay ở các scene cũ nếu chưa từng cấu hình thông số mặc định mới.
            if (!_hasConfiguredDefault && _graphRoot != null && _defaultOriginOffsetMeters == Vector2.zero
                && (Mathf.Abs(_graphRoot.localPosition.x) > 1e-5f || Mathf.Abs(_graphRoot.localPosition.z) > 1e-5f))
            {
                var pos = _graphRoot.localPosition;
                _defaultOriginOffsetMeters = new Vector2(pos.x, pos.z);
                if (_graphRoot.localScale.x > 0f)
                {
                    _defaultMetersPerUnit = ClampScale(_graphRoot.localScale.x);
                }
            }

            _runtimeOffsetMeters = _defaultOriginOffsetMeters;
            _runtimeMetersPerUnit = ClampScale(_defaultMetersPerUnit);
            HasSavedOverride = false;

            if (!_applyCalibrationOnAwake)
            {
                return;
            }

            if (_loadSavedCalibrationOnAwake
                && CalibrationPersistence.TryLoad(_targetId, GetDefaultSignature(), out var savedOffset, out var savedScale))
            {
                _runtimeOffsetMeters = savedOffset;
                _runtimeMetersPerUnit = ClampScale(savedScale);
                HasSavedOverride = true;
            }

            ApplyTransformToGraphRoot();
        }

        private void ApplyTransformToGraphRoot()
        {
            if (_graphRoot == null)
            {
                return;
            }

            _graphRoot.localPosition = new Vector3(_runtimeOffsetMeters.x, _surfaceLiftMeters, _runtimeOffsetMeters.y);
            _graphRoot.localRotation = Quaternion.identity;
            _graphRoot.localScale = Vector3.one * _runtimeMetersPerUnit;
        }

        private static float ClampScale(float scale)
        {
            if (float.IsNaN(scale) || float.IsInfinity(scale) || scale <= 0f)
            {
                return 0.01f;
            }

            return Mathf.Clamp(scale, MinMetersPerUnit, MaxMetersPerUnit);
        }

        private void HandleTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus targetStatus)
        {
            if (!ObserverAvailable)
            {
                InvalidateObservation();
            }
            else if (!_awaitingFrame && !_appPaused && !_enginePaused)
            {
                ReadStatus(targetStatus);
            }
        }

        private void ReadStatus(TargetStatus status)
        {
            var state = ConvertStatus(status);
            if (_rawStatus != status.Status || _statusInfo != status.StatusInfo || state != _currentState)
            {
                _rawStatus = status.Status;
                _statusInfo = status.StatusInfo;
                Debug.Log($"[Tracking] t={Time.unscaledTime:F3} id={_targetId} vuforia={_observer.TargetName} " +
                    $"status={_rawStatus} info={_statusInfo} root={_graphRoot != null}", this);
            }
            ApplyState(state, Time.unscaledTime);
        }

        private void ApplyState(TrackingState state, float now)
        {
            if (state == TrackingState.Tracked)
            {
                LastDirectTime = now;
            }
            if (state == _currentState)
            {
                return;
            }

            var oldState = _currentState;
            _currentState = state;
            OnTrackingStatusChanged?.Invoke(new TrackingStatusChangedEventArgs(_targetId, oldState, state));
        }

#if UNITY_EDITOR
        /// <summary>Mô phỏng một khung hình mới trong EditMode, kể cả khi trạng thái không đổi.</summary>
        public void SetTrackingStateForEditorTest(TrackingState state, float? unscaledTime = null)
        {
            if (_observer == null)
            {
                _observer = GetComponent<ObserverBehaviour>();
            }
            if (BeginObservation())
            {
                ApplyState(state, unscaledTime ?? Time.unscaledTime);
            }
        }

        /// <summary>
        /// Chỉ dùng trong EditMode test để mô phỏng OnEnable/OnDisable đăng ký vào ActiveTargets.
        /// </summary>
        public void SetActiveRegistryForEditorTest(bool registered)
        {
            if (registered)
            {
                if (!ActiveInstances.Contains(this))
                {
                    ActiveInstances.Add(this);
                }
            }
            else
            {
                ActiveInstances.Remove(this);
            }
        }
#endif

        private TrackingState ConvertStatus(TargetStatus status)
        {
            switch (status.Status)
            {
                case Status.TRACKED:
                    return TrackingState.Tracked;
                case Status.EXTENDED_TRACKED:
                    return TrackingState.ExtendedTracked;
                case Status.NO_POSE:
                case Status.LIMITED:
                    return TrackingState.TrackingLost;
                default:
                    return TrackingState.Unknown;
            }
        }
    }
}
