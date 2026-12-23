using System.Reflection;
using Grapher.Core;
using NUnit.Framework;
using UnityEngine;

namespace Grapher.Graphing.Tests
{
    // S5-07: GraphRenderer gọi DomainValidator trước khi vẽ. Hàm có tiệm cận hoặc ra ngoài tập xác định
    // trên [a; b] trả lỗi tiếng Việt và không thay hàm đang vẽ.
    // Chỉ thử nhánh báo lỗi: nhánh này trả về trước khi dựng mesh, nên không cần Awake (EditMode không gọi Awake).
    public class GraphRendererTests
    {
        private GameObject _gameObject;
        private GameObject _scaleRoot;
        private GraphRenderer _renderer;
        private Material _curveMaterial;

        [SetUp]
        public void SetUp()
        {
            _gameObject = new GameObject("GraphRendererTest");
            _renderer = _gameObject.AddComponent<GraphRenderer>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
            if (_scaleRoot != null)
            {
                Object.DestroyImmediate(_scaleRoot);
            }
            if (_curveMaterial != null)
            {
                Object.DestroyImmediate(_curveMaterial);
            }
        }

        [Test]
        public void Draw_AsymptoteInsideRange_ReturnsVietnameseError()
        {
            var error = _renderer.Draw("1/x", -1f, 1f, null);

            Assert.AreEqual("Hàm số không xác định tại x = 0 thuộc đoạn [-1; 1].", error);
        }

        [Test]
        public void Draw_TanAcrossHalfPi_ReturnsVietnameseError()
        {
            // Không mẫu nào trúng π/2, nhưng vẫn phải báo lỗi thay vì vẽ gai
            var error = _renderer.Draw("tan x", 0f, 2f, null);

            Assert.AreEqual("Hàm số không liên tục gần x = 1,57 thuộc đoạn [0; 2] (có tiệm cận đứng hoặc bước nhảy).",
                error);
        }

        [Test]
        public void Draw_OutsideDomain_ReturnsVietnameseError()
        {
            var error = _renderer.Draw("sqrt(x)", -1f, 4f, null);

            Assert.AreEqual("Hàm số không xác định tại x = -1 thuộc đoạn [-1; 4].", error);
        }

        [Test]
        public void Draw_InvalidFunction_DoesNotReplaceCurrentFunction()
        {
            _renderer.Draw("1/x", -1f, 1f, null);

            Assert.AreEqual("Chưa có hàm số để vẽ.", _renderer.UpdateRange(1f, 2f));
        }

        // S5-06: hai đồ thị
        [Test]
        public void DrawTwo_CurvesCrossInsideRange_ReturnsErrorAndKeepsNoFunction()
        {
            var error = _renderer.Draw("sqrt(x)", "x²", 0f, 2f, null);

            StringAssert.StartsWith("Đồ thị dưới nằm cao hơn đồ thị trên", error);
            Assert.AreEqual("Chưa có hàm số để vẽ.", _renderer.UpdateRange(0f, 1f));
        }

        [Test]
        public void DrawTwo_LowerSyntaxError_NamesLowerCurve()
        {
            StringAssert.StartsWith("Đồ thị dưới: ", _renderer.Draw("sqrt(x)", "x +", 0f, 1f, null));
        }

        [TestCase(2f, 2f)]
        [TestCase(4f, 0f)]
        public void Draw_LowerBoundNotLessThanUpper_ReturnsError(float a, float b)
        {
            Assert.AreEqual("Cận dưới a phải nhỏ hơn cận trên b.", _renderer.Draw("sqrt(x)", a, b, null));
        }

        [TestCase(0.01f)]
        [TestCase(0.02f)]
        [TestCase(0.04f)]
        public void SetAxes_ArScale_UsesWorldWidthAndMeterSizedGeometry(float scale)
        {
            ConfigureAxes(scale);
            var axes = new AxesSpec(-1f, 2f, -1f, 2f, 1.35f,
                new[] { 1f }, new[] { 1f }, new[] { 0.5f });

            Assert.IsNull(_renderer.SetAxes(axes));

            var lines = _gameObject.transform.Find("Axes").GetComponentsInChildren<LineRenderer>();
            Assert.AreEqual(9, lines.Length);
            foreach (var line in lines)
            {
                Assert.That(line.widthMultiplier, Is.EqualTo(0.0012f).Within(0.000001f));
                Assert.That(line.widthCurve.Evaluate(0.5f), Is.EqualTo(1f).Within(0.000001f));
            }

            var unitsPerMeter = 1f / scale;
            var arrow = new Vector3[lines[1].positionCount];
            lines[1].GetPositions(arrow);
            Assert.That(Mathf.Abs(arrow[1].x - arrow[0].x), Is.EqualTo(0.006f * unitsPerMeter).Within(0.00001f));
            Assert.That(Mathf.Abs(arrow[0].z), Is.EqualTo(0.008f * unitsPerMeter).Within(0.00001f));

            var tick = new Vector3[lines[6].positionCount];
            lines[6].GetPositions(tick);
            Assert.That(Mathf.Abs(tick[0].z), Is.EqualTo(0.002f * unitsPerMeter).Within(0.00001f));
            Assert.That(Mathf.Abs(tick[1].z - tick[0].z) * scale, Is.EqualTo(0.004f).Within(0.000001f));
        }

