using System;
using UnityEngine;

namespace Grapher.Core
{
    /// <summary>Dữ liệu tại thời điểm đọc. Không giữ lại để xác nhận lần quét sau.</summary>
    public readonly struct WorksheetSnapshot
    {
        public string RequestedId { get; }
        public string ResolvedId { get; }
        public WorksheetTrackingState State { get; }
        public Transform Origin { get; }

        /// <summary>Gốc nằm trong khung thật, không cộng biên giữ bám. Null khi không xác định.</summary>
        public bool? InViewport { get; }

        /// <summary>Giây theo Time.unscaledTime, null nếu chưa thấy trực tiếp trong phiên này.</summary>
        public float? LastDirectTime { get; }

        /// <summary>Một phiếu khác đang thấy trực tiếp, chỉ dùng để hướng dẫn quét.</summary>
        public string OtherDirectId { get; }

        /// <summary>Đủ điều kiện tracking để quét mới. UI quyết định khi nào bắt đầu và kết thúc quét.</summary>
        public bool CanScan => State == WorksheetTrackingState.Direct
            && Origin != null && Origin.gameObject.activeInHierarchy
            && !string.IsNullOrWhiteSpace(RequestedId)
            && string.Equals(RequestedId, ResolvedId, StringComparison.OrdinalIgnoreCase);

        public WorksheetSnapshot(string requestedId, string resolvedId, WorksheetTrackingState state,
            Transform origin, bool? inViewport, float? lastDirectTime, string otherDirectId)
        {
            RequestedId = requestedId;
            ResolvedId = resolvedId;
            State = state;
            Origin = origin;
            InViewport = inViewport;
            LastDirectTime = lastDirectTime;
            OtherDirectId = otherDirectId;
        }
    }
}
