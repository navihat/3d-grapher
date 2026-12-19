using System.Collections.Generic;
using Grapher.Core;
using UnityEngine;

namespace Grapher.Graphing
{
    public enum AxisId
    {
        X,
        Y,
        Z
    }

    /// <summary>Một đường gấp khúc của bộ trục (thân trục, đầu mũi tên hoặc vạch chia).</summary>
    public readonly struct AxisPolyline
    {
        public AxisPolyline(AxisId axis, Vector3[] points)
        {
            Axis = axis;
            Points = points;
        }

        public AxisId Axis { get; }
        public Vector3[] Points { get; }
    }

    /// <summary>
    /// Hình học thuần của ba trục. Trục toán học Ox, Oy nằm trên giấy: Ox là trục X của Unity, Oy là trục Z của Unity
    /// (khớp với cách GraphRenderer đặt điểm (x, y) ở Vector3(x, lift, y)). Trục Oz toán học vuông góc giấy,
    /// hướng về camera, là trục Y của Unity; nó nằm trong mặt phẳng Oy–Oz cùng mặt cắt của khối quay quanh Ox.
    /// </summary>
    public static class AxisGeometry
    {
        public const int MaxTicksPerAxis = 8;

        /// <summary>Trả về null nếu hợp lệ, hoặc thông báo lỗi tiếng Việt.</summary>
        public static string Validate(AxesSpec spec)
        {
            if (!IsFinite(spec.XMin) || !IsFinite(spec.XMax) || !IsFinite(spec.YMin) || !IsFinite(spec.YMax)
                || !IsFinite(spec.ZMax))
            {
                return "Phạm vi trục tọa độ phải là số hữu hạn.";
            }
            if (!(spec.XMin < 0f && spec.XMax > 0f) || !(spec.YMin < 0f && spec.YMax > 0f))
            {
                return "Trục Ox và Oy phải chứa gốc tọa độ O.";
            }
            if (!(spec.ZMax > 0f))
            {
                return "Trục Oz phải có chiều dài dương.";
            }
            return null;
        }

        /// <summary>
        /// Số đường gấp khúc tối đa của một bộ trục: 3 thân, 3 đầu mũi tên, và tối đa MaxTicksPerAxis vạch mỗi trục.
        /// </summary>
        public static int MaxPolylineCount => 6 + 3 * MaxTicksPerAxis;

        /// <param name="lift">Độ nâng của Ox, Oy khỏi mặt giấy (đơn vị đồ thị).</param>
        /// <param name="tickHalf">Nửa chiều dài vạch chia.</param>
        /// <param name="arrowLength">Chiều dài đầu mũi tên.</param>
        /// <param name="arrowHalfWidth">Nửa bề rộng đầu mũi tên.</param>
        public static List<AxisPolyline> Build(AxesSpec spec, float lift, float tickHalf, float arrowLength,
            float arrowHalfWidth)
        {
            var lines = new List<AxisPolyline>(MaxPolylineCount);

            // Ox
            lines.Add(new AxisPolyline(AxisId.X, new[] { new Vector3(spec.XMin, lift, 0f), new Vector3(spec.XMax, lift, 0f) }));
            lines.Add(new AxisPolyline(AxisId.X, new[]
            {
                new Vector3(spec.XMax - arrowLength, lift, arrowHalfWidth),
                new Vector3(spec.XMax, lift, 0f),
                new Vector3(spec.XMax - arrowLength, lift, -arrowHalfWidth)
            }));
            // Oy
            lines.Add(new AxisPolyline(AxisId.Y, new[] { new Vector3(0f, lift, spec.YMin), new Vector3(0f, lift, spec.YMax) }));
            lines.Add(new AxisPolyline(AxisId.Y, new[]
            {
                new Vector3(arrowHalfWidth, lift, spec.YMax - arrowLength),
                new Vector3(0f, lift, spec.YMax),
                new Vector3(-arrowHalfWidth, lift, spec.YMax - arrowLength)
            }));
            // Oz: từ giấy dựng thẳng lên
            lines.Add(new AxisPolyline(AxisId.Z, new[] { new Vector3(0f, lift, 0f), new Vector3(0f, spec.ZMax, 0f) }));
            lines.Add(new AxisPolyline(AxisId.Z, new[]
            {
                new Vector3(arrowHalfWidth, spec.ZMax - arrowLength, 0f),
                new Vector3(0f, spec.ZMax, 0f),
                new Vector3(-arrowHalfWidth, spec.ZMax - arrowLength, 0f)
            }));

            AddTicks(lines, AxisId.X, spec.XTicks, spec.XMin, spec.XMax,
                t => new Vector3(t, lift, -tickHalf), t => new Vector3(t, lift, tickHalf));
            AddTicks(lines, AxisId.Y, spec.YTicks, spec.YMin, spec.YMax,
                t => new Vector3(-tickHalf, lift, t), t => new Vector3(tickHalf, lift, t));
            AddTicks(lines, AxisId.Z, spec.ZTicks, 0f, spec.ZMax,
                t => new Vector3(-tickHalf, t, 0f), t => new Vector3(tickHalf, t, 0f));
            return lines;
        }

        // Bỏ vạch trùng gốc hoặc nằm ngoài trục; chỉ lấy tối đa MaxTicksPerAxis vạch đầu.
        private static void AddTicks(List<AxisPolyline> lines, AxisId axis, float[] ticks, float min, float max,
            System.Func<float, Vector3> start, System.Func<float, Vector3> end)
        {
            if (ticks == null)
            {
                return;
            }

            var added = 0;
            foreach (var tick in ticks)
            {
                if (added == MaxTicksPerAxis)
                {
                    return;
                }
                if (!IsFinite(tick) || Mathf.Approximately(tick, 0f) || tick < min || tick > max)
                {
                    continue;
                }
                lines.Add(new AxisPolyline(axis, new[] { start(tick), end(tick) }));
                added++;
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
