using NUnit.Framework;
using UnityEngine;

namespace Grapher.Graphing.Tests
{
    public class DiskStackGeometryTests
    {
        private const int Segments = 8;
        private const int MaximumDisks = 32;

        [Test]
        public void Fill_MidpointRadii_PlacesFourDisksAcrossInterval()
        {
            var vertices = new Vector3[DiskStackGeometry.VertexCount(MaximumDisks, Segments)];
            var triangles = new int[DiskStackGeometry.TriangleIndexCount(MaximumDisks, Segments)];
            var radii = new[] { 1f, 2f, 3f, 4f };

            DiskStackGeometry.Fill(0f, 4f, radii, 4, MaximumDisks, Segments, 2f * Mathf.PI, vertices, triangles);

            var stride = 2 * (Segments + 1) + 2;
            Assert.AreEqual(0f, vertices[0].x);
            Assert.AreEqual(1f, vertices[Segments + 1].x);
            Assert.AreEqual(1f, new Vector2(vertices[0].y, vertices[0].z).magnitude, 1e-4f);
            Assert.AreEqual(2f, vertices[2 * stride].x);
            Assert.AreEqual(3f, vertices[2 * stride + Segments + 1].x);
            Assert.AreEqual(4f, new Vector2(vertices[3 * stride].y, vertices[3 * stride].z).magnitude, 1e-4f);
        }

        [Test]
        public void Fill_UnusedDisks_HaveDegenerateTriangles()
        {
            var vertices = new Vector3[DiskStackGeometry.VertexCount(MaximumDisks, Segments)];
            var triangles = new int[DiskStackGeometry.TriangleIndexCount(MaximumDisks, Segments)];

            DiskStackGeometry.Fill(0f, 1f, new[] { 1f, 1f, 1f, 1f }, 4, MaximumDisks, Segments,
                2f * Mathf.PI, vertices, triangles);

            var firstUnusedTriangle = 4 * Segments * 12;
            for (var i = firstUnusedTriangle; i < triangles.Length; i++)
            {
                Assert.AreEqual(0, triangles[i]);
            }
        }

        [Test]
        public void CrossSection_FullCircle_HasRequestedRadiusAndDoubleSidedTriangles()
        {
            var vertices = new Vector3[CrossSectionGeometry.VertexCount(Segments)];
            var triangles = new int[CrossSectionGeometry.TriangleIndexCount(Segments)];

            CrossSectionGeometry.Fill(2f, 3f, Segments, 2f * Mathf.PI, vertices, triangles);

            // Hình tròn đặc = vành khăn có r = 0: vòng trong co về tâm, vòng ngoài bắt đầu ở Segments + 1
            Assert.AreEqual(new Vector3(2f, 0f, 0f), vertices[0]);
            Assert.AreEqual(3f, new Vector2(vertices[Segments + 2].y, vertices[Segments + 2].z).magnitude, 1e-4f);
            Assert.AreEqual(Segments * 12, triangles.Length);
            foreach (var index in triangles)
            {
                Assert.That(index, Is.InRange(0, vertices.Length - 1));
            }
        }

        // S5-06, Bài 3: lát cắt tại x = 0,25 của khối quay miền giữa √x và x² là hình vành khăn
        // R = 0,5, r = 0,0625; diện tích π(R² − r²) ≈ 0,246π, không phải π(R − r)² ≈ 0,191π.
        [Test]
        public void CrossSection_Annulus_VerticesOnTwoRingsAndAreaIsPiTimesRSquaredMinusRSquared()
        {
            const int segments = 256;
            const float outer = 0.5f;
            const float inner = 0.0625f;
            var vertices = new Vector3[CrossSectionGeometry.VertexCount(segments)];
            var triangles = new int[CrossSectionGeometry.TriangleIndexCount(segments)];

            CrossSectionGeometry.Fill(0.25f, outer, inner, segments, 2f * Mathf.PI, vertices, triangles);

            for (var j = 0; j <= segments; j++)
            {
                Assert.AreEqual(inner, new Vector2(vertices[j].y, vertices[j].z).magnitude, 1e-5f);
                Assert.AreEqual(outer, new Vector2(vertices[segments + 1 + j].y, vertices[segments + 1 + j].z).magnitude, 1e-5f);
                Assert.AreEqual(0.25f, vertices[j].x);
            }

            // Mỗi khe ghi 4 tam giác: 2 tam giác mặt -X rồi 2 tam giác mặt +X; chỉ cộng một mặt
            var area = 0f;
            for (var t = 0; t < triangles.Length; t += 12)
            {
                for (var k = 0; k < 6; k += 3)
                {
                    var a = vertices[triangles[t + k]];
                    area += Vector3.Cross(vertices[triangles[t + k + 1]] - a, vertices[triangles[t + k + 2]] - a).magnitude / 2f;
                }
            }
            Assert.AreEqual(Mathf.PI * (outer * outer - inner * inner), area, 1e-3f);
        }

        [Test]
        public void Fill_SinOnZeroToTwoPi_UsesAbsoluteMidpointRadiusPastPi()
        {
            const int diskCount = 8;
            const int segments = 12;
            var a = 0f;
            var b = 2f * Mathf.PI;
            var width = (b - a) / diskCount;
            var radii = new float[diskCount];
            for (var i = 0; i < diskCount; i++)
            {
                radii[i] = Mathf.Sin(a + (i + 0.5f) * width);
            }

            var vertices = new Vector3[DiskStackGeometry.VertexCount(diskCount, segments)];
            var triangles = new int[DiskStackGeometry.TriangleIndexCount(diskCount, segments)];
            DiskStackGeometry.Fill(a, b, radii, diskCount, diskCount, segments, 2f * Mathf.PI, vertices, triangles);

            var vertsPerDisk = 2 * (segments + 1) + 2;
            for (var i = diskCount / 2; i < diskCount; i++)
            {
                var expectedRadius = Mathf.Abs(radii[i]);
                var ringStart = i * vertsPerDisk + (segments + 1);
                var actualRadius = new Vector2(vertices[ringStart].y, vertices[ringStart].z).magnitude;
                Assert.AreEqual(expectedRadius, actualRadius, 1e-4f);
            }
        }
    }
}
