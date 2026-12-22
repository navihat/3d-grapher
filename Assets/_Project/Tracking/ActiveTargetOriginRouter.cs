using System;
using System.Collections.Generic;
using Grapher.Core;
using UnityEngine;

namespace Grapher.Tracking
{
    /// <summary>
    /// Định tuyến ITargetOrigin duy nhất cho UI/Graphing/Exercises khi Scene có nhiều ImageTarget (WS-01..03).
    /// Bài học chỉ dùng đúng ID yêu cầu. Chế độ tự do ưu tiên Tracked, gần tâm và chống nhảy giữa các phiếu.
    /// </summary>
    [DisallowMultipleComponent]
    public class ActiveTargetOriginRouter : MonoBehaviour, ITargetOrigin, IWorksheetTracking
    {
        [Header("Danh sách TargetOrigin (để trống sẽ tự lấy TargetOrigin.ActiveTargets)")]
        [SerializeField] private List<TargetOrigin> _explicitTargets = new List<TargetOrigin>();
        [SerializeField] private bool _useAllActiveTargetsWhenEmpty = true;

        [Header("Chống giữ nhầm & nhảy qua lại giữa nhiều phiếu")]
        [Tooltip("Ưu tiên marker đang nằm gần tâm camera hơn khi nhiều marker cùng được nhận diện")]
        [SerializeField] private bool _preferTargetClosestToCameraCenter = true;
        [Tooltip("Chênh lệch khoảng cách tâm viewport tối thiểu để chuyển sang marker mới")]
        [SerializeField, Range(0f, 0.35f)] private float _centerSwitchMargin = 0.08f;
        [Tooltip("Thời gian trễ xác nhận (giây) trước khi đổi sang marker khác để lọc nhiễu 1–2 khung hình")]
        [SerializeField, Range(0f, 1.5f)] private float _switchDwellSeconds = 0.25f;
        [Tooltip("Bỏ qua trạng thái ExtendedTracked của marker đã rời khỏi khung hình camera")]
        [SerializeField] private bool _ignoreOffscreenExtendedTargets = true;
        [Tooltip("Biên mở rộng quanh khung hình chuẩn [0..1] cho marker đang giữ bám (ExtendedTracked)")]
        [SerializeField, Range(0f, 0.3f)] private float _viewportPadding = 0.12f;
        [Tooltip("Chỉ bật ObserverBehaviour của đúng phiếu đang chọn khi ở chế độ bài học để tránh marker khác chiếm slot 1/1 của Vuforia")]
        [SerializeField] private bool _isolateRequestedWorksheetObserver = true;

#if UNITY_EDITOR
        public bool ForceObserverIsolationForEditorTest { get; set; }
#endif

        private bool ShouldIsolateWorksheetObservers
        {
            get
            {
#if UNITY_EDITOR
                return _isolateRequestedWorksheetObserver && (Application.isPlaying || ForceObserverIsolationForEditorTest);
#else
                return _isolateRequestedWorksheetObserver && Application.isPlaying;
#endif
            }
        }

        private TargetOrigin _activeTarget;
        private TargetOrigin _lockedTarget;
        private TargetOrigin _pendingTarget;
        private float _pendingSinceTime;
        private Camera _cameraOverride;
        private Camera _cachedCamera;
        private WorksheetSnapshot _snapshot;
        private string _configurationIssue;

        public string RequestedId { get; private set; }

        /// <summary>TargetOrigin đang được chọn làm gốc tọa độ chủ động.</summary>
        public TargetOrigin ActiveTarget => _activeTarget;

        /// <summary>TargetOrigin đang được khóa thủ công (null nếu chạy tự động).</summary>
        public TargetOrigin LockedTarget => _lockedTarget;

        /// <summary>Trạng thái tracking hiện tại của target đang chọn.</summary>
        public TrackingState CurrentState => _activeTarget != null ? _activeTarget.CurrentState : TrackingState.Unknown;

        /// <summary>Sự kiện bắn ra khi router chuyển sang một TargetOrigin khác (previous, current).</summary>
        public event Action<TargetOrigin, TargetOrigin> ActiveTargetChanged;

        public string TargetId => _activeTarget != null ? _activeTarget.TargetId : string.Empty;

        public Transform OriginTransform => _activeTarget != null ? _activeTarget.OriginTransform : null;

