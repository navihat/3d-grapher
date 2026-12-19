using System.Linq;
using Grapher.Core;
using NUnit.Framework;
using UnityEngine;

namespace Grapher.Graphing.Tests
{
    // S7-26: trục Ox, Oy trên giấy trùng hệ trục in; Oz vuông góc giấy, hướng về camera.
    // Phạm vi lấy từ x_axis_range, y_axis_range của phiếu WS-01..03 trong exercises.json.
    public class AxisGeometryTests
    {
        private const float Lift = 0.02f;
        private const float Tick = 0.04f;

        private static readonly AxesSpec Ws02 = new AxesSpec(-0.5f, 2.6f, -0.5f, 1.5f, 1.35f,
            new[] { 1f, 2f }, new[] { 1f }, new[] { 0.5f, 1f });

        private static AxisPolyline Body(System.Collections.Generic.List<AxisPolyline> lines, AxisId axis)
        {
            return lines.First(l => l.Axis == axis);
        }

        [Test]
        public void Build_OxLiesOnPaperAlongUnityX()
        {
            var ox = Body(AxisGeometry.Build(Ws02, Lift, Tick, 0.1f, 0.04f), AxisId.X).Points;

            Assert.AreEqual(new Vector3(-0.5f, Lift, 0f), ox[0]);
            Assert.AreEqual(new Vector3(2.6f, Lift, 0f), ox[1]);
        }

        [Test]
        public void Build_OyLiesOnPaperAlongUnityZ()
        {
            var oy = Body(AxisGeometry.Build(Ws02, Lift, Tick, 0.1f, 0.04f), AxisId.Y).Points;

            // Điểm (x, y) của đồ thị nằm ở Vector3(x, lift, y), nên Oy là trục Z của Unity
            Assert.AreEqual(new Vector3(0f, Lift, -0.5f), oy[0]);
            Assert.AreEqual(new Vector3(0f, Lift, 1.5f), oy[1]);
        }

        [Test]
        public void Build_OzStandsPerpendicularToPaper()
        {
            var oz = Body(AxisGeometry.Build(Ws02, Lift, Tick, 0.1f, 0.04f), AxisId.Z).Points;

            Assert.AreEqual(new Vector3(0f, Lift, 0f), oz[0]);
            Assert.AreEqual(new Vector3(0f, 1.35f, 0f), oz[1]);
        }

        [Test]
        public void Build_TicksAtGivenPositionsOnEachAxis()
        {
            var lines = AxisGeometry.Build(Ws02, Lift, Tick, 0.1f, 0.04f);

            // Mỗi trục có thân và đầu mũi tên (2 đường), còn lại là vạch chia
            Assert.AreEqual(2, lines.Count(l => l.Axis == AxisId.X && l.Points.Length == 2) - 1);
            Assert.AreEqual(2, lines.Count(l => l.Axis == AxisId.Z && l.Points.Length == 2) - 1);
            var xTicks = lines.Where(l => l.Axis == AxisId.X && l.Points.Length == 2).Skip(1)
                .Select(l => l.Points[0].x).ToArray();
            CollectionAssert.AreEqual(new[] { 1f, 2f }, xTicks);
            var tickOnOz = lines.Where(l => l.Axis == AxisId.Z && l.Points.Length == 2).Skip(1).First().Points;
            Assert.AreEqual(0.5f, tickOnOz[0].y);
            Assert.AreEqual(-Tick, tickOnOz[0].x);
            Assert.AreEqual(Tick, tickOnOz[1].x);
        }

        [Test]
        public void Build_TicksAtOriginOrOutsideAxis_AreSkipped()
        {
            var spec = new AxesSpec(-0.5f, 2.6f, -0.5f, 1.5f, 1f, new[] { 0f, 1f, 5f, -2f }, null, null);

            var lines = AxisGeometry.Build(spec, Lift, Tick, 0.1f, 0.04f);

            // 3 thân + 3 mũi tên + đúng 1 vạch (x = 1)
            Assert.AreEqual(7, lines.Count);
        }

        [Test]
        public void Build_MoreTicksThanLimit_KeepsFirstOnes()
        {
            var many = Enumerable.Range(1, 20).Select(i => i * 0.1f).ToArray();
            var spec = new AxesSpec(-0.5f, 5f, -0.5f, 1.5f, 1f, many, null, null);

            var lines = AxisGeometry.Build(spec, Lift, Tick, 0.1f, 0.04f);

            Assert.AreEqual(6 + AxisGeometry.MaxTicksPerAxis, lines.Count);
            Assert.LessOrEqual(lines.Count, AxisGeometry.MaxPolylineCount);
        }

        [Test]
        public void Validate_ThreeWorksheets_AreValid()
        {
            var ws01 = new AxesSpec(-0.6f, 7f, -1.5f, 1.6f, 1.45f, new[] { 1f }, new[] { -1f, 1f }, new[] { 1f });
            var ws03 = new AxesSpec(-0.3f, 1.35f, -0.25f, 1.25f, 1.1f, new[] { 0.25f, 0.5f, 1f }, new[] { 0.5f, 1f }, new[] { 0.5f, 1f });

            Assert.IsNull(AxisGeometry.Validate(ws01));
            Assert.IsNull(AxisGeometry.Validate(Ws02));
            Assert.IsNull(AxisGeometry.Validate(ws03));
        }

        [Test]
        public void Validate_RangeWithoutOrigin_ReturnsVietnameseError()
        {
            var spec = new AxesSpec(1f, 2f, -1f, 1f, 1f, null, null, null);

            Assert.AreEqual("Trục Ox và Oy phải chứa gốc tọa độ O.", AxisGeometry.Validate(spec));
        }

        [Test]
        public void Validate_ZeroOzLength_ReturnsVietnameseError()
        {
            var spec = new AxesSpec(-1f, 1f, -1f, 1f, 0f, null, null, null);

            Assert.AreEqual("Trục Oz phải có chiều dài dương.", AxisGeometry.Validate(spec));
        }

        [Test]
        public void Validate_NaN_ReturnsVietnameseError()
        {
            var spec = new AxesSpec(float.NaN, 1f, -1f, 1f, 1f, null, null, null);

            Assert.AreEqual("Phạm vi trục tọa độ phải là số hữu hạn.", AxisGeometry.Validate(spec));
        }
    }
}
