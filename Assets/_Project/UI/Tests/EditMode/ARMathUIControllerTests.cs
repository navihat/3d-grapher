using System.Collections.Generic;
using Grapher.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Grapher.UI.Tests
{
    public class ARMathUIControllerTests
    {
        private const string UxmlPath = "Assets/_Project/UI/Toolkit/ARMathUI.uxml";

        private GameObject _hostObject;
        private GameObject _documentObject;
        private PanelSettings _panelSettings;
        private ARMathUIController _controller;
        private VisualElement _root;
        private FakeTargetOrigin _targetOrigin;
        private FakeGraphRenderer _graphRenderer;

        [SetUp]
        public void SetUp()
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            Assert.That(tree, Is.Not.Null, $"Không tìm thấy {UxmlPath}");

            // Sự kiện UI Toolkit chỉ được gửi đi khi phần tử nằm trong một panel,
            // nên dựng UI qua UIDocument (runtime panel) thay vì CloneTree() rời.
            _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            _documentObject = new GameObject("ARMathUIDocumentTest");
            var document = _documentObject.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;
            document.visualTreeAsset = tree;
            _root = document.rootVisualElement;
            Assert.That(_root, Is.Not.Null, "UIDocument chưa tạo cây UI");
            Assert.That(_root.panel, Is.Not.Null, "Cây UI chưa được gắn vào panel");

            _hostObject = new GameObject("ARMathUIControllerTest");
            _controller = _hostObject.AddComponent<ARMathUIController>();
            _targetOrigin = new FakeTargetOrigin();
            _graphRenderer = new FakeGraphRenderer();
            _controller.SetDependencies(_targetOrigin, _graphRenderer);
            _controller.Bind(_root);
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Unbind();
            Object.DestroyImmediate(_hostObject);
            Object.DestroyImmediate(_documentObject);
            Object.DestroyImmediate(_panelSettings);
        }

        [Test]
        public void InitialState_ShowsStep1AndHidesHeaderActionButton()
        {
            Assert.That(_controller.CurrentStep, Is.EqualTo(ARMathUIStep.ScanWorksheet));
            Assert.That(_root.Q<Label>("header-title").text, Is.EqualTo("1 • Quét phiếu"));
            Assert.That(_root.Q("step-1-panel").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("step-2-panel").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("step-3-panel").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("scan-hint-pill").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("header-action-btn").ClassListContains("hidden"), Is.True);
        }

        [Test]
        public void StartScan_WhenTargetTracked_AdvancesToStep2AndDrawsCurveAndArea()
        {
            _targetOrigin.IsTracked = true;

            Submit(_root.Q<Button>("btn-start-scan"));

            Assert.That(_controller.CurrentStep, Is.EqualTo(ARMathUIStep.SelectAxis));
            Assert.That(_root.Q<Label>("header-title").text, Is.EqualTo("2 • Đồ thị & Chọn trục"));
            Assert.That(_root.Q("step-2-panel").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("scan-hint-pill").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("header-action-btn").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("header-action-icon").ClassListContains("icon-settings"), Is.True);
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
        }

        [Test]
        public void Step2_SelectOyShowsVietnameseNoticeAndBlocksContinueUntilOxSelected()
        {
            _targetOrigin.IsTracked = true;
            _controller.ShowStep2();

            Submit(_root.Q<Button>("card-oy"));

            Assert.That(_controller.SelectedAxis, Is.EqualTo(RotationAxisOption.Oy));
            Assert.That(_root.Q("card-oy").ClassListContains("axis-card--selected"), Is.True);
            Assert.That(_root.Q("card-ox").ClassListContains("axis-card--selected"), Is.False);
            Assert.That(_root.Q("feedback-banner").ClassListContains("hidden"), Is.False);

            Submit(_root.Q<Button>("btn-continue"));
            Assert.That(_controller.CurrentStep, Is.EqualTo(ARMathUIStep.SelectAxis));

            Submit(_root.Q<Button>("card-ox"));
            Submit(_root.Q<Button>("btn-continue"));

            Assert.That(_controller.SelectedAxis, Is.EqualTo(RotationAxisOption.Ox));
            Assert.That(_controller.CurrentStep, Is.EqualTo(ARMathUIStep.ExploreSolid));
        }

        [Test]
        public void Step3_TabsStepperAndSlider_UpdateLayersAndDiskCount()
        {
            _targetOrigin.IsTracked = true;
            _controller.ShowStep3();

            Assert.That(_root.Q<Label>("header-title").text, Is.EqualTo("3 • Quan sát đồ thị 3D"));
            Assert.That(_root.Q("header-action-icon").ClassListContains("icon-menu"), Is.True);
            Assert.That(_controller.ActiveViewMode, Is.EqualTo(SolidViewMode.Disks));
            Assert.That(_controller.DiskCount, Is.EqualTo(ARMathUIController.DefaultDiskCount));
            Assert.That(_root.Q<Label>("disk-count-label").text, Is.EqualTo("Số đĩa: n = 12"));
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.True);

            Submit(_root.Q<Button>("btn-plus"));
            Assert.That(_controller.DiskCount, Is.EqualTo(13));
            Assert.That(_graphRenderer.DiskCount, Is.EqualTo(13));
            Assert.That(_root.Q<Label>("disk-count-label").text, Is.EqualTo("Số đĩa: n = 13"));

            Submit(_root.Q<Button>("btn-minus"));
            Assert.That(_controller.DiskCount, Is.EqualTo(12));

            _root.Q<SliderInt>("disk-slider").value = 24;
            Assert.That(_controller.DiskCount, Is.EqualTo(24));
            Assert.That(_graphRenderer.DiskCount, Is.EqualTo(24));

            Submit(_root.Q<Button>("tab-mien"));
            Assert.That(_controller.ActiveViewMode, Is.EqualTo(SolidViewMode.Area));
            Assert.That(_root.Q("disk-controls").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("mode-hint-card").ClassListContains("hidden"), Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.False);

            Submit(_root.Q<Button>("tab-khoi"));
            Assert.That(_controller.ActiveViewMode, Is.EqualTo(SolidViewMode.Solid));
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
        }

        [Test]
        public void Step3_ChangeAxisButton_ReturnsToAxisSelection()
        {
            _controller.ShowStep3();

            Submit(_root.Q<Button>("btn-change-axis"));

            Assert.That(_controller.CurrentStep, Is.EqualTo(ARMathUIStep.SelectAxis));
            Assert.That(_root.Q("step-2-panel").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("step-3-panel").ClassListContains("hidden"), Is.True);
        }

        [Test]
        public void WorksheetPresets_DrawCorrectFunctionsAndModesForWS01WS02WS03()
        {
            _targetOrigin.IsTracked = true;

            _targetOrigin.TargetId = "WS-01";
            _controller.ResetState();
            _controller.ShowStep2();
            Assert.That(_graphRenderer.LastUpperExpression, Is.EqualTo("sin(x)"));
            Assert.That(_graphRenderer.LastLowerExpression, Is.Null);
            Assert.That(_graphRenderer.LastA, Is.EqualTo(0f));
            Assert.That(_graphRenderer.LastB, Is.EqualTo(2f * Mathf.PI).Within(1e-4f));
            Assert.That(_controller.ActiveViewMode, Is.EqualTo(SolidViewMode.Area));

            _targetOrigin.TargetId = "WS-02";
            _controller.ResetState();
            _controller.ShowStep3();
            Assert.That(_graphRenderer.LastUpperExpression, Is.EqualTo("2*x - x^2"));
            Assert.That(_graphRenderer.LastLowerExpression, Is.Null);
            Assert.That(_graphRenderer.LastA, Is.EqualTo(0f));
            Assert.That(_graphRenderer.LastB, Is.EqualTo(2f));
            Assert.That(_controller.ActiveViewMode, Is.EqualTo(SolidViewMode.Disks));
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.True);

            _targetOrigin.TargetId = "WS-03";
            _controller.ResetState();
            _controller.ShowStep3();
            Assert.That(_graphRenderer.LastUpperExpression, Is.EqualTo("sqrt(x)"));
            Assert.That(_graphRenderer.LastLowerExpression, Is.EqualTo("x^2"));
            Assert.That(_graphRenderer.LastA, Is.EqualTo(0f));
            Assert.That(_graphRenderer.LastB, Is.EqualTo(1f));
            Assert.That(_controller.ActiveViewMode, Is.EqualTo(SolidViewMode.Solid));
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.True);
        }

        [Test]
        public void TargetSwitch_WhenActiveMarkerChanges_AutomaticallyRedrawsForNewWorksheet()
        {
            _targetOrigin.IsTracked = true;
            _targetOrigin.TargetId = "WS-01";
            _controller.ShowStep3();
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
            Assert.That(_graphRenderer.LastUpperExpression, Is.EqualTo("sin(x)"));
            Assert.That(_controller.ActiveViewMode, Is.EqualTo(SolidViewMode.Area));

            _targetOrigin.TargetId = "WS-03";
            var switched = _controller.RefreshForTargetChange();

            Assert.That(switched, Is.True);
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(2));
            Assert.That(_graphRenderer.LastUpperExpression, Is.EqualTo("sqrt(x)"));
            Assert.That(_graphRenderer.LastLowerExpression, Is.EqualTo("x^2"));
            Assert.That(_controller.ActiveViewMode, Is.EqualTo(SolidViewMode.Solid));
            Assert.That(_root.Q<Label>("header-title").text, Does.Contain("WS-03"));
        }

        private static void Submit(VisualElement target)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = target;
            target.SendEvent(evt);
        }

        private sealed class FakeTargetOrigin : ITargetOrigin
        {
            public string TargetId { get; set; } = "test_target";
            public Transform OriginTransform { get; set; }
            public bool IsTracked { get; set; }
        }

        private sealed class FakeGraphRenderer : IGraphRenderer
        {
            public readonly Dictionary<GraphLayer, bool> Layers = new Dictionary<GraphLayer, bool>();
            public int DrawCallCount { get; private set; }
            public string LastUpperExpression { get; private set; }
            public string LastLowerExpression { get; private set; }
            public float LastA { get; private set; }
            public float LastB { get; private set; }
            public Transform LastParent { get; private set; }
            public int DiskCount { get; private set; } = 4;
            public float SliceX { get; private set; }
            public float SliceRadius => 1f;
            public float SliceInnerRadius => 0f;

            public string Draw(string expression, float a, float b, Transform parent)
            {
                DrawCallCount++;
                LastUpperExpression = expression;
                LastLowerExpression = null;
                LastA = a;
                LastB = b;
                LastParent = parent;
                return null;
            }

            public string Draw(string upperExpression, string lowerExpression, float a, float b, Transform parent)
            {
                DrawCallCount++;
                LastUpperExpression = upperExpression;
                LastLowerExpression = lowerExpression;
                LastA = a;
                LastB = b;
                LastParent = parent;
                return null;
            }

            public string UpdateRange(float a, float b) => null;
            public void SetParameter(string name, float value) { }

            public string SetDiskCount(int count)
            {
                if (count < 4 || count > 32)
                {
                    return "Số đĩa phải từ 4 đến 32.";
                }
                DiskCount = count;
                return null;
            }

            public string SetSlicePosition(float x)
            {
                SliceX = x;
                return null;
            }

            public void SetLayerVisible(GraphLayer layer, bool visible)
            {
                Layers[layer] = visible;
            }

            public void Clear()
            {
                Layers.Clear();
            }
        }
    }
}
