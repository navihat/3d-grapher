namespace Grapher.Core
{
    /// <summary>
    /// Phạm vi và vạch chia của ba trục Ox, Oy, Oz, theo đơn vị đồ thị.
    /// Ox, Oy nằm trên giấy và phải trùng hệ trục in trên phiếu (xem x_axis_range, y_axis_range trong exercises.json).
    /// Oz dựng vuông góc với giấy, hướng về phía camera; phần Oz âm nằm dưới giấy nên không vẽ.
    /// </summary>
    public readonly struct AxesSpec
    {
        public AxesSpec(float xMin, float xMax, float yMin, float yMax, float zMax,
            float[] xTicks, float[] yTicks, float[] zTicks)
        {
            XMin = xMin;
            XMax = xMax;
            YMin = yMin;
            YMax = yMax;
            ZMax = zMax;
            XTicks = xTicks;
            YTicks = yTicks;
            ZTicks = zTicks;
        }

        public float XMin { get; }
        public float XMax { get; }
        public float YMin { get; }
        public float YMax { get; }
        public float ZMax { get; }

        /// <summary>Vị trí các vạch chia trên từng trục; null hoặc rỗng nghĩa là không vẽ vạch.</summary>
        public float[] XTicks { get; }
        public float[] YTicks { get; }
        public float[] ZTicks { get; }
    }
}