        public bool IsTracked
        {
            get
            {
                if (_activeTarget == null)
                {
                    return false;
                }

                if (_activeTarget.CurrentState == TrackingState.Tracked)
                {
                    return true;
                }

                if (_activeTarget.CurrentState == TrackingState.ExtendedTracked)
                {
                    if (!_ignoreOffscreenExtendedTargets)
                    {
                        return true;
                    }

                    var cam = ResolveCamera();
                    return cam == null || IsTargetInViewport(_activeTarget, cam, _viewportPadding);
                }

                return false;
            }
        }

        private void OnEnable()
        {
            RefreshActiveTarget();
        }

        private void OnDisable()
        {
            SyncWorksheetObserverIsolation(null);
        }

        private void Update()
        {
            RefreshActiveTarget(Time.unscaledTime, applyDwell: true);
        }

        public void RequestWorksheet(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Cần mã phiếu để bắt đầu quét.", nameof(id));
            }

            if (!string.Equals(RequestedId, id, StringComparison.OrdinalIgnoreCase))
            {
                RequestedId = id;
                _configurationIssue = null;
                _lockedTarget = null;
                _pendingTarget = null;
            }
            SyncWorksheetObserverIsolation(RequestedId);
            RefreshActiveTarget();
        }

        public void ClearWorksheetRequest()
        {
            if (RequestedId == null)
            {
                return;
            }
            RequestedId = null;
            _configurationIssue = null;
            _snapshot = default;
            _pendingTarget = null;
            SyncWorksheetObserverIsolation(null);
            RefreshActiveTarget();
            LogRoute("rời bài");
        }