        [Test]
        public void SetAxes_SandboxScale_KeepsAxisWidthVisible()
        {
            ConfigureAxes(1f);
            var axes = new AxesSpec(-1f, 2f, -1f, 2f, 1.35f, null, null, null);

            Assert.IsNull(_renderer.SetAxes(axes));

            var lines = _gameObject.transform.Find("Axes").GetComponentsInChildren<LineRenderer>();
            Assert.That(lines[0].widthMultiplier, Is.EqualTo(0.06f).Within(0.000001f));
        }

        // Feedback 22/12: khi xoay, zoom người dùng không biết đang nhìn trục nào, nên đầu mỗi trục có nhãn x, y, z.
        [TestCase(0.01f)]
        [TestCase(0.02f)]
        public void SetAxes_AddsXyzLabelsBeyondArrowTips(float scale)
        {
            ConfigureAxes(scale);
            var axes = new AxesSpec(-1f, 2f, -1f, 2f, 1.35f, null, null, null);

            Assert.IsNull(_renderer.SetAxes(axes));

            var labels = _gameObject.transform.Find("Axes").GetComponentsInChildren<TextMesh>();
            Assert.AreEqual(new[] { "x", "y", "z" }, System.Array.ConvertAll(labels, l => l.text));
            foreach (var label in labels)
            {
                Assert.IsTrue(label.GetComponent<MeshRenderer>().enabled, label.text);
                Assert.That(label.fontSize * label.characterSize / 10f * scale, Is.EqualTo(0.01f).Within(0.000001f));
            }

            var x = labels[0].transform.localPosition;
            var y = labels[1].transform.localPosition;
            var z = labels[2].transform.localPosition;
            Assert.Greater(x.x, axes.XMax);
            Assert.That(x.z, Is.EqualTo(0f));
            Assert.Greater(y.z, axes.YMax);
            Assert.That(y.x, Is.EqualTo(0f));
            Assert.Greater(z.y, axes.ZMax);
            Assert.That(z.x, Is.EqualTo(0f));
            Assert.That(z.z, Is.EqualTo(0f));
            Assert.AreNotEqual(labels[0].color, labels[2].color, "Nhãn z cùng màu trục Oz, khác màu Ox/Oy");
        }

        [Test]
        public void SetLayerVisible_Axes_HidesAndShowsLabels()
        {
            ConfigureAxes(0.01f);
            Assert.IsNull(_renderer.SetAxes(new AxesSpec(-1f, 2f, -1f, 2f, 1.35f, null, null, null)));
            var labels = _gameObject.transform.Find("Axes").GetComponentsInChildren<TextMesh>(true);

            _renderer.SetLayerVisible(GraphLayer.Axes, false);
            foreach (var label in labels)
            {
                Assert.IsFalse(label.GetComponent<MeshRenderer>().enabled, label.text);
            }

            _renderer.SetLayerVisible(GraphLayer.Axes, true);
            foreach (var label in labels)
            {
                Assert.IsTrue(label.GetComponent<MeshRenderer>().enabled, label.text);
            }
        }

        [Test]
        public void AxisLabels_FaceViewerAfterModelRotation()
        {
            ConfigureAxes(0.01f);
            Assert.IsNull(_renderer.SetAxes(new AxesSpec(-1f, 2f, -1f, 2f, 1.35f, null, null, null)));
            _scaleRoot.transform.rotation = Quaternion.Euler(30f, 70f, 10f);
            var viewer = new GameObject("Viewer").transform;
            try
            {
                viewer.rotation = Quaternion.Euler(-20f, 140f, 0f);
                var face = typeof(GraphRenderer).GetMethod("FaceAxisLabels", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(face, Is.Not.Null);
                face.Invoke(_renderer, new object[] { viewer });

                foreach (var label in _gameObject.transform.Find("Axes").GetComponentsInChildren<TextMesh>())
                {
                    Assert.That(Quaternion.Angle(label.transform.rotation, viewer.rotation), Is.LessThan(0.01f), label.text);
                }
            }
            finally
            {
                Object.DestroyImmediate(viewer.gameObject);
            }
        }

        private void ConfigureAxes(float scale)
        {
            _scaleRoot = new GameObject("GraphScaleRoot");
            _scaleRoot.transform.localScale = Vector3.one * scale;
            _gameObject.transform.SetParent(_scaleRoot.transform, false);
            var curveObject = new GameObject("Curve");
            curveObject.transform.SetParent(_gameObject.transform, false);
            var curve = curveObject.AddComponent<LineRenderer>();
            var shader = Shader.Find("Sprites/Default");
            Assert.That(shader, Is.Not.Null, "Không tìm thấy shader kiểm thử cho LineRenderer.");
            _curveMaterial = new Material(shader);
            curve.sharedMaterial = _curveMaterial;
            curve.widthCurve = AnimationCurve.Constant(0f, 1f, 0.4717f);

            var curveField = typeof(GraphRenderer).GetField("_curve", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(curveField, Is.Not.Null);
            curveField.SetValue(_renderer, curve);
        }
    }
}
