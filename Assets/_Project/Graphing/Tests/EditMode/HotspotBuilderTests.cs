using System.Linq;
using Grapher.Core;
using NUnit.Framework;
using UnityEngine;

namespace Grapher.Graphing.Tests
{
    // S7-28: dữ kiện hotspot (hàm số, cận, R, r) của Bài 1–3, và S7-27: hình tròn R, r theo vị trí lát cắt.
    public class HotspotBuilderTests
    {
        private const float Lift = 0.02f;

        private static CompiledFunction Compile(string expression)
        {
            Assert.IsTrue(CompiledFunction.TryCompile(expression, out var function, out var error), error);
            return function;
        }

        private static HotspotInfo Find(System.Collections.Generic.List<HotspotInfo> hotspots, HotspotKind kind)
        {
            return hotspots.Single(h => h.Kind == kind);
        }

        [Test]
        public void Build_NoFunction_ReturnsEmpty()
        {
            Assert.IsEmpty(HotspotBuilder.Build(null, null, 0f, 1f, false, 0f, Lift));
        }

        [Test]
        public void Build_Lesson1_HasCurveAndBoundsButNoRadius()
        {
            var hotspots = HotspotBuilder.Build(Compile("sin(x)"), null, 0f, 2f * Mathf.PI, false, 0f, Lift);

            CollectionAssert.AreEquivalent(
                new[] { HotspotKind.Curve, HotspotKind.LowerBound, HotspotKind.UpperBound },
                hotspots.Select(h => h.Kind));
            Assert.AreEqual("sin(x)", Find(hotspots, HotspotKind.Curve).Expression);
            Assert.AreEqual(0f, Find(hotspots, HotspotKind.LowerBound).Value);
            Assert.AreEqual(2f * Mathf.PI, Find(hotspots, HotspotKind.UpperBound).Value, 1e-5f);
        }

        [Test]
        public void Build_Lesson2_OuterRadiusOnlyAtSlice()
        {
            // R = 2x − x² tại x = 0,5 là 0,75; một đồ thị nên không có r
            var hotspots = HotspotBuilder.Build(Compile("2*x - x^2"), null, 0f, 2f, true, 0.5f, Lift);

            Assert.AreEqual(0.75f, Find(hotspots, HotspotKind.OuterRadius).Value, 1e-5f);
            Assert.IsFalse(hotspots.Any(h => h.Kind == HotspotKind.InnerRadius));
            Assert.AreEqual(2f, Find(hotspots, HotspotKind.UpperBound).Value);
        }

        [TestCase(0.25f, 0.5f, 0.0625f)]
        [TestCase(0.5f, 0.70710678f, 0.25f)]
        [TestCase(1f, 1f, 1f)]
        public void Build_Lesson3_RadiiAtSlice(float x, float expectedR, float expectedr)
        {
            var hotspots = HotspotBuilder.Build(Compile("sqrt(x)"), Compile("x^2"), 0f, 1f, true, x, Lift);

            Assert.AreEqual(expectedR, Find(hotspots, HotspotKind.OuterRadius).Value, 1e-5f);
            Assert.AreEqual(expectedr, Find(hotspots, HotspotKind.InnerRadius).Value, 1e-5f);
            Assert.AreEqual(1f, Find(hotspots, HotspotKind.UpperBound).Value);
            Assert.AreEqual("x^2", Find(hotspots, HotspotKind.LowerCurve).Expression);
        }

        [Test]
        public void Build_Lesson3_RadiusHotspotsFollowSlice()
        {
            var upper = Compile("sqrt(x)");
            var lower = Compile("x^2");

            var at25 = HotspotBuilder.Build(upper, lower, 0f, 1f, true, 0.25f, Lift);
            var at50 = HotspotBuilder.Build(upper, lower, 0f, 1f, true, 0.5f, Lift);

            Assert.AreEqual(0.25f, Find(at25, HotspotKind.OuterRadius).LocalPosition.x);
            Assert.AreEqual(0.5f, Find(at50, HotspotKind.OuterRadius).LocalPosition.x);
            // Mép trên hình tròn: Vector3(x, R, 0)
            Assert.AreEqual(0.5f, Find(at25, HotspotKind.OuterRadius).LocalPosition.y, 1e-5f);
        }

        [Test]
        public void Build_NoSlice_HasNoRadius()
        {
            var hotspots = HotspotBuilder.Build(Compile("sqrt(x)"), Compile("x^2"), 0f, 1f, false, 0.5f, Lift);

            Assert.IsFalse(hotspots.Any(h => h.Kind == HotspotKind.OuterRadius || h.Kind == HotspotKind.InnerRadius));
        }

        [Test]
        public void Build_NeverContainsResultOrSubstitutedFormula()
        {
            // Chỉ dữ kiện: biểu thức chỉ có ở hàm số, các hotspot còn lại không mang chữ nào
            var hotspots = HotspotBuilder.Build(Compile("sqrt(x)"), Compile("x^2"), 0f, 1f, true, 0.5f, Lift);

            foreach (var hotspot in hotspots.Where(h => h.Kind != HotspotKind.Curve && h.Kind != HotspotKind.LowerCurve))
            {
                Assert.IsNull(hotspot.Expression);
            }
        }

        [Test]
        public void RadiusDisc_FollowsSliceXAndRadius()
        {
            var vertices = new Vector3[CrossSectionGeometry.VertexCount(8)];
            var triangles = new int[CrossSectionGeometry.TriangleIndexCount(8)];

            CrossSectionGeometry.Fill(0.25f, 0.5f, 8, 2f * Mathf.PI, vertices, triangles);

            // Hình tròn đặc: vòng trong co về tâm, vòng ngoài bán kính R, cùng mặt phẳng x = 0,25
            Assert.AreEqual(0f, new Vector2(vertices[0].y, vertices[0].z).magnitude, 1e-5f);
            Assert.AreEqual(0.5f, new Vector2(vertices[9].y, vertices[9].z).magnitude, 1e-5f);
            Assert.IsTrue(vertices.All(v => Mathf.Approximately(v.x, 0.25f)));
        }
    }
}