        private void SyncWorksheetObserverIsolation(string requestedId)
        {
            if (!ShouldIsolateWorksheetObservers)
            {
                return;
            }

            var candidates = GetCandidateTargets();
            if (candidates == null || candidates.Count == 0)
            {
                return;
            }

            if (requestedId == null)
            {
                for (var i = 0; i < candidates.Count; i++)
                {
                    if (candidates[i] != null)
                    {
                        candidates[i].SetObserverSuppressedByRouter(false);
                    }
                }

                return;
            }

            // Two passes: disable non-requested observers first so Vuforia releases its slot before enabling the requested one.
            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (candidate != null
                    && !string.Equals(candidate.TargetId, requestedId, StringComparison.OrdinalIgnoreCase))
                {
                    candidate.SetObserverSuppressedByRouter(true);
                }
            }

            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (candidate != null
                    && string.Equals(candidate.TargetId, requestedId, StringComparison.OrdinalIgnoreCase))
                {
                    candidate.SetObserverSuppressedByRouter(false);
                }
            }
        }

        public WorksheetSnapshot GetWorksheetSnapshot()
        {
            if (RequestedId == null || !isActiveAndEnabled)
            {
                return default;
            }

            // UI có thể đọc trước Update của router hoặc ngay khi nhấn quét.
            RefreshActiveTarget();
            return _snapshot;
        }

        private void OnApplicationPause(bool paused)
        {
            _pendingTarget = null;
            LogRoute(paused ? "vào nền" : "trở lại");
        }

        /// <summary>
        /// Gán danh sách TargetOrigin tường minh qua code (dùng trong khởi tạo runtime hoặc EditMode test).
        /// </summary>
        public void SetExplicitTargets(IReadOnlyList<TargetOrigin> targets)
        {
            _explicitTargets.Clear();
            if (targets != null)
            {
                for (var i = 0; i < targets.Count; i++)
                {
                    if (targets[i] != null)
                    {
                        _explicitTargets.Add(targets[i]);
                    }
                }
            }

            RefreshActiveTarget();
        }

        /// <summary>
        /// Khóa cứng router vào một TargetOrigin cụ thể (truyền null để trở về chế độ tự động).
        /// </summary>
        public void SetLockedTarget(TargetOrigin target)
        {
            if (RequestedId != null || _lockedTarget == target)
            {
                return;
            }
            _lockedTarget = target;
            _pendingTarget = null;
            RefreshActiveTarget();
            LogRoute("đổi khóa");
        }

        /// <summary>
        /// Gán Camera giả lập dùng trong EditMode test (truyền null để dùng lại Camera.main).
        /// </summary>
        public void SetCameraForTest(Camera cam)
        {
            _cameraOverride = cam;
        }

        /// <summary>
        /// Đánh giá lại ngay lập tức các ứng viên và chuyển ActiveTarget nếu cần (không áp dụng độ trễ dwell).
        /// </summary>
        public void RefreshActiveTarget()
        {
            RefreshActiveTarget(Time.unscaledTime, applyDwell: false);
        }

        /// <summary>
        /// Đánh giá lại các ứng viên tại thời điểm unscaledTime; khi applyDwell = true sẽ chờ đủ _switchDwellSeconds
        /// trước khi chuyển sang marker khác nhằm chống nhấp nháy giữ nhầm trạng thái.
        /// </summary>
        public void RefreshActiveTarget(float unscaledTime, bool applyDwell)
        {
            TargetOrigin next;
            if (RequestedId != null)
            {
                SyncWorksheetObserverIsolation(RequestedId);
                next = ResolveWorksheet(GetCandidateTargets(), ResolveCamera());
                applyDwell = false;
            }
            else if (_lockedTarget != null && IsUsable(_lockedTarget))
            {
                next = _lockedTarget;
                applyDwell = false;
            }
            else
            {
                var candidates = GetCandidateTargets();
                next = SelectPreferredTarget(
                    candidates,
                    _activeTarget,
                    ResolveCamera(),
                    _preferTargetClosestToCameraCenter,
                    _centerSwitchMargin,
                    _ignoreOffscreenExtendedTargets,
                    _viewportPadding);
            }

            if (next == _activeTarget)
            {
                _pendingTarget = null;
                return;
            }

            var needsDwell = applyDwell
                && _switchDwellSeconds > 0f
                && _activeTarget != null
                && next != null
                && IsUsable(_activeTarget);

            if (needsDwell)
            {
                if (_pendingTarget != next)
                {
                    _pendingTarget = next;
                    _pendingSinceTime = unscaledTime;
                    return;
                }

                if (unscaledTime - _pendingSinceTime < _switchDwellSeconds)
                {
                    return;
                }
            }

            _pendingTarget = null;
            var previous = _activeTarget;
            _activeTarget = next;
            if (RequestedId == null)
            {
                LogRoute("đổi gốc");
            }
            ActiveTargetChanged?.Invoke(previous, next);
        }

        private TargetOrigin ResolveWorksheet(IReadOnlyList<TargetOrigin> candidates, Camera camera)
        {
            TargetOrigin match = null;
            var duplicate = false;
            string otherId = null;
            var bestDistance = float.MaxValue;
            for (var i = 0; candidates != null && i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (!IsUsable(candidate))
                {
                    continue;
                }
                if (string.Equals(candidate.TargetId, RequestedId, StringComparison.OrdinalIgnoreCase))
                {
                    duplicate |= match != null && match != candidate;
                    match = candidate;
                    continue;
                }

                // Chỉ dùng phiếu khác để hướng dẫn người quét, không dùng làm gốc.
                if (candidate.CurrentState != TrackingState.Tracked || string.IsNullOrEmpty(candidate.TargetId))
                {
                    continue;
                }
                var distance = 0f;
                if (camera != null && (!TryGetViewportCenterDistance(candidate, camera, 0f,
                    out var visible, out distance) || !visible))
                {
                    continue;
                }
                if (otherId == null || distance < bestDistance ||
                    (distance == bestDistance && string.CompareOrdinal(candidate.TargetId, otherId) < 0))
                {
                    bestDistance = distance;
                    otherId = candidate.TargetId;
                }
            }

            var issue = duplicate ? "Trùng mã phiếu" : CheckWorksheetOrigin(match);
            if (issue != null)
            {
                match = null;
                if (issue != _configurationIssue)
                {
                    Debug.LogWarning($"[Tracking] {issue} ({RequestedId}).", this);
                }
            }
            _configurationIssue = issue;

            var state = match == null ? WorksheetTrackingState.Unknown : match.CurrentState switch
            {
                TrackingState.Tracked => WorksheetTrackingState.Direct,
                TrackingState.ExtendedTracked => WorksheetTrackingState.Extended,
                TrackingState.TrackingLost => WorksheetTrackingState.Lost,
                _ => WorksheetTrackingState.Unknown
            };
            bool? inViewport = match != null && camera != null && state != WorksheetTrackingState.Unknown
                && state != WorksheetTrackingState.Lost ? IsTargetInViewport(match, camera, 0f) : null;
            var previous = _snapshot;
            _snapshot = new WorksheetSnapshot(RequestedId, match?.TargetId, state,
                match?.GraphRoot, inViewport, match?.LastDirectTime, otherId);
            if (previous.RequestedId != RequestedId || previous.State != state ||
                previous.OtherDirectId != otherId || previous.Origin != _snapshot.Origin)
            {
                LogRoute("bài học");
            }
            return match;
        }

        private static string CheckWorksheetOrigin(TargetOrigin target)
        {
            if (target == null)
            {
                return "Không tìm thấy phiếu đang bật";
            }
            if (!target.ObserverAvailable)
            {
                return "Observer chưa sẵn sàng";
            }
            var root = target.GraphRoot;
            if (root == null)
            {
                return "Thiếu GraphRoot";
            }
            if (root == target.transform || !root.IsChildOf(target.transform))
            {
                return "GraphRoot không thuộc phiếu";
            }
            return root.gameObject.activeInHierarchy ? null : "GraphRoot đang tắt";
        }

        private void LogRoute(string reason)
        {
            var target = RequestedId == null ? _activeTarget : null;
            var id = target != null ? target.TargetId : _snapshot.ResolvedId;
            var origin = target != null ? target.GraphRoot : _snapshot.Origin;
            var state = target != null ? target.CurrentState.ToString() : _snapshot.State.ToString();
            var lockedId = _lockedTarget != null ? _lockedTarget.TargetId : "-";
            Debug.Log($"[Tracking] t={Time.unscaledTime:F3} {reason} request={RequestedId ?? "-"} " +
                $"router={id ?? "-"} root={origin != null} lock={lockedId} " +
                $"state={state} otherDirect={_snapshot.OtherDirectId ?? "-"}", this);
        }

        /// <summary>
        /// Chọn target tối ưu theo thứ tự: Tracked -> ExtendedTracked -> fallback khả dụng (không tính camera).
        /// </summary>
        public static TargetOrigin SelectPreferredTarget(IReadOnlyList<TargetOrigin> candidates, TargetOrigin currentTarget)
        {
            return SelectPreferredTarget(candidates, currentTarget, camera: null);
        }

        /// <summary>
        /// Chọn target tối ưu có xét vị trí trong khung hình camera:
        /// ưu tiên Tracked gần tâm màn hình (có biên hysteresis), bỏ qua ExtendedTracked đã ra ngoài khung hình.
        /// </summary>
        public static TargetOrigin SelectPreferredTarget(
            IReadOnlyList<TargetOrigin> candidates,
            TargetOrigin currentTarget,
            Camera camera,
            bool preferClosestToCenter = true,
            float centerSwitchMargin = 0.08f,
            bool ignoreOffscreenExtended = true,
            float viewportPadding = 0.12f)
        {
            if (candidates == null || candidates.Count == 0)
            {
                return null;
            }

            var currentUsable = IsUsable(currentTarget) && ContainsTarget(candidates, currentTarget);

            var trackedPick = PickBestInState(
                candidates,
                currentTarget,
                currentUsable,
                TrackingState.Tracked,
                camera,
                preferClosestToCenter,
                centerSwitchMargin,
                requireInViewport: false,
                viewportPadding);
            if (trackedPick != null)
            {
                return trackedPick;
            }

            var extendedPick = PickBestInState(
                candidates,
                currentTarget,
                currentUsable,
                TrackingState.ExtendedTracked,
                camera,
                preferClosestToCenter,
                centerSwitchMargin,
                requireInViewport: camera != null && ignoreOffscreenExtended,
                viewportPadding);
            if (extendedPick != null)
            {
                return extendedPick;
            }

            if (currentUsable)
            {
                return currentTarget;
            }

            for (var i = 0; i < candidates.Count; i++)
            {
                if (IsUsable(candidates[i]))
                {
                    return candidates[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Kiểm tra gốc tọa độ của target có đang nằm trong khung hình (kèm biên viewportPadding) của camera hay không.
        /// </summary>
        public static bool IsTargetInViewport(TargetOrigin target, Camera camera, float viewportPadding = 0.12f)
        {
            return TryGetViewportCenterDistance(target, camera, viewportPadding, out var inViewport, out _) && inViewport;
        }

        private IReadOnlyList<TargetOrigin> GetCandidateTargets()
        {
            if (_explicitTargets.Count > 0)
            {
                return _explicitTargets;
            }

            return _useAllActiveTargetsWhenEmpty ? TargetOrigin.ActiveTargets : null;
        }

        private Camera ResolveCamera()
        {
            if (_cameraOverride != null && _cameraOverride.isActiveAndEnabled)
            {
                return _cameraOverride;
            }

            if (_cachedCamera == null || !_cachedCamera.isActiveAndEnabled)
            {
                _cachedCamera = Camera.main;
            }

            return _cachedCamera;
        }

        private static TargetOrigin PickBestInState(
            IReadOnlyList<TargetOrigin> candidates,
            TargetOrigin currentTarget,
            bool currentUsable,
            TrackingState requiredState,
            Camera camera,
            bool preferClosestToCenter,
            float centerSwitchMargin,
            bool requireInViewport,
            float viewportPadding)
        {
            var currentMatchesState = currentUsable && currentTarget.CurrentState == requiredState;

            if (camera == null || (!preferClosestToCenter && !requireInViewport))
            {
                if (currentMatchesState)
                {
                    return currentTarget;
                }

                for (var i = 0; i < candidates.Count; i++)
                {
                    var candidate = candidates[i];
                    if (IsUsable(candidate) && candidate.CurrentState == requiredState)
                    {
                        return candidate;
                    }
                }

                return null;
            }

            TargetOrigin bestCandidate = null;
            var bestInViewport = false;
            var bestDist = float.MaxValue;

            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (!IsUsable(candidate) || candidate.CurrentState != requiredState)
                {
                    continue;
                }

                if (!TryGetViewportCenterDistance(candidate, camera, viewportPadding, out var inViewport, out var dist))
                {
                    continue;
                }

                if (requireInViewport && !inViewport)
                {
                    continue;
                }

                var isBetter = bestCandidate == null
                    || (inViewport && !bestInViewport)
                    || (inViewport == bestInViewport && dist < bestDist);

                if (isBetter)
                {
                    bestCandidate = candidate;
                    bestInViewport = inViewport;
                    bestDist = dist;
                }
            }

            if (bestCandidate == null)
            {
                return null;
            }

            if (!currentMatchesState || bestCandidate == currentTarget)
            {
                return bestCandidate;
            }

            if (!TryGetViewportCenterDistance(currentTarget, camera, viewportPadding, out var currentInViewport, out var currentDist))
            {
                return bestCandidate;
            }

            if (requireInViewport && !currentInViewport)
            {
                return bestCandidate;
            }

            if (!preferClosestToCenter)
            {
                return currentInViewport || !bestInViewport ? currentTarget : bestCandidate;
            }

            if (!currentInViewport && bestInViewport)
            {
                return bestCandidate;
            }

            // Giữ hysteresis theo biên khoảng cách tâm để tránh nhảy qua lại khi 2 phiếu gần nhau.
            if (currentInViewport && bestInViewport && bestDist + centerSwitchMargin < currentDist)
            {
                return bestCandidate;
            }

            return currentTarget;
        }

        private static bool TryGetViewportCenterDistance(
            TargetOrigin target,
            Camera camera,
            float viewportPadding,
            out bool inViewport,
            out float centerDistance)
        {
            inViewport = false;
            centerDistance = float.MaxValue;
            if (target == null || camera == null)
            {
                return false;
            }

            var origin = target.OriginTransform;
            if (origin == null)
            {
                return false;
            }

            var vp = camera.WorldToViewportPoint(origin.position);
            if (vp.z <= 0.01f)
            {
                return true;
            }

            inViewport = vp.x >= -viewportPadding
                && vp.x <= 1f + viewportPadding
                && vp.y >= -viewportPadding
                && vp.y <= 1f + viewportPadding;
            centerDistance = Vector2.Distance(new Vector2(vp.x, vp.y), new Vector2(0.5f, 0.5f));
            return true;
        }

        private static bool IsUsable(TargetOrigin target)
        {
            return target != null && target.isActiveAndEnabled;
        }

        private static bool ContainsTarget(IReadOnlyList<TargetOrigin> candidates, TargetOrigin target)
        {
            for (var i = 0; i < candidates.Count; i++)
            {
                if (candidates[i] == target)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
