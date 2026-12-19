using System.Collections.Generic;
using Grapher.Core;
using UnityEngine;

namespace Grapher.Graphing
{
    /// <summary>
    /// Tính danh sách hotspot (vị trí và giá trị) cho IHotspotProvider, không phụ thuộc MonoBehaviour để test được.
    /// Vị trí theo cùng hệ tọa độ với hình vẽ: đường cong nằm trên giấy ở Vector3(x, lift, y);
    /// R và r ở mép trên của hình tròn lát cắt, Vector3(x, R, 0) và Vector3(x, r, 0).
    /// </summary>
    public static class HotspotBuilder
    {
        public static List<HotspotInfo> Build(CompiledFunction upper, CompiledFunction lower, float a, float b,
            bool hasSlice, float sliceX, float lift)
        {
            var hotspots = new List<HotspotInfo>();
            if (upper == null)
            {
                return hotspots;
            }

            var mid = (a + b) * 0.5f;
            hotspots.Add(new HotspotInfo(HotspotKind.Curve, OnCurve(upper, mid, lift), upper.Source, float.NaN));
            if (lower != null)
            {
                hotspots.Add(new HotspotInfo(HotspotKind.LowerCurve, OnCurve(lower, mid, lift), lower.Source, float.NaN));
            }
            hotspots.Add(new HotspotInfo(HotspotKind.LowerBound, new Vector3(a, lift, 0f), null, a));
            hotspots.Add(new HotspotInfo(HotspotKind.UpperBound, new Vector3(b, lift, 0f), null, b));

            if (hasSlice)
            {
                var outer = upper.Evaluate(sliceX);
                if (IsUsable(outer))
                {
                    hotspots.Add(new HotspotInfo(HotspotKind.OuterRadius, new Vector3(sliceX, (float)outer, 0f), null,
                        (float)outer));
                }

                // Một đồ thị thì r = 0 và không có bán kính trong
                var inner = lower?.Evaluate(sliceX) ?? 0d;
                if (IsUsable(inner) && inner > 0d)
                {
                    hotspots.Add(new HotspotInfo(HotspotKind.InnerRadius, new Vector3(sliceX, (float)inner, 0f), null,
                        (float)inner));
                }
            }
            return hotspots;
        }

        private static Vector3 OnCurve(CompiledFunction function, float x, float lift)
        {
            var y = function.Evaluate(x);
            return new Vector3(x, lift, IsUsable(y) ? (float)y : 0f);
        }

        private static bool IsUsable(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
