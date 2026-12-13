using System;
using System.Collections.Generic;
using Grapher.Core;
using UnityEngine;

namespace Grapher.Tracking
{
    /// <summary>
    /// Định tuyến ITargetOrigin duy nhất cho UI/Graphing/Exercises khi Scene có nhiều ImageTarget (WS-01..03).
    /// Tự động ưu tiên target đang Tracked > ExtendedTracked, giữ nguyên target hiện tại nếu cùng mức ưu tiên.
    /// </summary>
    [DisallowMultipleComponent]
    public class ActiveTargetOriginRouter : MonoBehaviour, ITargetOrigin
    {
        [Header("Danh sách TargetOrigin (để trống sẽ tự lấy TargetOrigin.ActiveTargets)")]
        [SerializeField] private List<TargetOrigin> _explicitTargets = new List<TargetOrigin>();
        [SerializeField] private bool _useAllActiveTargetsWhenEmpty = true;

        private TargetOrigin _activeTarget;

        /// <summary>TargetOrigin đang được chọn làm gốc tọa độ chủ động.</summary>
        public TargetOrigin ActiveTarget => _activeTarget;

        /// <summary>Trạng thái tracking hiện tại của target đang chọn.</summary>
        public TrackingState CurrentState => _activeTarget != null ? _activeTarget.CurrentState : TrackingState.Unknown;

        /// <summary>Sự kiện bắn ra khi router chuyển sang một TargetOrigin khác (previous, current).</summary>
        public event Action<TargetOrigin, TargetOrigin> ActiveTargetChanged;

        public string TargetId => _activeTarget != null ? _activeTarget.TargetId : string.Empty;

        public Transform OriginTransform => _activeTarget != null ? _activeTarget.OriginTransform : null;

        public bool IsTracked => _activeTarget != null && _activeTarget.IsTracked;

        private void OnEnable()
        {
            RefreshActiveTarget();
        }

        private void Update()
        {
            RefreshActiveTarget();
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
        /// Đánh giá lại các ứng viên và chuyển ActiveTarget nếu có marker khác đạt mức tracking tốt hơn.
        /// </summary>
        public void RefreshActiveTarget()
        {
            IReadOnlyList<TargetOrigin> candidates = null;
            if (_explicitTargets.Count > 0)
            {
                candidates = _explicitTargets;
            }
            else if (_useAllActiveTargetsWhenEmpty)
            {
                candidates = TargetOrigin.ActiveTargets;
            }

            var next = SelectPreferredTarget(candidates, _activeTarget);
            if (next == _activeTarget)
            {
                return;
            }

            var previous = _activeTarget;
            _activeTarget = next;
            ActiveTargetChanged?.Invoke(previous, next);
        }

        /// <summary>
        /// Chọn target tối ưu theo thứ tự: Tracked (ưu tiên giữ currentTarget) -> ExtendedTracked (ưu tiên giữ currentTarget) -> fallback khả dụng.
        /// </summary>
        public static TargetOrigin SelectPreferredTarget(IReadOnlyList<TargetOrigin> candidates, TargetOrigin currentTarget)
        {
            if (candidates == null || candidates.Count == 0)
            {
                return null;
            }

            var currentUsable = IsUsable(currentTarget) && ContainsTarget(candidates, currentTarget);
            if (currentUsable && currentTarget.CurrentState == TrackingState.Tracked)
            {
                return currentTarget;
            }

            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (IsUsable(candidate) && candidate.CurrentState == TrackingState.Tracked)
                {
                    return candidate;
                }
            }

            if (currentUsable && currentTarget.CurrentState == TrackingState.ExtendedTracked)
            {
                return currentTarget;
            }

            for (var i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (IsUsable(candidate) && candidate.CurrentState == TrackingState.ExtendedTracked)
                {
                    return candidate;
                }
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
