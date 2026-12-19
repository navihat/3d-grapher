using UnityEngine;

namespace Grapher.Core
{
    /// <summary>
    /// Vẽ đồ thị y = f(x), miền tô và khối tròn xoay quanh Ox.
    /// Module Exercises gọi qua interface này, không phụ thuộc trực tiếp vào Graphing.
    /// </summary>
    public interface IGraphRenderer
    {
        /// <summary>
        /// Vẽ y = f(x) trên [a, b], làm con của parent (thường là GraphRoot).
        /// Trả về null nếu thành công, hoặc thông báo lỗi tiếng Việt để hiện cho học sinh.
        /// </summary>
        string Draw(string expression, float a, float b, Transform parent);

        /// <summary>
        /// Vẽ miền giữa đồ thị trên y = upper(x) và đồ thị dưới y = lower(x) trên [a, b], và khối có lõi rỗng
        /// khi quay miền đó quanh Ox (mặt cắt hình vành khăn). Cần 0 ≤ lower(x) ≤ upper(x) trên [a, b].
        /// lower rỗng thì giống Draw(upper, a, b, parent). Chồng đĩa chưa hỗ trợ khi có đồ thị dưới.
        /// Trả về null nếu thành công, hoặc thông báo lỗi tiếng Việt.
        /// </summary>
        string Draw(string upperExpression, string lowerExpression, float a, float b, Transform parent);

        /// <summary>
        /// Đổi cận [a, b] của đồ thị đang vẽ, chỉ cập nhật đỉnh, không tạo mesh mới.
        /// Trả về null nếu thành công, hoặc thông báo lỗi tiếng Việt.
        /// </summary>
        string UpdateRange(float a, float b);

        /// <summary>
        /// Đổi giá trị một hệ số trong biểu thức, ví dụ "k" trong "k*sqrt(x)".
        /// </summary>
        void SetParameter(string name, float value);

        /// <summary>
        /// Hiện chồng đĩa mỏng dùng quy tắc trung điểm để xấp xỉ khối tròn xoay.
        /// count phải nằm trong khoảng 4 đến 32.
        /// </summary>
        string SetDiskCount(int count);

        /// <summary>
        /// Di chuyển lát cắt vuông góc Ox. Giá trị bán kính sau lần gọi thành công
        /// có thể lấy qua SliceRadius (bán kính ngoài R) và SliceInnerRadius (bán kính trong r, bằng 0 khi chỉ có một đồ thị).
        /// </summary>
        string SetSlicePosition(float x);

        /// <summary>
        /// Vẽ trục Ox, Oy (trên giấy) và Oz (vuông góc giấy, hướng về camera) theo phạm vi của phiếu.
        /// Trả về null nếu thành công, hoặc thông báo lỗi tiếng Việt. Gọi lại để đổi sang phiếu khác.
        /// </summary>
        string SetAxes(AxesSpec axes);

        int DiskCount { get; }
        float SliceX { get; }
        float SliceRadius { get; }
        float SliceInnerRadius { get; }

        /// <summary>
        /// Bật/tắt từng lớp hình.
        /// </summary>
        void SetLayerVisible(GraphLayer layer, bool visible);

        /// <summary>
        /// Xoá toàn bộ hình đã vẽ.
        /// </summary>
        void Clear();
    }

    public enum GraphLayer
    {
        Curve,
        Area,
        Solid,
        DiskStack,
        CrossSection,
        /// <summary>Trục Ox, Oy, Oz.</summary>
        Axes,
        /// <summary>Hình tròn đặc, mờ bán kính R và r tại vị trí lát cắt.</summary>
        Radii
    }
}
