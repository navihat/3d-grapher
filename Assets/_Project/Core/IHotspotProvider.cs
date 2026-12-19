using System.Collections.Generic;
using UnityEngine;

namespace Grapher.Core
{
    public enum HotspotKind
    {
        /// <summary>Đồ thị y = f(x) (đồ thị trên khi có hai đồ thị).</summary>
        Curve,
        /// <summary>Đồ thị dưới y = g(x), chỉ có khi vẽ hai đồ thị.</summary>
        LowerCurve,
        /// <summary>Cận dưới a trên trục Ox.</summary>
        LowerBound,
        /// <summary>Cận trên b trên trục Ox.</summary>
        UpperBound,
        /// <summary>Bán kính ngoài R tại vị trí lát cắt.</summary>
        OuterRadius,
        /// <summary>Bán kính trong r tại vị trí lát cắt; chỉ có khi vẽ hai đồ thị.</summary>
        InnerRadius
    }

    /// <summary>
    /// Một dữ kiện chạm được. Chỉ chứa dữ kiện (hàm số, cận, độ dài), không có công thức thay số hay kết quả.
    /// </summary>
    public readonly struct HotspotInfo
    {
        public HotspotInfo(HotspotKind kind, Vector3 localPosition, string expression, float value)
        {
            Kind = kind;
            LocalPosition = localPosition;
            Expression = expression;
            Value = value;
        }

        public HotspotKind Kind { get; }

        /// <summary>Vị trí gắn hotspot, theo hệ tọa độ của <see cref="IHotspotProvider.Space"/> (đơn vị đồ thị).</summary>
        public Vector3 LocalPosition { get; }

        /// <summary>Biểu thức hàm số đúng như đã truyền vào Draw (chỉ có với Curve và LowerCurve), còn lại null.</summary>
        public string Expression { get; }

        /// <summary>Giá trị a, b, R hoặc r; NaN với Curve và LowerCurve.</summary>
        public float Value { get; }
    }

    /// <summary>
    /// Cung cấp vị trí và giá trị của các hotspot cho module UI. Module Graphing cài interface này,
    /// UI chỉ bắt cú chạm và hiện thông tin.
    /// </summary>
    public interface IHotspotProvider
    {
        /// <summary>Transform mà <see cref="HotspotInfo.LocalPosition"/> được tính trong đó (thường là GraphRoot).</summary>
        Transform Space { get; }

        /// <summary>
        /// Các hotspot của hình đang vẽ; rỗng nếu chưa Draw. R và r chỉ có sau khi đặt lát cắt bằng
        /// <see cref="IGraphRenderer.SetSlicePosition"/>, và r chỉ có khi lớn hơn 0 (Bài 2 chỉ có R).
        /// </summary>
        IReadOnlyList<HotspotInfo> GetHotspots();
    }
}
