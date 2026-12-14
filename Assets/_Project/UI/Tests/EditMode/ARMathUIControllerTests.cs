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
            AssertFlowScreen("screen-lesson-select");
            Assert.That(_root.Q<Label>("header-title").text, Is.EqualTo("1 • Quét phiếu"));
            Assert.That(_root.Q("step-1-panel").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("step-2-panel").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("step-3-panel").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("scan-hint-pill").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("header-action-btn").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q<VisualElement>(className: "mock-status-bar"), Is.Null);
            Assert.That(_root.Q<Label>("detail-q1-status").text, Is.EqualTo("Chưa trả lời"));
        }

        [Test]
        public void ScanScreen_UsesCameraViewportWithoutMockWorksheetOverlay()
        {
            Assert.That(_root.Q<VisualElement>("scan-viewport"), Is.Not.Null);
            Assert.That(_root.Q<VisualElement>(className: "worksheet-preview"), Is.Null);
        }

        [Test]
        public void FlowMenu_IsRemovedFromUI()
        {
            Assert.That(_root.Q<Button>("flow-menu-toggle"), Is.Null);
            Assert.That(_root.Q<VisualElement>("flow-menu-popover"), Is.Null);
        }

        [Test]
        public void FlowTemplate_RequiresSelectedAndTrackedWs01BeforeShowingGraph()
        {
            Submit(_root.Q<Button>("mock-start-lesson"));
            AssertFlowScreen("screen-lesson-select");
            Assert.That(_graphRenderer.DrawCallCount, Is.Zero);

            Submit(_root.Q<Button>("mock-lesson-1"));
            Assert.That(_controller.SelectedWorksheetId, Is.EqualTo("WS-01"));
            Submit(_root.Q<Button>("mock-start-lesson"));
            AssertFlowScreen("screen-predict-1");

            Submit(_root.Q<Button>("mock-q1-a"));
            Assert.That(_root.Q<Button>("mock-q1-a").ClassListContains("answer-option--selected"), Is.True);
            Submit(_root.Q<Button>("mock-q1-b"));
            Assert.That(_root.Q<Button>("mock-q1-a").ClassListContains("answer-option--selected"), Is.False);
            Assert.That(_root.Q<Button>("mock-q1-b").ClassListContains("answer-option--selected"), Is.True);
            Submit(_root.Q<Button>("mock-q1-a"));
            Submit(_root.Q<Button>("mock-next-q1"));
            AssertFlowScreen("screen-predict-2");
            Submit(_root.Q<Button>("mock-q2-d"));
            Submit(_root.Q<Button>("mock-next-q2"));
            AssertFlowScreen("screen-predict-3");
            Submit(_root.Q<Button>("mock-q3-c"));
            Submit(_root.Q<Button>("mock-finish-prediction"));
            AssertFlowScreen("screen-scan-worksheet");

            _targetOrigin.TargetId = "WS-02";
            _targetOrigin.IsTracked = true;
            Submit(_root.Q<Button>("mock-scan-continue"));
            Assert.That(_controller.IsScanning, Is.True);
            Assert.That(_graphRenderer.DrawCallCount, Is.Zero);
            AssertFlowScreen("screen-scan-worksheet");
            _controller.SendMessage("Update");
            Assert.That(_graphRenderer.DrawCallCount, Is.Zero);
            AssertFlowScreen("screen-scan-worksheet");

            _targetOrigin.TargetId = "WS-01";
            _controller.SendMessage("Update");
            AssertFlowScreen("screen-observe-graph");
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
            Assert.That(_graphRenderer.LastExpression, Is.EqualTo("sin(x)"));
            Assert.That(_graphRenderer.LastA, Is.EqualTo(0f));
            Assert.That(_graphRenderer.LastB, Is.EqualTo(6.283185f));
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
            Assert.That(_root.Q<Button>("mock-next-observe").enabledSelf, Is.False);
            Assert.That(_root.Q("flow-axis-oy").ClassListContains("axis-preview-card--disabled"), Is.True);

            var selectedFlowAxis = RotationAxisOption.Oy;
            _controller.AxisSelected += axis => selectedFlowAxis = axis;
            Submit(_root.Q<Button>("flow-axis-ox"));
            Assert.That(selectedFlowAxis, Is.EqualTo(RotationAxisOption.Ox));
            Assert.That(_root.Q("flow-axis-ox").ClassListContains("axis-preview-card--selected"), Is.True);
            Assert.That(_root.Q<Button>("mock-next-observe").enabledSelf, Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.True);

            Submit(_root.Q<Button>("mock-next-observe"));
            AssertFlowScreen("screen-observe-regions");
            Submit(_root.Q<Button>("mock-view-result"));
            AssertFlowScreen("screen-result");
            Assert.That(_root.Q<Label>("result-score").text, Is.EqualTo("1/3"));
            Assert.That(_root.Q<Label>("result-message").text, Is.EqualTo("3/3 câu đã trả lời."));
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
            Submit(_root.Q<Button>("mock-view-details"));
            AssertFlowScreen("screen-answer-details");
            Assert.That(_root.Q<Label>("detail-q1-status").text, Is.EqualTo("Chưa chính xác"));
            Assert.That(_root.Q<Label>("detail-q1-letter").text, Is.EqualTo("A"));
            StringAssert.StartsWith("Bạn chọn: Đúng,", _root.Q<Label>("detail-q1-selected").text);
            StringAssert.StartsWith("Đáp án đúng: B — Sai,", _root.Q<Label>("detail-q1-correct").text);
            Assert.That(_root.Q<VisualElement>("detail-q1-review").ClassListContains("answer-review--incorrect"), Is.True);
            Assert.That(_root.Q<Label>("detail-q2-status").text, Is.EqualTo("Chính xác!"));
            Assert.That(_root.Q<Label>("detail-q2-letter").text, Is.EqualTo("D"));
            Assert.That(_root.Q<Label>("detail-q3-status").text, Is.EqualTo("Chưa chính xác"));
            Assert.That(_root.Q<Label>("detail-q3-letter").text, Is.EqualTo("C"));
            Submit(_root.Q<Button>("mock-explore-ar"));
            AssertFlowScreen("screen-ar-explore");
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.False);

            var diskControls = _root.Q<VisualElement>("explore-disk-controls");
            var diskSlider = _root.Q<SliderInt>("explore-disk-slider");
            var diskLabel = _root.Q<Label>("explore-disk-label");

            Assert.That(diskControls.ClassListContains("hidden"), Is.True);

            Submit(_root.Q<Button>("mock-tab-whole"));
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.False);
            Assert.That(diskControls.ClassListContains("hidden"), Is.True);

            Submit(_root.Q<Button>("mock-tab-top"));
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.False);
            Assert.That(diskControls.ClassListContains("hidden"), Is.True);

            Submit(_root.Q<Button>("mock-tab-bottom"));
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.True);
            Assert.That(diskControls.ClassListContains("hidden"), Is.False);

            diskSlider.value = 18;
            Assert.That(_graphRenderer.DiskCount, Is.EqualTo(18));
            Assert.That(diskLabel.text, Is.EqualTo("Số đĩa: n = 18"));

            // Simulate marker losing tracking and regaining tracking while in Đĩa mode:
            // model must remain visible at its last pose and keep mode/n.
            _targetOrigin.IsTracked = false;
            _controller.SendMessage("Update");
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);

            _targetOrigin.IsTracked = true;
            _controller.SendMessage("Update");
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.True);
            Assert.That(_graphRenderer.DiskCount, Is.EqualTo(18));

            Submit(_root.Q<Button>("mock-tab-whole"));
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.False);
            Assert.That(diskControls.ClassListContains("hidden"), Is.True);

            Submit(_root.Q<Button>("mock-back-details"));
            AssertFlowScreen("screen-lesson-select");
        }

        [Test]
        public void StartScan_WhenTargetTracked_AdvancesToStep2AndDrawsCurveAndArea()
        {
            Submit(_root.Q<Button>("mock-lesson-1"));
            _targetOrigin.TargetId = "WS-01";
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
            Assert.That(_graphRenderer.LastExpression, Is.EqualTo("sin(x)"));
            Assert.That(_graphRenderer.LastA, Is.EqualTo(0f));
            Assert.That(_graphRenderer.LastB, Is.EqualTo(6.283185f));
        }

        [Test]
        public void StartScan_WithWrongTrackedMarker_DoesNotDrawUntilWs01IsTracked()
        {
            Submit(_root.Q<Button>("mock-lesson-1"));
            _targetOrigin.TargetId = "WS-02";
            _targetOrigin.IsTracked = true;

            Submit(_root.Q<Button>("btn-start-scan"));

            Assert.That(_controller.CurrentStep, Is.EqualTo(ARMathUIStep.ScanWorksheet));
            Assert.That(_graphRenderer.DrawCallCount, Is.Zero);
            Assert.That(_controller.IsScanning, Is.True);

            _targetOrigin.TargetId = "WS-01";
            _controller.SendMessage("Update");

            Assert.That(_controller.CurrentStep, Is.EqualTo(ARMathUIStep.SelectAxis));
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
        }

        [Test]
        public void Step2_SelectOyShowsVietnameseNoticeAndBlocksContinueUntilOxSelected()
        {
            SelectAndScanWorksheet();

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
            SelectAndScanWorksheet();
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
            SelectAndScanWorksheet();
            _controller.ShowStep3();

            Submit(_root.Q<Button>("btn-change-axis"));

            Assert.That(_controller.CurrentStep, Is.EqualTo(ARMathUIStep.SelectAxis));
            Assert.That(_root.Q("step-2-panel").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("step-3-panel").ClassListContains("hidden"), Is.True);
        }

        private static void Submit(VisualElement target)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = target;
            target.SendEvent(evt);
        }

        private void SelectAndScanWorksheet()
        {
            Submit(_root.Q<Button>("mock-lesson-1"));
            _targetOrigin.TargetId = "WS-01";
            _targetOrigin.IsTracked = true;
            Submit(_root.Q<Button>("btn-start-scan"));
        }

        private void AssertFlowScreen(string expectedScreenName)
        {
            var screenNames = new[]
            {
                "screen-lesson-select",
                "screen-predict-1",
                "screen-predict-2",
                "screen-predict-3",
                "screen-scan-worksheet",
                "screen-observe-graph",
                "screen-observe-regions",
                "screen-result",
                "screen-answer-details",
                "screen-ar-explore"
            };

            foreach (var screenName in screenNames)
            {
                Assert.That(
                    _root.Q<VisualElement>(screenName).ClassListContains("hidden"),
                    Is.EqualTo(screenName != expectedScreenName),
                    $"Màn hình {screenName} có trạng thái hiển thị không đúng.");
            }
        }

        private sealed class FakeTargetOrigin : ITargetOrigin
        {
            public string TargetId { get; set; } = "test_target";
            public Transform OriginTransform => null;
            public bool IsTracked { get; set; }
        }

        private sealed class FakeGraphRenderer : IGraphRenderer
        {
            public readonly Dictionary<GraphLayer, bool> Layers = new Dictionary<GraphLayer, bool>();
            public int DrawCallCount { get; private set; }
            public string LastExpression { get; private set; }
            public float LastA { get; private set; }
            public float LastB { get; private set; }
            public int DiskCount { get; private set; } = 4;
            public float SliceX { get; private set; }
            public float SliceRadius => 1f;
            public float SliceInnerRadius => 0f;

            public string Draw(string expression, float a, float b, Transform parent)
            {
                DrawCallCount++;
                LastExpression = expression;
                LastA = a;
                LastB = b;
                return null;
            }

            public string Draw(string upperExpression, string lowerExpression, float a, float b, Transform parent)
            {
                DrawCallCount++;
                LastExpression = upperExpression;
                LastA = a;
                LastB = b;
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
