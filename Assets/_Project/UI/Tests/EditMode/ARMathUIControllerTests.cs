using System.Collections.Generic;
using System.Reflection;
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
        private static readonly string[] CompletionPrefsKeys =
        {
            "Grapher.UI.LessonCompleted.WS-01",
            "Grapher.UI.LessonCompleted.WS-02",
            "Grapher.UI.LessonCompleted.WS-03"
        };

        private bool[] _hadSavedCompletionPrefs;
        private int[] _savedCompletionPrefs;
        private GameObject _hostObject;
        private GameObject _documentObject;
        private GameObject _defaultOriginObject;
        private PanelSettings _panelSettings;
        private ARMathUIController _controller;
        private VisualElement _root;
        private FakeTargetOrigin _targetOrigin;
        private FakeGraphRenderer _graphRenderer;

        [SetUp]
        public void SetUp()
        {
            _hadSavedCompletionPrefs = new bool[CompletionPrefsKeys.Length];
            _savedCompletionPrefs = new int[CompletionPrefsKeys.Length];
            for (var i = 0; i < CompletionPrefsKeys.Length; i++)
            {
                var key = CompletionPrefsKeys[i];
                _hadSavedCompletionPrefs[i] = PlayerPrefs.HasKey(key);
                _savedCompletionPrefs[i] = PlayerPrefs.GetInt(key, 0);
                PlayerPrefs.DeleteKey(key);
            }

            PlayerPrefs.Save();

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
            _defaultOriginObject = new GameObject("DefaultWorksheetOrigin");
            _controller = _hostObject.AddComponent<ARMathUIController>();
            _targetOrigin = new FakeTargetOrigin(_defaultOriginObject.transform);
            _graphRenderer = new FakeGraphRenderer();
            _controller.SetDependencies(_targetOrigin, _graphRenderer);
            _controller.Bind(_root);
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Unbind();
            Object.DestroyImmediate(_defaultOriginObject);
            Object.DestroyImmediate(_hostObject);
            Object.DestroyImmediate(_documentObject);
            Object.DestroyImmediate(_panelSettings);

            if (_hadSavedCompletionPrefs != null)
            {
                for (var i = 0; i < CompletionPrefsKeys.Length; i++)
                {
                    var key = CompletionPrefsKeys[i];
                    if (_hadSavedCompletionPrefs[i])
                    {
                        PlayerPrefs.SetInt(key, _savedCompletionPrefs[i]);
                    }
                    else
                    {
                        PlayerPrefs.DeleteKey(key);
                    }
                }

                PlayerPrefs.Save();
            }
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
            Assert.That(_root.Q<VisualElement>(className: "scan-viewport"), Is.Not.Null);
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
            _controller.SyncTrackingState();
            Assert.That(_graphRenderer.DrawCallCount, Is.Zero);
            AssertFlowScreen("screen-scan-worksheet");

            _targetOrigin.TargetId = "WS-01";
            _controller.SyncTrackingState();
            AssertFlowScreen("screen-observe-graph");
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
            Assert.That(_graphRenderer.LastExpression, Is.EqualTo("sin(x)"));
            Assert.That(_graphRenderer.LastA, Is.EqualTo(0f));
            Assert.That(_graphRenderer.LastB, Is.EqualTo(6.283185f));
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
            Assert.That(_root.Q<Button>("mock-next-observe").enabledSelf, Is.False);
            Assert.That(_root.Q("flow-axis-oy"), Is.Null);
            Assert.That(_root.Q("card-oy"), Is.Null);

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

            var diskCallsBeforeLoss = _graphRenderer.SetDiskCountCallCount;
            _targetOrigin.IsTracked = false;
            _controller.SyncTrackingState();
            Assert.That(_controller.IsGraphVisible, Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Axes], Is.False);

            _targetOrigin.IsTracked = true;
            _controller.SyncTrackingState();
            Assert.That(_controller.IsGraphVisible, Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Axes], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.True);
            Assert.That(_graphRenderer.DiskCount, Is.EqualTo(18));
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
            Assert.That(_graphRenderer.SetDiskCountCallCount, Is.EqualTo(diskCallsBeforeLoss));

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
            _controller.SyncTrackingState();

            Assert.That(_controller.CurrentStep, Is.EqualTo(ARMathUIStep.SelectAxis));
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
        }

        [Test]
        public void Step2_ShowsOnlyOxCard_WithoutOyOrUnsupportedNotice()
        {
            SelectAndScanWorksheet();

            Assert.That(_root.Q("card-oy"), Is.Null);
            Assert.That(_root.Q("flow-axis-oy"), Is.Null);
            Assert.That(_root.Q("card-ox").ClassListContains("axis-card--selected"), Is.True);
            Assert.That(_root.Q("feedback-banner").ClassListContains("hidden"), Is.True);

            Submit(_root.Q<Button>("card-ox"));
            Assert.That(_controller.SelectedAxis, Is.EqualTo(RotationAxisOption.Ox));
            Assert.That(_root.Q("feedback-banner").ClassListContains("hidden"), Is.True);

            Submit(_root.Q<Button>("btn-continue"));
            Assert.That(_controller.SelectedAxis, Is.EqualTo(RotationAxisOption.Ox));
            Assert.That(_controller.CurrentStep, Is.EqualTo(ARMathUIStep.ExploreSolid));
        }

        [Test]
        public void SelectLesson2_SetsWs02StateAndUpdatesPredictionContent()
        {
            Submit(_root.Q<Button>("mock-lesson-2"));

            Assert.That(_controller.SelectedWorksheetId, Is.EqualTo("WS-02"));
            var predict1 = _root.Q("screen-predict-1");
            Assert.That(predict1.Q<Label>(className: "mock-header-title").text, Is.EqualTo("WS-02 · Dự đoán"));
            Assert.That(predict1.Q<Label>(className: "question-text").text, Does.Contain("y = 2x-x²"));
            Assert.That(predict1.Q<Label>(className: "formula-text").text, Is.EqualTo("y = 2x-x²"));
            Assert.That(predict1.Q<Label>(className: "formula-caption").text, Is.EqualTo("x ∈ [0,2]"));
            Assert.That(_root.Q<Button>("mock-q1-d").ClassListContains("hidden"), Is.False);
        }

        [Test]
        public void SelectLesson2_WhenWs01Tracked_BlocksDraw_ThenWs02Tracked_DrawsGraph()
        {
            Submit(_root.Q<Button>("mock-lesson-2"));
            Submit(_root.Q<Button>("mock-start-lesson"));
            Submit(_root.Q<Button>("mock-q1-a"));
            Submit(_root.Q<Button>("mock-next-q1"));
            Submit(_root.Q<Button>("mock-q2-a"));
            Submit(_root.Q<Button>("mock-next-q2"));
            Submit(_root.Q<Button>("mock-q3-a"));
            Submit(_root.Q<Button>("mock-finish-prediction"));

            _targetOrigin.TargetId = "WS-01";
            _targetOrigin.IsTracked = true;
            Submit(_root.Q<Button>("mock-scan-continue"));
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(0));

            _targetOrigin.TargetId = "WS-02";
            _targetOrigin.IsTracked = true;
            Submit(_root.Q<Button>("mock-scan-continue"));
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
        }

        [Test]
        public void SelectLesson1_Answers1B_2D_3A_RecordsAllCorrect_And1AIsIncorrect()
        {
            Submit(_root.Q<Button>("mock-lesson-1"));
            Assert.That(_root.Q("screen-predict-1").Q<Label>(className: "question-text").text,
                Is.EqualTo("Bạn học sinh tính ∫₀²π sin x dx = [−cos x]₀²π = 0 rồi kết luận diện tích S = 0. Nhận xét nào đúng?"));

            Submit(_root.Q<Button>("mock-start-lesson"));
            Submit(_root.Q<Button>("mock-q1-a"));
            Submit(_root.Q<Button>("mock-next-q1"));
            Submit(_root.Q<Button>("mock-q2-d"));
            Submit(_root.Q<Button>("mock-next-q2"));
            Submit(_root.Q<Button>("mock-q3-a"));
            Submit(_root.Q<Button>("mock-finish-prediction"));

            _targetOrigin.TargetId = "WS-01";
            _targetOrigin.IsTracked = true;
            Submit(_root.Q<Button>("mock-scan-continue"));
            Submit(_root.Q<Button>("flow-axis-ox"));
            Submit(_root.Q<Button>("mock-next-observe"));
            Submit(_root.Q<Button>("mock-view-result"));

            var resultScreen = _root.Q("screen-result");
            Assert.That(resultScreen.Q<Label>("result-score").text, Is.EqualTo("2/3"));

            Submit(_root.Q<Button>("mock-view-details"));
            Assert.That(_root.Q<Label>("detail-q1-status").text, Is.EqualTo("Chưa chính xác"));
            Assert.That(_root.Q<Label>("detail-q1-correct").text, Does.Contain("B — Sai, vì diện tích S > 0."));

            // Now select B for Q1 -> 3/3
            Submit(_root.Q<Button>("mock-lesson-1"));
            Submit(_root.Q<Button>("mock-start-lesson"));
            Submit(_root.Q<Button>("mock-q1-b"));
            Submit(_root.Q<Button>("mock-next-q1"));
            Submit(_root.Q<Button>("mock-q2-d"));
            Submit(_root.Q<Button>("mock-next-q2"));
            Submit(_root.Q<Button>("mock-q3-a"));
            Submit(_root.Q<Button>("mock-finish-prediction"));
            Submit(_root.Q<Button>("mock-scan-continue"));
            Submit(_root.Q<Button>("flow-axis-ox"));
            Submit(_root.Q<Button>("mock-next-observe"));
            Submit(_root.Q<Button>("mock-view-result"));
            Assert.That(resultScreen.Q<Label>("result-score").text, Is.EqualTo("3/3"));
        }

        [Test]
        public void IntegralCards_AndDetailsMemoryCardWithoutFormula_MatchLessonSelection()
        {
            var detailsScreen = _root.Q("screen-answer-details");
            var explanationCard = detailsScreen.Q(className: "explanation-card");
            Assert.That(explanationCard, Is.Not.Null);
            Assert.That(explanationCard.Q(className: "explanation-formula"), Is.Null);
            Assert.That(explanationCard.Q<Label>(className: "detail-eyebrow").text, Is.EqualTo("GHI NHỚ"));
            Assert.That(explanationCard.Q<Label>(className: "explanation-copy").text, Is.Not.Empty);

            Submit(_root.Q<Button>("mock-lesson-1"));
            Assert.That(_root.Q("ws01-q3-integral-card").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("ws03-q2-integral-card").ClassListContains("hidden"), Is.True);

            Submit(_root.Q<Button>("mock-lesson-2"));
            Assert.That(_root.Q("ws01-q3-integral-card").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("ws03-q2-integral-card").ClassListContains("hidden"), Is.True);

            Submit(_root.Q<Button>("mock-lesson-3"));
            Assert.That(_root.Q("ws01-q3-integral-card").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("ws03-q2-integral-card").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("ws03-q2-integral-formula").Q<Label>(className: "integral-expr").text, Is.EqualTo("V = π"));
        }

        [Test]
        public void FlowBackButtons_NavigateToPreviousScreen_PreserveSelections_AndStopScanning()
        {
            Assert.That(_root.Q("screen-lesson-select").Q<Button>(className: "mock-back-button"), Is.Null);

            Submit(_root.Q<Button>("mock-lesson-1"));
            Submit(_root.Q<Button>("mock-start-lesson"));
            Assert.That(_root.Q("screen-predict-1").ClassListContains("hidden"), Is.False);

            Submit(_root.Q<Button>("mock-q1-a"));
            Submit(_root.Q<Button>("mock-next-q1"));
            Assert.That(_root.Q("screen-predict-2").ClassListContains("hidden"), Is.False);

            Submit(_root.Q<Button>("mock-back-predict-2"));
            Assert.That(_root.Q("screen-predict-1").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q<Button>("mock-q1-a").ClassListContains("answer-option--selected"), Is.True);
            Assert.That(_controller.SelectedWorksheetId, Is.EqualTo("WS-01"));

            Submit(_root.Q<Button>("mock-back-predict-1"));
            Assert.That(_root.Q("screen-lesson-select").ClassListContains("hidden"), Is.False);

            Submit(_root.Q<Button>("mock-start-lesson"));
            Submit(_root.Q<Button>("mock-q1-a"));
            Submit(_root.Q<Button>("mock-next-q1"));
            Submit(_root.Q<Button>("mock-q2-a"));
            Submit(_root.Q<Button>("mock-next-q2"));
            Submit(_root.Q<Button>("mock-back-predict-3"));
            Assert.That(_root.Q("screen-predict-2").ClassListContains("hidden"), Is.False);

            Submit(_root.Q<Button>("mock-next-q2"));
            Submit(_root.Q<Button>("mock-q3-a"));
            Submit(_root.Q<Button>("mock-finish-prediction"));
            Assert.That(_root.Q("screen-scan-worksheet").ClassListContains("hidden"), Is.False);

            Submit(_root.Q<Button>("mock-scan-continue"));
            Assert.That(_controller.IsScanning, Is.True);
            Submit(_root.Q<Button>("mock-back-scan"));
            Assert.That(_root.Q("screen-predict-3").ClassListContains("hidden"), Is.False);
            Assert.That(_controller.IsScanning, Is.False);
        }

        [Test]
        public void SelectLesson3_SetsWs03State_AndRecordsAnswers1B_2C_3B()
        {
            Submit(_root.Q<Button>("mock-lesson-3"));

            Assert.That(_controller.SelectedWorksheetId, Is.EqualTo("WS-03"));
            var predict1 = _root.Q("screen-predict-1");
            Assert.That(predict1.Q<Label>(className: "mock-header-title").text, Is.EqualTo("WS-03 · Dự đoán"));
            Assert.That(predict1.Q<Label>(className: "question-text").text, Does.Contain("y = √x và y = x²"));

            Submit(_root.Q<Button>("mock-start-lesson"));
            Submit(_root.Q<Button>("mock-q1-b"));
            Submit(_root.Q<Button>("mock-next-q1"));
            Submit(_root.Q<Button>("mock-q2-c"));
            Submit(_root.Q<Button>("mock-next-q2"));
            Submit(_root.Q<Button>("mock-q3-b"));
            Submit(_root.Q<Button>("mock-finish-prediction"));

            _targetOrigin.TargetId = "WS-03";
            _targetOrigin.IsTracked = true;
            Submit(_root.Q<Button>("mock-scan-continue"));
            Submit(_root.Q<Button>("flow-axis-ox"));
            Submit(_root.Q<Button>("mock-next-observe"));
            Submit(_root.Q<Button>("mock-view-result"));

            var resultScreen = _root.Q("screen-result");
            Assert.That(resultScreen.Q<Label>("result-score").text, Is.EqualTo("3/3"));
        }

        [Test]
        public void SelectLesson3_WhenWrongMarkerTracked_BlocksDraw_ThenWs03Tracked_DrawsGraph()
        {
            Submit(_root.Q<Button>("mock-lesson-3"));
            Submit(_root.Q<Button>("mock-start-lesson"));
            Submit(_root.Q<Button>("mock-q1-a"));
            Submit(_root.Q<Button>("mock-next-q1"));
            Submit(_root.Q<Button>("mock-q2-a"));
            Submit(_root.Q<Button>("mock-next-q2"));
            Submit(_root.Q<Button>("mock-q3-a"));
            Submit(_root.Q<Button>("mock-finish-prediction"));

            _targetOrigin.TargetId = "WS-02";
            _targetOrigin.IsTracked = true;
            Submit(_root.Q<Button>("mock-scan-continue"));
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(0));

            _targetOrigin.TargetId = "WS-03";
            _targetOrigin.IsTracked = true;
            Submit(_root.Q<Button>("mock-scan-continue"));
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
        }

        [Test]
        public void AllLessons_PreserveMathSymbolsInUI()
        {
            Submit(_root.Q<Button>("mock-lesson-1"));
            Assert.That(_root.Q("ws01-integral-formula").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("ws01-sin-plot").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("ws02-parabola-plot").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("ws03-two-curves-plot").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("screen-predict-1").Q<Label>(className: "question-text").text, Does.Contain("∫₀²π"));
            Assert.That(_root.Q("screen-predict-2").Q<Label>(className: "question-text").text, Does.Contain("S₁"));
            Assert.That(_root.Q("screen-predict-3").Q<Label>(className: "question-text").text, Does.Contain("≠"));

            Submit(_root.Q<Button>("mock-lesson-2"));
            Assert.That(_root.Q("ws01-integral-formula").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("ws01-sin-plot").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("ws02-parabola-plot").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("ws03-two-curves-plot").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("screen-predict-1").Q<Label>(className: "question-text").text, Does.Contain("x²"));
            Assert.That(_root.Q("screen-observe-graph").Q<Label>(className: "equation-domain").text, Does.Contain("∈"));
            Assert.That(_root.Q("mock-q2-b").Q<Label>(className: "answer-text").text, Does.Contain("π(2x-x²)²"));

            Submit(_root.Q<Button>("mock-lesson-3"));
            Assert.That(_root.Q("ws01-integral-formula").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("ws01-sin-plot").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("ws02-parabola-plot").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("ws03-two-curves-plot").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("screen-predict-2").Q<Label>(className: "graph-caption").text, Does.Not.Contain("π"));
            Assert.That(_root.Q("screen-predict-1").Q<Label>(className: "question-text").text, Does.Contain("√x"));
            Assert.That(_root.Q("screen-predict-3").Q<Label>(className: "question-text").text, Does.Contain("∈"));
            Assert.That(_root.Q("screen-predict-2").Q<Label>(className: "question-text").text, Does.Contain("∫₀¹"));
            Assert.That(_root.Q("ws03-q2-integral-card").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q("mock-q3-b").Q<Label>(className: "answer-text").text, Does.Contain("R = √x, r = x²"));
        }

        [Test]
        public void Ws01IntegralFormula_RendersEvaluationLimitsBesideAntiderivative()
        {
            Submit(_root.Q<Button>("mock-lesson-1"));

            var evaluation = _root.Q("ws01-integral-formula").Q(className: "integral-evaluation");
            Assert.That(evaluation, Is.Not.Null);
            Assert.That(evaluation.Q<Label>(className: "integral-expr").text, Is.EqualTo("[−cos x]"));
            Assert.That(evaluation.Q<Label>(className: "integral-limit-top").text, Is.EqualTo("2π"));
            Assert.That(evaluation.Q<Label>(className: "integral-limit-bottom").text, Is.EqualTo("0"));
        }

        [Test]
        public void Lessons2And3_UpdateScanAndAllScreensWithoutWs01Leftovers()
        {
            Submit(_root.Q<Button>("mock-lesson-2"));
            var scanScreen = _root.Q("screen-scan-worksheet");
            Assert.That(scanScreen.Q<Label>(className: "header-counter").text, Is.EqualTo("WS-02"));
            Assert.That(scanScreen.Q<Label>(className: "scan-hint-label").text, Does.Contain("WS-02"));
            Assert.That(_root.Q<Label>("scan-status-text").text, Does.Contain("WS-02"));
            var graphScreen = _root.Q("screen-observe-graph");
            Assert.That(graphScreen.Q<Label>(className: "equation-main").text, Is.EqualTo("y = 2x-x²"));
            Assert.That(graphScreen.Q<Label>(className: "equation-domain").text, Is.EqualTo("x ∈ [0,2]"));
            Assert.That(graphScreen.Q<Label>(className: "observe-hint-copy").text,
                Is.EqualTo("Đồ thị là parabol úp ngược trên [0,2], quay quanh trục Ox tạo khối tròn xoay."));
            Assert.That(graphScreen.Q<Label>(className: "equation-domain").text, Does.Not.Contain("2π"));
            Assert.That(graphScreen.Q<Label>(className: "observe-hint-copy").text, Does.Not.Contain("sin"));
            Assert.That(graphScreen.Q<Label>(className: "observe-hint-copy").text, Does.Not.Contain("x = π"));
            Assert.That(_root.Q("screen-result").Q<Label>(className: "mock-header-title").text, Is.EqualTo("WS-02 · Kết quả"));
            Assert.That(_root.Q("screen-answer-details").Q<Label>(className: "mock-header-title").text, Is.EqualTo("WS-02 · Chi tiết"));
            Assert.That(_root.Q("screen-ar-explore").Q<Label>(className: "header-counter").text, Is.EqualTo("WS-02"));

            Submit(_root.Q<Button>("mock-lesson-3"));
            Assert.That(scanScreen.Q<Label>(className: "header-counter").text, Is.EqualTo("WS-03"));
            Assert.That(scanScreen.Q<Label>(className: "scan-hint-label").text, Does.Contain("WS-03"));
            Assert.That(_root.Q<Label>("scan-status-text").text, Does.Contain("WS-03"));
            Assert.That(graphScreen.Q<Label>(className: "equation-main").text, Is.EqualTo("y = √x và y = x²"));
            Assert.That(graphScreen.Q<Label>(className: "equation-domain").text, Is.EqualTo("x ∈ [0, 1]"));
            Assert.That(graphScreen.Q<Label>(className: "observe-hint-copy").text,
                Is.EqualTo("Đường cong trên y = √x và đường cong dưới y = x² cắt nhau tại x = 0 và x = 1."));
            Assert.That(graphScreen.Q<Label>(className: "equation-domain").text, Does.Not.Contain("2π"));
            Assert.That(graphScreen.Q<Label>(className: "observe-hint-copy").text, Does.Not.Contain("sin"));
            Assert.That(graphScreen.Q<Label>(className: "observe-hint-copy").text, Does.Not.Contain("x = π"));
            Assert.That(_root.Q("screen-result").Q<Label>(className: "mock-header-title").text, Is.EqualTo("WS-03 · Kết quả"));
            Assert.That(_root.Q("screen-answer-details").Q<Label>(className: "mock-header-title").text, Is.EqualTo("WS-03 · Chi tiết"));
            Assert.That(_root.Q("screen-ar-explore").Q<Label>(className: "header-counter").text, Is.EqualTo("WS-03"));
        }

        [Test]
        public void ObserveRegions_ShowsInteractionGuideWithout2DPlot_ForAllLessons()
        {
            var regions = _root.Q("screen-observe-regions");
            Assert.That(regions.Q(className: "compare-card"), Is.Null);
            Assert.That(regions.Q("regions-ws01-plot"), Is.Null);
            Assert.That(regions.Q("regions-ws02-plot"), Is.Null);
            Assert.That(regions.Q("regions-ws03-plot"), Is.Null);

            var guide = regions.Q("regions-interaction-guide");
            Assert.That(guide, Is.Not.Null);
            Assert.That(guide.ClassListContains("hidden"), Is.False);
            Assert.That(regions.Q<Label>("regions-guide-hotspot").text.ToLowerInvariant(), Does.Contain("hotspot"));
            Assert.That(regions.Q<Label>("regions-guide-zoom").text.ToLowerInvariant(), Does.Contain("phóng to"));
            Assert.That(regions.Q<Label>("regions-guide-zoom").text.ToLowerInvariant(), Does.Contain("thu nhỏ"));
            Assert.That(regions.Q<Label>("regions-guide-rotate").text, Is.Not.Empty);

            Submit(_root.Q<Button>("mock-lesson-1"));
            Assert.That(regions.Q<Label>(className: "ar-graph-equation").text, Is.EqualTo("y = sin x"));
            Assert.That(_root.Q("ws01-sin-plot").ClassListContains("hidden"), Is.False);

            Submit(_root.Q<Button>("mock-lesson-2"));
            Assert.That(regions.Q<Label>(className: "ar-graph-equation").text, Is.EqualTo("y = 2x-x²"));
            Assert.That(_root.Q("ws02-parabola-plot").ClassListContains("hidden"), Is.False);

            Submit(_root.Q<Button>("mock-lesson-3"));
            Assert.That(regions.Q<Label>(className: "ar-graph-equation").text, Is.EqualTo("y = √x và y = x²"));
            Assert.That(_root.Q("ws03-two-curves-plot").ClassListContains("hidden"), Is.False);
        }

        [TestCase("mock-lesson-1")]
        [TestCase("mock-lesson-2")]
        [TestCase("mock-lesson-3")]
        public void PredictionFlow_RequiresCurrentAnswerToSwitch_AndAllThreeBeforeScan(string lessonButtonName)
        {
            Submit(_root.Q<Button>(lessonButtonName));
            Submit(_root.Q<Button>("mock-start-lesson"));
            Assert.That(_root.Q("screen-predict-1").ClassListContains("hidden"), Is.False);

            // Unanswered Q1 -> blocked on next and on 1/2/3 buttons, feedback banner is actually visible (no hidden ancestor)
            var feedbackBanner = _root.Q("feedback-banner");
            Submit(_root.Q<Button>("mock-next-q1"));
            Assert.That(_root.Q("screen-predict-1").ClassListContains("hidden"), Is.False);
            Assert.That(feedbackBanner.ClassListContains("hidden"), Is.False);
            for (var parent = feedbackBanner.parent; parent != null; parent = parent.parent)
            {
                Assert.That(parent.ClassListContains("hidden"), Is.False, $"Ancestor {parent.name} must not hide feedback-banner");
            }
            Assert.That(_root.Q<Label>("feedback-text").text, Does.Contain("chọn đáp án cho câu hiện tại"));

            Submit(_root.Q<Button>("mock-p1-q2"));
            Assert.That(_root.Q("screen-predict-1").ClassListContains("hidden"), Is.False);
            Assert.That(feedbackBanner.ClassListContains("hidden"), Is.False);

            Submit(_root.Q<Button>("mock-p1-q3"));
            Assert.That(_root.Q("screen-predict-1").ClassListContains("hidden"), Is.False);
            Assert.That(feedbackBanner.ClassListContains("hidden"), Is.False);

            // Answer Q1 -> feedback clears and can navigate to Q2 via button 2
            Submit(_root.Q<Button>("mock-q1-d"));
            Assert.That(feedbackBanner.ClassListContains("hidden"), Is.True);
            Submit(_root.Q<Button>("mock-p1-q2"));
            Assert.That(_root.Q("screen-predict-2").ClassListContains("hidden"), Is.False);

            // Unanswered Q2 -> blocked on next and on button 3, but allowed to go back to Q1 via button 1
            Submit(_root.Q<Button>("mock-p2-q3"));
            Assert.That(_root.Q("screen-predict-2").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q<Label>("feedback-text").text, Does.Contain("chọn đáp án cho câu hiện tại"));

            Submit(_root.Q<Button>("mock-next-q2"));
            Assert.That(_root.Q("screen-predict-2").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q<Label>("feedback-text").text, Does.Contain("chọn đáp án cho câu hiện tại"));

            Submit(_root.Q<Button>("mock-p2-q1"));
            Assert.That(_root.Q("screen-predict-1").ClassListContains("hidden"), Is.False);
            Assert.That(feedbackBanner.ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q<Button>("mock-q1-d").ClassListContains("answer-option--selected"), Is.True);

            Submit(_root.Q<Button>("mock-p1-q2"));
            Assert.That(_root.Q("screen-predict-2").ClassListContains("hidden"), Is.False);

            // Answer Q2 -> navigate to Q3
            Submit(_root.Q<Button>("mock-q2-d"));
            Submit(_root.Q<Button>("mock-next-q2"));
            Assert.That(_root.Q("screen-predict-3").ClassListContains("hidden"), Is.False);

            // Unanswered Q3 -> blocked on finish, but allowed to jump back to Q2/Q1
            Submit(_root.Q<Button>("mock-finish-prediction"));
            Assert.That(_root.Q("screen-scan-worksheet").ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q<Label>("feedback-text").text, Does.Contain("Câu 3"));

            Submit(_root.Q<Button>("mock-p3-q2"));
            Assert.That(_root.Q("screen-predict-2").ClassListContains("hidden"), Is.False);
            Assert.That(feedbackBanner.ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q<Button>("mock-q2-d").ClassListContains("answer-option--selected"), Is.True);

            Submit(_root.Q<Button>("mock-p2-q3"));
            Assert.That(_root.Q("screen-predict-3").ClassListContains("hidden"), Is.False);

            // Answer Q3 -> jump back to Q1 via button 1, verify answer preserved, jump to Q3 and finish
            Submit(_root.Q<Button>("mock-q3-d"));
            Submit(_root.Q<Button>("mock-p3-q1"));
            Assert.That(_root.Q("screen-predict-1").ClassListContains("hidden"), Is.False);
            Assert.That(_root.Q<Button>("mock-q1-d").ClassListContains("answer-option--selected"), Is.True);

            Submit(_root.Q<Button>("mock-p1-q3"));
            Assert.That(_root.Q("screen-predict-3").ClassListContains("hidden"), Is.False);
            Submit(_root.Q<Button>("mock-finish-prediction"));
            Assert.That(_root.Q("screen-scan-worksheet").ClassListContains("hidden"), Is.False);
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

        [TestCase("mock-lesson-1", "WS-01")]
        [TestCase("mock-lesson-2", "WS-02")]
        [TestCase("mock-lesson-3", "WS-03")]
        public void ObserveRegions_AndExplore_DragRotatesArTransform_AndSmoothlyReturnsToExactBasePose(string lessonButtonName, string targetId)
        {
            var originGo = new GameObject("TestTargetOrigin");
            var rendererGo = new GameObject("TestGraphRenderer");
            try
            {
                var baseOriginRotation = Quaternion.Euler(10f, 20f, 5f);
                var baseRendererRotation = Quaternion.Euler(15f, -25f, 8f);
                originGo.transform.localRotation = baseOriginRotation;
                rendererGo.transform.localRotation = baseRendererRotation;

                var realTransformOrigin = new FakeTransformTargetOrigin(originGo.transform) { TargetId = targetId, IsTracked = true };
                var componentRenderer = rendererGo.AddComponent<FakeGraphRendererComponent>();
                _controller.SetDependencies(realTransformOrigin, componentRenderer);

                NavigateThroughScanToRegions(lessonButtonName);
                var drawCountBeforeDrag = componentRenderer.DrawCallCount;

                // Drag on screen-observe-regions AR surface
                var regionsDragSurface = _root.Q<VisualElement>("regions-ar-drag-surface");
                DispatchPointerDown(regionsDragSurface, new Vector2(100f, 100f));
                Assert.That(_controller.IsDraggingArModel, Is.True);
                Assert.That(regionsDragSurface.HasPointerCapture(PointerId.mousePointerId), Is.True);

                DispatchPointerMove(regionsDragSurface, new Vector2(180f, 140f));
                Assert.That(rendererGo.transform.localRotation, Is.Not.EqualTo(baseRendererRotation));
                Assert.That(originGo.transform.localRotation, Is.EqualTo(baseOriginRotation));
                Assert.That(componentRenderer.DrawCallCount, Is.EqualTo(drawCountBeforeDrag));

                DispatchPointerUp(regionsDragSurface, new Vector2(180f, 140f));
                Assert.That(_controller.IsDraggingArModel, Is.False);
                Assert.That(regionsDragSurface.HasPointerCapture(PointerId.mousePointerId), Is.False);
                Assert.That(_controller.IsReturningArModel, Is.True);

                _controller.StepDragReturn(0.1f);
                Assert.That(_controller.IsReturningArModel, Is.True);
                Assert.That(Mathf.Abs(_controller.DragYawDegrees), Is.GreaterThan(0.01f));

                _controller.StepDragReturn(0.5f);
                Assert.That(_controller.IsReturningArModel, Is.False);
                Assert.That(_controller.DragYawDegrees, Is.EqualTo(0f));
                Assert.That(_controller.DragPitchDegrees, Is.EqualTo(0f));
                Assert.That(Quaternion.Angle(rendererGo.transform.localRotation, baseRendererRotation), Is.LessThan(0.001f));

                // Proceed to screen-ar-explore and test across Miền, Khối, Đĩa
                Submit(_root.Q<Button>("mock-view-result"));
                Submit(_root.Q<Button>("mock-view-details"));
                Submit(_root.Q<Button>("mock-explore-ar"));
                AssertFlowScreen("screen-ar-explore");

                var exploreDragSurface = _root.Q<VisualElement>("explore-ar-drag-surface");
                string[] tabNames = targetId == "WS-03"
                    ? new[] { "mock-tab-whole", "mock-tab-top" }
                    : new[] { "mock-tab-whole", "mock-tab-top", "mock-tab-bottom" };
                foreach (var tabName in tabNames)
                {
                    Submit(_root.Q<Button>(tabName));
                    DispatchPointerDown(exploreDragSurface, new Vector2(150f, 150f));
                    DispatchPointerMove(exploreDragSurface, new Vector2(210f, 120f));
                    Assert.That(rendererGo.transform.localRotation, Is.Not.EqualTo(baseRendererRotation));
                    Assert.That(originGo.transform.localRotation, Is.EqualTo(baseOriginRotation));
                    DispatchPointerUp(exploreDragSurface, new Vector2(210f, 120f));
                    _controller.StepDragReturn(0.5f);
                    Assert.That(Quaternion.Angle(rendererGo.transform.localRotation, baseRendererRotation), Is.LessThan(0.001f));
                }
            }
            finally
            {
                Object.DestroyImmediate(originGo);
                Object.DestroyImmediate(rendererGo);
            }
        }

        [Test]
        public void ExploreDrag_DoesNotTriggerTabsSliderOrNavigationButtons()
        {
            _targetOrigin.TargetId = "WS-02";
            _targetOrigin.IsTracked = true;
            NavigateThroughScanToRegions("mock-lesson-2");
            Submit(_root.Q<Button>("mock-view-result"));
            Submit(_root.Q<Button>("mock-view-details"));
            Submit(_root.Q<Button>("mock-explore-ar"));
            AssertFlowScreen("screen-ar-explore");

            var modeBeforeDrag = _controller.ActiveViewMode;
            var diskCountBeforeDrag = _controller.DiskCount;

            var exploreDragSurface = _root.Q<VisualElement>("explore-ar-drag-surface");
            DispatchPointerDown(exploreDragSurface, new Vector2(100f, 100f));
            DispatchPointerMove(exploreDragSurface, new Vector2(190f, 80f));
            DispatchPointerUp(exploreDragSurface, new Vector2(190f, 80f));

            AssertFlowScreen("screen-ar-explore");
            Assert.That(_controller.ActiveViewMode, Is.EqualTo(modeBeforeDrag));
            Assert.That(_controller.DiskCount, Is.EqualTo(diskCountBeforeDrag));

            // Tabs and slider still work after dragging
            Submit(_root.Q<Button>("mock-tab-bottom"));
            Assert.That(_controller.ActiveViewMode, Is.EqualTo(SolidViewMode.Disks));
            var slider = _root.Q<SliderInt>("explore-disk-slider");
            slider.value = 18;
            Assert.That(_controller.DiskCount, Is.EqualTo(18));
        }

        [Test]
        public void ExploreTap_OnProjectedHotspot_ShowsItsInformation()
        {
            _targetOrigin.TargetId = "WS-01";
            _targetOrigin.IsTracked = true;
            NavigateThroughScanToRegions("mock-lesson-1");
            Submit(_root.Q<Button>("mock-view-result"));
            Submit(_root.Q<Button>("mock-view-details"));
            Submit(_root.Q<Button>("mock-explore-ar"));

            var spaceObject = new GameObject("HotspotSpace");
            var cameraObject = new GameObject("HotspotCamera");
            var previousMainCameras = new List<(Camera camera, bool wasEnabled)>();
            try
            {
                foreach (var existingCamera in Object.FindObjectsByType<Camera>())
                {
                    if (existingCamera.CompareTag("MainCamera"))
                    {
                        previousMainCameras.Add((existingCamera, existingCamera.enabled));
                        existingCamera.enabled = false;
                    }
                }

                var camera = cameraObject.AddComponent<Camera>();
                cameraObject.tag = "MainCamera";
                cameraObject.transform.position = new Vector3(Mathf.PI, 0f, -10f);
                _graphRenderer.Space = spaceObject.transform;
                var hotspot = new HotspotInfo(HotspotKind.Curve,
                    new Vector3(Mathf.PI, 0f, -8.74e-8f), "sin(x)", float.NaN);
                _graphRenderer.Hotspots.Add(hotspot);

                var worldPosition = spaceObject.transform.TransformPoint(hotspot.LocalPosition);
                var panelPosition = RuntimePanelUtils.CameraTransformWorldToPanel(
                    _root.panel,
                    worldPosition,
                    camera);
                var surface = _root.Q<VisualElement>("explore-ar-drag-surface");

                DispatchPointerDown(surface, panelPosition);
                DispatchPointerMove(surface, panelPosition + new Vector2(30f, 0f));
                DispatchPointerUp(surface, panelPosition + new Vector2(30f, 0f));
                Assert.That(_root.Q("feedback-banner").ClassListContains("hidden"), Is.True);
                _controller.StepDragReturn(1f);

                DispatchPointerDown(surface, panelPosition);
                DispatchPointerUp(surface, panelPosition);

                var popover = _root.Q("hotspot-popover");
                var popoverText = _root.Q<Label>("hotspot-popover-text");
                Assert.That(popover.ClassListContains("hidden"), Is.False);
                Assert.That(popoverText.text, Does.Contain("y = sin x"));
                Assert.That(popoverText.text, Does.Contain("x = π"));
                Assert.That(popoverText.text, Does.Contain("y = 0"));
                Assert.That(popoverText.text, Does.Not.Contain("−0"));
                Assert.That(popover.style.left.value.value, Is.EqualTo(panelPosition.x).Within(0.5f));
                Assert.That(popover.style.top.value.value, Is.EqualTo(panelPosition.y).Within(0.5f));
                Assert.That(_root.Q("feedback-banner").ClassListContains("hidden"), Is.True);
                Assert.That(_controller.IsDraggingArModel, Is.False);
            }
            finally
            {
                foreach (var entry in previousMainCameras)
                {
                    if (entry.camera != null)
                    {
                        entry.camera.enabled = entry.wasEnabled;
                    }
                }

                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(spaceObject);
            }
        }

        [TestCase("sin(x)", "sin x")]
        [TestCase("cos(x)", "cos x")]
        [TestCase("sin(2*x)", "sin(2x)")]
        [TestCase("2*x-x*x", "2x − x²")]
        [TestCase("2*x - x^2", "2x − x²")]
        [TestCase("2*x-x**2", "2x − x²")]
        [TestCase("x*x*x", "x³")]
        [TestCase("x**4", "x⁴")]
        [TestCase("sqrt(x)", "√x")]
        [TestCase("sqrt(2*x+1)", "√(2x + 1)")]
        [TestCase("k*sqrt(x)", "k√x")]
        [TestCase("2*pi", "2π")]
        [TestCase("2*3", "2 × 3")]
        [TestCase("PI", "π")]
        [TestCase("-1", "−1")]
        public void FormatMathExpression_UsesNaturalMathNotation(string expression, string expected)
        {
            Assert.That(InvokePrivateFormatter("FormatMathExpression", expression), Is.EqualTo(expected));
        }

        [Test]
        public void FormatMathNumber_RecognizesPiFractionsAndAvoidsNegativeZero()
        {
            Assert.That(InvokePrivateFormatter("FormatMathNumber", -8.74e-8f), Is.EqualTo("0"));
            Assert.That(InvokePrivateFormatter("FormatMathNumber", 6.283185f), Is.EqualTo("2π"));
            Assert.That(InvokePrivateFormatter("FormatMathNumber", 3.1415925f), Is.EqualTo("π"));
            Assert.That(InvokePrivateFormatter("FormatMathNumber", Mathf.PI * 0.25f), Is.EqualTo("π/4"));
            Assert.That(InvokePrivateFormatter("FormatMathNumber", -Mathf.PI * 0.5f), Is.EqualTo("−π/2"));
            Assert.That(InvokePrivateFormatter("FormatMathNumber", -0.5f), Is.EqualTo("−0.5"));
            Assert.That(InvokePrivateFormatter("FormatMathNumber", 0.25f), Is.EqualTo("0.25"));
            Assert.That(InvokePrivateFormatter("FormatMathNumber", 0.0625f), Is.EqualTo("0.0625"));
        }

        [Test]
        public void FormatHotspotMessage_ShowsOnlyFormattedMathFacts()
        {
            var curve = new HotspotInfo(HotspotKind.Curve,
                new Vector3(Mathf.PI, 0f, -8.74e-8f), "sin(x)", float.NaN);
            var upperBound = new HotspotInfo(HotspotKind.UpperBound, Vector3.zero, null, 6.283185f);
            var lowerCurve = new HotspotInfo(HotspotKind.LowerCurve,
                new Vector3(0.5f, 0f, 0.25f), "x^2", float.NaN);
            var lowerBound = new HotspotInfo(HotspotKind.LowerBound, Vector3.zero, null, 0.25f);
            var outerRadius = new HotspotInfo(HotspotKind.OuterRadius, Vector3.zero, null, 0.75f);
            var innerRadius = new HotspotInfo(HotspotKind.InnerRadius, Vector3.zero, null, 0.0625f);

            var messages = new[]
            {
                InvokePrivateFormatter("FormatHotspotMessage", curve),
                InvokePrivateFormatter("FormatHotspotMessage", upperBound),
                InvokePrivateFormatter("FormatHotspotMessage", lowerCurve),
                InvokePrivateFormatter("FormatHotspotMessage", lowerBound),
                InvokePrivateFormatter("FormatHotspotMessage", outerRadius),
                InvokePrivateFormatter("FormatHotspotMessage", innerRadius)
            };

            Assert.That(messages[0], Is.EqualTo("y = sin x\nx = π, y = 0"));
            Assert.That(messages[1], Is.EqualTo("Cận trên: b = 2π"));
            Assert.That(messages[2], Is.EqualTo("Đồ thị dưới: y = x²\nx = 0.5, y = 0.25"));
            Assert.That(messages[3], Is.EqualTo("Cận dưới: a = 0.25"));
            Assert.That(messages[4], Is.EqualTo("Bán kính ngoài: R = 0.75"));
            Assert.That(messages[5], Is.EqualTo("Bán kính trong: r = 0.0625"));
            foreach (var message in messages)
            {
                Assert.That(message, Does.Not.Contain("S ="));
                Assert.That(message, Does.Not.Contain("V ="));
            }

            var upperCurve = new HotspotInfo(HotspotKind.Curve,
                new Vector3(0.5f, 0f, 0.7071068f), "sqrt(x)", float.NaN);
            Assert.That(InvokePrivateFormatter("FormatHotspotMessage", upperCurve),
                Is.EqualTo("y = √x\nx = 0.5, y ≈ 0.7071"));
        }

        private static string InvokePrivateFormatter(string methodName, object value)
        {
            var method = typeof(ARMathUIController).GetMethod(
                methodName, BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(method, Is.Not.Null, $"Không tìm thấy formatter {methodName}.");
            return (string)method.Invoke(null, new[] { value });
        }

        [Test]
        public void DragStateAndPose_ResetImmediately_OnLeaveScreen_ChangeLesson_LostTracking_AndUnbind()
        {
            var originGo = new GameObject("TestTargetOrigin_Reset");
            var rendererGo = new GameObject("TestGraphRenderer_Reset");
            try
            {
                var baseRendererRotation = Quaternion.Euler(5f, 30f, -10f);
                rendererGo.transform.localRotation = baseRendererRotation;

                var realTransformOrigin = new FakeTransformTargetOrigin(originGo.transform) { TargetId = "WS-01", IsTracked = true };
                var componentRenderer = rendererGo.AddComponent<FakeGraphRendererComponent>();
                _controller.SetDependencies(realTransformOrigin, componentRenderer);

                NavigateThroughScanToRegions("mock-lesson-1");
                Submit(_root.Q<Button>("mock-view-result"));
                Submit(_root.Q<Button>("mock-view-details"));
                Submit(_root.Q<Button>("mock-explore-ar"));

                var exploreDragSurface = _root.Q<VisualElement>("explore-ar-drag-surface");

                // 1. Leave screen resets drag & pose
                DispatchPointerDown(exploreDragSurface, new Vector2(100f, 100f));
                DispatchPointerMove(exploreDragSurface, new Vector2(170f, 130f));
                Assert.That(_controller.IsDraggingArModel, Is.True);
                Submit(_root.Q<Button>("mock-back-explore"));
                Assert.That(_controller.IsDraggingArModel, Is.False);
                Assert.That(_controller.IsReturningArModel, Is.False);
                Assert.That(_controller.DragYawDegrees, Is.EqualTo(0f));
                Assert.That(exploreDragSurface.HasPointerCapture(PointerId.mousePointerId), Is.False);
                Assert.That(Quaternion.Angle(rendererGo.transform.localRotation, baseRendererRotation), Is.LessThan(0.001f));

                // 2. Lost tracking resets drag & pose
                Submit(_root.Q<Button>("mock-explore-ar"));
                DispatchPointerDown(exploreDragSurface, new Vector2(100f, 100f));
                DispatchPointerMove(exploreDragSurface, new Vector2(160f, 110f));
                realTransformOrigin.IsTracked = false;
                _controller.SyncTrackingState();
                Assert.That(_controller.IsDraggingArModel, Is.False);
                Assert.That(_controller.DragYawDegrees, Is.EqualTo(0f));
                Assert.That(exploreDragSurface.HasPointerCapture(PointerId.mousePointerId), Is.False);
                Assert.That(Quaternion.Angle(rendererGo.transform.localRotation, baseRendererRotation), Is.LessThan(0.001f));

                // 3. Change lesson resets drag & pose
                realTransformOrigin.IsTracked = true;
                _controller.SyncTrackingState();
                DispatchPointerDown(exploreDragSurface, new Vector2(100f, 100f));
                DispatchPointerMove(exploreDragSurface, new Vector2(160f, 110f));
                Submit(_root.Q<Button>("mock-lesson-2"));
                Assert.That(_controller.IsDraggingArModel, Is.False);
                Assert.That(_controller.DragYawDegrees, Is.EqualTo(0f));
                Assert.That(Quaternion.Angle(rendererGo.transform.localRotation, baseRendererRotation), Is.LessThan(0.001f));

                // 4. Unbind resets drag & pose
                _controller.Unbind();
                Assert.That(_controller.IsDraggingArModel, Is.False);
                Assert.That(_controller.DragYawDegrees, Is.EqualTo(0f));
            }
            finally
            {
                Object.DestroyImmediate(originGo);
                Object.DestroyImmediate(rendererGo);
            }
        }

        [Test]
        public void ScanScreen_AlreadyTrackedBeforeEnteringAndReturning_CompletesImmediatelyWithSingleDraw()
        {
            _targetOrigin.TargetId = "WS-01";
            _targetOrigin.IsTracked = true;

            Submit(_root.Q<Button>("mock-lesson-1"));
            Submit(_root.Q<Button>("mock-start-lesson"));
            Submit(_root.Q<Button>("mock-q1-b"));
            Submit(_root.Q<Button>("mock-next-q1"));
            Submit(_root.Q<Button>("mock-q2-d"));
            Submit(_root.Q<Button>("mock-next-q2"));
            Submit(_root.Q<Button>("mock-q3-a"));
            Submit(_root.Q<Button>("mock-finish-prediction"));

            AssertFlowScreen("screen-scan-worksheet");
            Assert.That(_controller.IsScanning, Is.False);
            Assert.That(_graphRenderer.DrawCallCount, Is.Zero);
            Assert.That(_root.Q<Label>("scan-status-text").text, Does.Contain("WS-01"));

            Submit(_root.Q<Button>("mock-scan-continue"));
            AssertFlowScreen("screen-observe-graph");
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
            Assert.That(_controller.IsGraphVisible, Is.True);

            var clearsBeforeReturn = _graphRenderer.ClearCallCount;
            Submit(_root.Q<Button>("mock-back-graph"));
            AssertFlowScreen("screen-scan-worksheet");
            Assert.That(_controller.IsGraphVisible, Is.False);
            Assert.That(_graphRenderer.ClearCallCount, Is.GreaterThan(clearsBeforeReturn));
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.False);

            Submit(_root.Q<Button>("mock-scan-continue"));
            AssertFlowScreen("screen-observe-graph");
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(2));
            Assert.That(_controller.IsGraphVisible, Is.True);
        }

        [Test]
        public void ScanScreen_BackButtonCancelsScan_MarkerAppearingAfterwardDoesNotDraw()
        {
            _targetOrigin.TargetId = "WS-01";
            _targetOrigin.IsTracked = false;

            Submit(_root.Q<Button>("mock-lesson-1"));
            Submit(_root.Q<Button>("mock-start-lesson"));
            Submit(_root.Q<Button>("mock-q1-b"));
            Submit(_root.Q<Button>("mock-next-q1"));
            Submit(_root.Q<Button>("mock-q2-d"));
            Submit(_root.Q<Button>("mock-next-q2"));
            Submit(_root.Q<Button>("mock-q3-a"));
            Submit(_root.Q<Button>("mock-finish-prediction"));
            AssertFlowScreen("screen-scan-worksheet");

            Submit(_root.Q<Button>("mock-scan-continue"));
            Assert.That(_controller.IsScanning, Is.True);

            Submit(_root.Q<Button>("mock-back-scan"));
            AssertFlowScreen("screen-predict-3");
            Assert.That(_controller.IsScanning, Is.False);

            _targetOrigin.IsTracked = true;
            _controller.SyncTrackingState();
            AssertFlowScreen("screen-predict-3");
            Assert.That(_graphRenderer.DrawCallCount, Is.Zero);
            Assert.That(_controller.IsGraphVisible, Is.False);
        }

        [Test]
        public void SwitchLesson_ClearsPreviousGraph_AndDrawsNewLessonOnce()
        {
            _targetOrigin.TargetId = "WS-01";
            _targetOrigin.IsTracked = true;
            NavigateThroughScanToRegions("mock-lesson-1");
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));

            var clearsBeforeSwitch = _graphRenderer.ClearCallCount;
            Submit(_root.Q<Button>("mock-lesson-2"));

            Assert.That(_graphRenderer.ClearCallCount, Is.GreaterThan(clearsBeforeSwitch));
            Assert.That(_controller.IsGraphVisible, Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
            Assert.That(_controller.SelectedWorksheetId, Is.EqualTo("WS-02"));

            _targetOrigin.TargetId = "WS-02";
            _targetOrigin.IsTracked = true;
            Submit(_root.Q<Button>("mock-start-lesson"));
            Submit(_root.Q<Button>("mock-q1-d"));
            Submit(_root.Q<Button>("mock-next-q1"));
            Submit(_root.Q<Button>("mock-q2-b"));
            Submit(_root.Q<Button>("mock-next-q2"));
            Submit(_root.Q<Button>("mock-q3-a"));
            Submit(_root.Q<Button>("mock-finish-prediction"));
            Submit(_root.Q<Button>("mock-scan-continue"));

            AssertFlowScreen("screen-observe-graph");
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(2));
            Assert.That(_graphRenderer.LastExpression, Is.EqualTo("2*x-x*x"));
        }

        [Test]
        public void ObserveGraph_AfterOxSelected_LoseAndRegainTracking_RestoresSolidWithoutAreaOrRedraw()
        {
            _targetOrigin.TargetId = "WS-01";
            _targetOrigin.IsTracked = true;

            Submit(_root.Q<Button>("mock-lesson-1"));
            Submit(_root.Q<Button>("mock-start-lesson"));
            Submit(_root.Q<Button>("mock-q1-b"));
            Submit(_root.Q<Button>("mock-next-q1"));
            Submit(_root.Q<Button>("mock-q2-d"));
            Submit(_root.Q<Button>("mock-next-q2"));
            Submit(_root.Q<Button>("mock-q3-a"));
            Submit(_root.Q<Button>("mock-finish-prediction"));
            Submit(_root.Q<Button>("mock-scan-continue"));
            AssertFlowScreen("screen-observe-graph");
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));

            Submit(_root.Q<Button>("flow-axis-ox"));
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);

            _targetOrigin.IsTracked = false;
            _controller.SyncTrackingState();
            Assert.That(_controller.IsGraphVisible, Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Axes], Is.False);

            _targetOrigin.IsTracked = true;
            _controller.SyncTrackingState();
            Assert.That(_controller.IsGraphVisible, Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Axes], Is.True);
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));

            // Returning to result hides all layers even when marker is tracked.
            Submit(_root.Q<Button>("mock-next-observe"));
            Submit(_root.Q<Button>("mock-view-result"));
            AssertFlowScreen("screen-result");
            Assert.That(_controller.IsGraphVisible, Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.False);
            _controller.SyncTrackingState();
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.False);
        }

        [TestCase("mock-lesson-1", "WS-01", "sin(x)", null)]
        [TestCase("mock-lesson-2", "WS-02", "2*x-x*x", null)]
        [TestCase("mock-lesson-3", "WS-03", "sqrt(x)", "x^2")]
        public void ExploreTabs_AllWorksheets_AreNotOverwrittenByShowFlowScreen(
            string lessonButton, string worksheetId, string expectedUpper, string expectedLower)
        {
            _targetOrigin.TargetId = worksheetId;
            _targetOrigin.IsTracked = true;
            _graphRenderer.DiskStackError = expectedLower != null
                ? "Chồng đĩa chưa hỗ trợ miền giữa hai đồ thị."
                : null;

            NavigateThroughScanToRegions(lessonButton);
            Assert.That(_graphRenderer.LastExpression, Is.EqualTo(expectedUpper));
            Assert.That(_graphRenderer.LastLowerExpression, Is.EqualTo(expectedLower));

            Submit(_root.Q<Button>("mock-view-result"));
            Submit(_root.Q<Button>("mock-view-details"));
            Submit(_root.Q<Button>("mock-explore-ar"));
            AssertFlowScreen("screen-ar-explore");

            // Default active explore tab is Khối (Solid), not overwritten by Area.
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.False);

            // Switch to Miền (Area), leave and re-enter Explore -> Miền must remain active.
            Submit(_root.Q<Button>("mock-tab-whole"));
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.False);

            Submit(_root.Q<Button>("mock-back-explore"));
            AssertFlowScreen("screen-answer-details");
            Assert.That(_controller.IsGraphVisible, Is.False);

            Submit(_root.Q<Button>("mock-explore-ar"));
            AssertFlowScreen("screen-ar-explore");
            Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.True);
            Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
            Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.False);
            Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));

            var diskTab = _root.Q<Button>("mock-tab-bottom");
            if (expectedLower != null)
            {
                // WS-03 hides the Đĩa tab and ignores attempts to switch to it with no unsupported banner.
                Assert.That(diskTab.ClassListContains("hidden"), Is.True);
                Assert.That(_root.Q("explore-disk-controls").ClassListContains("hidden"), Is.True);
                Submit(diskTab);
                Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.True);
                Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.False);
                Assert.That(_root.Q("feedback-banner").ClassListContains("hidden"), Is.True);
            }
            else
            {
                Assert.That(diskTab.ClassListContains("hidden"), Is.False);
                Submit(diskTab);
                Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.True);
                Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);

                Submit(_root.Q<Button>("mock-back-explore"));
                Submit(_root.Q<Button>("mock-explore-ar"));
                Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.True);
                Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
            }
        }

        [Test]
        public void HiddenGraph_BlocksDragPinchWheelAndHotspot_WhilePreservingState()
        {
            var spaceObject = new GameObject("HiddenHotspotSpace");
            var cameraObject = new GameObject("HiddenHotspotCamera");
            try
            {
                var camera = cameraObject.AddComponent<Camera>();
                cameraObject.tag = "MainCamera";
                cameraObject.transform.position = new Vector3(0f, 0f, -10f);
                _graphRenderer.Space = spaceObject.transform;
                _graphRenderer.Hotspots.Add(new HotspotInfo(HotspotKind.Curve, Vector3.zero, "sin(x)", float.NaN));

                _targetOrigin.TargetId = "WS-01";
                _targetOrigin.IsTracked = true;
                NavigateThroughScanToRegions("mock-lesson-1");
                Submit(_root.Q<Button>("mock-view-result"));
                Submit(_root.Q<Button>("mock-view-details"));
                Submit(_root.Q<Button>("mock-explore-ar"));
                Submit(_root.Q<Button>("mock-tab-bottom"));
                _root.Q<SliderInt>("explore-disk-slider").value = 20;

                _targetOrigin.IsTracked = false;
                _controller.SyncTrackingState();
                Assert.That(_controller.IsGraphVisible, Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.False);

                var exploreSurface = _root.Q<VisualElement>("explore-ar-drag-surface");
                var screenPosition = camera.WorldToScreenPoint(spaceObject.transform.position);
                var panelPosition = RuntimePanelUtils.ScreenToPanel(
                    _root.panel, new Vector2(screenPosition.x, screenPosition.y));

                // Drag ignored while hidden.
                DispatchPointerDown(exploreSurface, new Vector2(100f, 100f));
                DispatchPointerMove(exploreSurface, new Vector2(180f, 140f));
                Assert.That(_controller.IsDraggingArModel, Is.False);
                Assert.That(_controller.DragYawDegrees, Is.EqualTo(0f));
                DispatchPointerUp(exploreSurface, new Vector2(180f, 140f));

                // Two-finger pinch ignored while hidden.
                DispatchTouchDown(exploreSurface, 0, new Vector2(100f, 100f));
                DispatchTouchDown(exploreSurface, 1, new Vector2(200f, 100f));
                DispatchTouchMove(exploreSurface, 1, new Vector2(300f, 100f));
                Assert.That(_controller.IsPinchingArModel, Is.False);
                Assert.That(_controller.ArZoomScale, Is.EqualTo(1f));
                DispatchTouchUp(exploreSurface, 1, new Vector2(300f, 100f));
                DispatchTouchUp(exploreSurface, 0, new Vector2(100f, 100f));

                // Wheel zoom ignored while hidden.
                DispatchWheel(exploreSurface, -2f);
                Assert.That(_controller.ArZoomScale, Is.EqualTo(1f));

                // Hotspot tap ignored while hidden (keeps tracking-lost warning, not info popup).
                DispatchPointerDown(exploreSurface, panelPosition);
                DispatchPointerUp(exploreSurface, panelPosition);
                Assert.That(_root.Q("hotspot-popover").ClassListContains("hidden"), Is.True);
                Assert.That(_root.Q("feedback-banner").ClassListContains("feedback-banner--info"), Is.False);
                Assert.That(_root.Q<Label>("feedback-text").text, Does.Contain("Mất dấu"));

                // Regaining tracking preserves lesson, answers, Ox, Disks tab, and n = 20.
                _targetOrigin.IsTracked = true;
                _controller.SyncTrackingState();
                Assert.That(_controller.IsGraphVisible, Is.True);
                Assert.That(_controller.SelectedWorksheetId, Is.EqualTo("WS-01"));
                Assert.That(_controller.DiskCount, Is.EqualTo(20));
                Assert.That(_root.Q<Button>("mock-tab-bottom").ClassListContains("explore-tab-active"), Is.True);
                Assert.That(_graphRenderer.Layers[GraphLayer.DiskStack], Is.True);
                Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
                Assert.That(_root.Q<Label>("detail-q1-letter").text, Is.EqualTo("A"));
            }
            finally
            {
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(spaceObject);
            }
        }

        [Test]
        public void SyncTrackingState_WhenStateUnchanged_DoesNotReassignStatusOrFeedbackStrings()
        {
            _targetOrigin.TargetId = "WS-02";
            _targetOrigin.IsTracked = true;

            Submit(_root.Q<Button>("mock-lesson-1"));
            Submit(_root.Q<Button>("mock-start-lesson"));
            Submit(_root.Q<Button>("mock-q1-b"));
            Submit(_root.Q<Button>("mock-next-q1"));
            Submit(_root.Q<Button>("mock-q2-d"));
            Submit(_root.Q<Button>("mock-next-q2"));
            Submit(_root.Q<Button>("mock-q3-a"));
            Submit(_root.Q<Button>("mock-finish-prediction"));
            Submit(_root.Q<Button>("mock-scan-continue"));

            var statusLabel = _root.Q<Label>("scan-status-text");
            var feedbackLabel = _root.Q<Label>("feedback-text");
            var initialStatusRef = statusLabel.text;
            var initialFeedbackRef = feedbackLabel.text;
            Assert.That(initialStatusRef, Does.Contain("WS-01"));
            Assert.That(initialStatusRef, Does.Not.Contain("Đang thấy"));

            _controller.SyncTrackingState();
            _controller.SyncTrackingState();
            Assert.That(object.ReferenceEquals(statusLabel.text, initialStatusRef), Is.True);
            Assert.That(object.ReferenceEquals(feedbackLabel.text, initialFeedbackRef), Is.True);
        }

        [Test]
        public void WorksheetTracking_ExtendedOnly_DoesNotCompleteFreshScan_UntilDirectWithValidOrigin()
        {
            var originGo = new GameObject("WS01Origin");
            try
            {
                var tracking = new FakeWorksheetTracking
                {
                    ResolvedId = "WS-01",
                    State = WorksheetTrackingState.Extended,
                    Origin = originGo.transform,
                    InViewport = true
                };
                _controller.SetDependencies(tracking, _graphRenderer);

                Submit(_root.Q<Button>("mock-lesson-1"));
                Submit(_root.Q<Button>("mock-start-lesson"));
                Submit(_root.Q<Button>("mock-q1-b"));
                Submit(_root.Q<Button>("mock-next-q1"));
                Submit(_root.Q<Button>("mock-q2-d"));
                Submit(_root.Q<Button>("mock-next-q2"));
                Submit(_root.Q<Button>("mock-q3-a"));
                Submit(_root.Q<Button>("mock-finish-prediction"));
                AssertFlowScreen("screen-scan-worksheet");

                // Extended-only must not advance fresh scan.
                Submit(_root.Q<Button>("mock-scan-continue"));
                _controller.SyncTrackingState();
                AssertFlowScreen("screen-scan-worksheet");
                Assert.That(_graphRenderer.DrawCallCount, Is.Zero);
                Assert.That(_root.Q<Label>("scan-status-text").text, Does.Contain("giữ bám"));
                Assert.That(_root.Q<Label>("scan-status-text").text, Does.Contain("WS-01"));

                // Direct with mismatched RequestedId must not advance.
                tracking.State = WorksheetTrackingState.Direct;
                tracking.ForcedRequestedId = "WS-02";
                _controller.SyncTrackingState();
                AssertFlowScreen("screen-scan-worksheet");
                Assert.That(_graphRenderer.DrawCallCount, Is.Zero);
                tracking.ForcedRequestedId = null;

                // Direct with null origin must not advance.
                tracking.State = WorksheetTrackingState.Direct;
                tracking.Origin = null;
                _controller.SyncTrackingState();
                AssertFlowScreen("screen-scan-worksheet");
                Assert.That(_graphRenderer.DrawCallCount, Is.Zero);

                // Direct with inactive origin must not advance.
                originGo.SetActive(false);
                tracking.Origin = originGo.transform;
                _controller.SyncTrackingState();
                AssertFlowScreen("screen-scan-worksheet");
                Assert.That(_graphRenderer.DrawCallCount, Is.Zero);

                // Direct with active origin advances once and draws with exact origin transform.
                originGo.SetActive(true);
                _controller.SyncTrackingState();
                AssertFlowScreen("screen-observe-graph");
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
                Assert.That(_graphRenderer.LastDrawParent, Is.SameAs(originGo.transform));
                Assert.That(_controller.IsGraphVisible, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(originGo);
            }
        }

        [Test]
        public void WorksheetTracking_Lesson2_DirectBeforePress_DrawsOnceOnWs02AndStaysOneAfterTenSyncs()
        {
            var ws02OriginGo = new GameObject("WS02Origin");
            try
            {
                var tracking = new FakeWorksheetTracking
                {
                    ResolvedId = "WS-02",
                    State = WorksheetTrackingState.Direct,
                    Origin = ws02OriginGo.transform,
                    InViewport = true,
                    LastDirectTime = 0f
                };
                _controller.SetDependencies(tracking, _graphRenderer);

                Submit(_root.Q<Button>("mock-lesson-2"));
                Submit(_root.Q<Button>("mock-start-lesson"));
                Submit(_root.Q<Button>("mock-q1-d"));
                Submit(_root.Q<Button>("mock-next-q1"));
                Submit(_root.Q<Button>("mock-q2-b"));
                Submit(_root.Q<Button>("mock-next-q2"));
                Submit(_root.Q<Button>("mock-q3-a"));
                Submit(_root.Q<Button>("mock-finish-prediction"));

                AssertFlowScreen("screen-scan-worksheet");
                Assert.That(_graphRenderer.DrawCallCount, Is.Zero);

                Submit(_root.Q<Button>("mock-scan-continue"));
                AssertFlowScreen("screen-observe-graph");
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
                Assert.That(_graphRenderer.LastDrawParent, Is.SameAs(ws02OriginGo.transform));

                for (var i = 0; i < 10; i++)
                {
                    _controller.SyncTrackingState();
                }

                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(ws02OriginGo);
            }
        }

        [Test]
        public void WorksheetTracking_Lesson2_ExtendedThenDirectWhileWs01StillDirect_DrawsOnceOnWs02()
        {
            var ws02OriginGo = new GameObject("WS02Origin");
            try
            {
                var tracking = new FakeWorksheetTracking
                {
                    ResolvedId = "WS-02",
                    State = WorksheetTrackingState.Extended,
                    Origin = ws02OriginGo.transform,
                    InViewport = true,
                    OtherDirectId = "WS-01"
                };
                _controller.SetDependencies(tracking, _graphRenderer);

                Submit(_root.Q<Button>("mock-lesson-2"));
                Submit(_root.Q<Button>("mock-start-lesson"));
                Submit(_root.Q<Button>("mock-q1-d"));
                Submit(_root.Q<Button>("mock-next-q1"));
                Submit(_root.Q<Button>("mock-q2-b"));
                Submit(_root.Q<Button>("mock-next-q2"));
                Submit(_root.Q<Button>("mock-q3-a"));
                Submit(_root.Q<Button>("mock-finish-prediction"));
                Submit(_root.Q<Button>("mock-scan-continue"));

                AssertFlowScreen("screen-scan-worksheet");
                Assert.That(_graphRenderer.DrawCallCount, Is.Zero);
                Assert.That(_root.Q<Label>("scan-status-text").text,
                    Is.EqualTo("Phiếu WS-02 chỉ đang giữ bám. Hãy đưa phiếu vào rõ khung camera."));
                Assert.That(_root.Q<Label>("scan-status-text").text, Does.Not.Contain("Đang thấy WS-01"));

                // WS-02 becomes Direct while WS-01 is still directly visible (OtherDirectId != null).
                tracking.State = WorksheetTrackingState.Direct;
                _controller.SyncTrackingState();

                AssertFlowScreen("screen-observe-graph");
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
                Assert.That(_graphRenderer.LastDrawParent, Is.SameAs(ws02OriginGo.transform));
                Assert.That(_root.Q("feedback-banner").ClassListContains("hidden"), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(ws02OriginGo);
            }
        }

        [Test]
        public void WorksheetTracking_Switch01To03To01_UsesEachOwnOriginAndTwoExpressionsForWs03_ClearsOnExit()
        {
            var ws01OriginGo = new GameObject("WS01Origin");
            var ws03OriginGo = new GameObject("WS03Origin");
            try
            {
                var tracking = new FakeWorksheetTracking
                {
                    ResolvedId = "WS-01",
                    State = WorksheetTrackingState.Direct,
                    Origin = ws01OriginGo.transform,
                    InViewport = true
                };
                _controller.SetDependencies(tracking, _graphRenderer);

                // First: WS-01
                NavigateThroughScanToRegions("mock-lesson-1");
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
                Assert.That(_graphRenderer.LastExpression, Is.EqualTo("sin(x)"));
                Assert.That(_graphRenderer.LastLowerExpression, Is.Null);
                Assert.That(_graphRenderer.LastDrawParent, Is.SameAs(ws01OriginGo.transform));

                // Switch to WS-03 (two curves)
                tracking.ResolvedId = "WS-03";
                tracking.Origin = ws03OriginGo.transform;
                NavigateThroughScanToRegions("mock-lesson-3");
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(2));
                Assert.That(_graphRenderer.LastExpression, Is.EqualTo("sqrt(x)"));
                Assert.That(_graphRenderer.LastLowerExpression, Is.EqualTo("x^2"));
                Assert.That(_graphRenderer.LastDrawParent, Is.SameAs(ws03OriginGo.transform));

                // Switch back to WS-01
                tracking.ResolvedId = "WS-01";
                tracking.Origin = ws01OriginGo.transform;
                NavigateThroughScanToRegions("mock-lesson-1");
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(3));
                Assert.That(_graphRenderer.LastExpression, Is.EqualTo("sin(x)"));
                Assert.That(_graphRenderer.LastLowerExpression, Is.Null);
                Assert.That(_graphRenderer.LastDrawParent, Is.SameAs(ws01OriginGo.transform));

                // Exit lesson -> returns router to free mode.
                Submit(_root.Q<Button>("mock-view-result"));
                Submit(_root.Q<Button>("mock-view-details"));
                Submit(_root.Q<Button>("mock-explore-ar"));
                Submit(_root.Q<Button>("mock-back-details"));
                AssertFlowScreen("screen-lesson-select");
                Assert.That(tracking.RequestedId, Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(ws01OriginGo);
                Object.DestroyImmediate(ws03OriginGo);
            }
        }

        [Test]
        public void WorksheetTracking_DrawError_StaysOnScanWithoutRetryLoop_ThenRetryPressSucceeds()
        {
            var originGo = new GameObject("WS01Origin");
            try
            {
                var tracking = new FakeWorksheetTracking
                {
                    ResolvedId = "WS-01",
                    State = WorksheetTrackingState.Direct,
                    Origin = originGo.transform,
                    InViewport = true
                };
                _controller.SetDependencies(tracking, _graphRenderer);
                _graphRenderer.DrawError = "Lỗi dựng đồ thị thử nghiệm.";

                Submit(_root.Q<Button>("mock-lesson-1"));
                Submit(_root.Q<Button>("mock-start-lesson"));
                Submit(_root.Q<Button>("mock-q1-b"));
                Submit(_root.Q<Button>("mock-next-q1"));
                Submit(_root.Q<Button>("mock-q2-d"));
                Submit(_root.Q<Button>("mock-next-q2"));
                Submit(_root.Q<Button>("mock-q3-a"));
                Submit(_root.Q<Button>("mock-finish-prediction"));

                UnityEngine.TestTools.LogAssert.Expect(
                    LogType.Error,
                    "Không thể vẽ đồ thị WS-01: Lỗi dựng đồ thị thử nghiệm.");
                Submit(_root.Q<Button>("mock-scan-continue"));
                AssertFlowScreen("screen-scan-worksheet");
                Assert.That(_controller.IsScanning, Is.False);
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
                Assert.That(_root.Q<Label>("feedback-text").text, Is.EqualTo("Lỗi dựng đồ thị thử nghiệm."));

                // Repeated SyncTrackingState must NOT auto-retry Draw on its own.
                _controller.SyncTrackingState();
                _controller.SyncTrackingState();
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
                AssertFlowScreen("screen-scan-worksheet");

                // User presses scan again after error is resolved -> succeeds.
                _graphRenderer.DrawError = null;
                Submit(_root.Q<Button>("mock-scan-continue"));
                AssertFlowScreen("screen-observe-graph");
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(2));
                Assert.That(_controller.IsGraphVisible, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(originGo);
            }
        }

        [Test]
        public void WorksheetTracking_BackgroundPauseResetToUnknown_BlocksScanAndHidesUntilFreshDirect()
        {
            var originGo = new GameObject("WS01Origin");
            try
            {
                var tracking = new FakeWorksheetTracking
                {
                    ResolvedId = "WS-01",
                    State = WorksheetTrackingState.Unknown,
                    Origin = originGo.transform,
                    InViewport = null,
                    LastDirectTime = null
                };
                _controller.SetDependencies(tracking, _graphRenderer);

                Submit(_root.Q<Button>("mock-lesson-1"));
                Submit(_root.Q<Button>("mock-start-lesson"));
                Submit(_root.Q<Button>("mock-q1-b"));
                Submit(_root.Q<Button>("mock-next-q1"));
                Submit(_root.Q<Button>("mock-q2-d"));
                Submit(_root.Q<Button>("mock-next-q2"));
                Submit(_root.Q<Button>("mock-q3-a"));
                Submit(_root.Q<Button>("mock-finish-prediction"));

                // Stale / unknown observation after returning from background cannot complete fresh scan.
                Submit(_root.Q<Button>("mock-scan-continue"));
                _controller.SyncTrackingState();
                AssertFlowScreen("screen-scan-worksheet");
                Assert.That(_graphRenderer.DrawCallCount, Is.Zero);

                // Fresh Direct completes scan.
                tracking.State = WorksheetTrackingState.Direct;
                tracking.InViewport = true;
                tracking.LastDirectTime = 12.5f;
                _controller.SyncTrackingState();
                AssertFlowScreen("screen-observe-graph");
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
                Assert.That(_controller.IsGraphVisible, Is.True);

                // App goes to background -> Unknown / LastDirectTime = null -> hides immediately.
                tracking.State = WorksheetTrackingState.Unknown;
                tracking.InViewport = null;
                tracking.LastDirectTime = null;
                _controller.SyncTrackingState();
                Assert.That(_controller.IsGraphVisible, Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.False);

                // New Direct observation restores graph without redraw.
                tracking.State = WorksheetTrackingState.Direct;
                tracking.InViewport = true;
                tracking.LastDirectTime = 20.0f;
                _controller.SyncTrackingState();
                Assert.That(_controller.IsGraphVisible, Is.True);
                Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(originGo);
            }
        }

        [Test]
        public void WorksheetTracking_MissingInterface_ShowsVietnameseErrorWithoutFallback()
        {
            var legacyOrigin = new LegacyOnlyTargetOrigin { TargetId = "WS-01", IsTracked = true };
            _controller.SetDependencies(legacyOrigin, _graphRenderer);

            Submit(_root.Q<Button>("mock-lesson-1"));
            Submit(_root.Q<Button>("mock-start-lesson"));
            Submit(_root.Q<Button>("mock-q1-b"));
            Submit(_root.Q<Button>("mock-next-q1"));
            Submit(_root.Q<Button>("mock-q2-d"));
            Submit(_root.Q<Button>("mock-next-q2"));
            Submit(_root.Q<Button>("mock-q3-a"));
            Submit(_root.Q<Button>("mock-finish-prediction"));

            UnityEngine.TestTools.LogAssert.Expect(
                LogType.Error,
                "ARMathUIController thiếu IWorksheetTracking trên Target Origin Source.");
            Submit(_root.Q<Button>("mock-scan-continue"));

            AssertFlowScreen("screen-scan-worksheet");
            Assert.That(_controller.IsScanning, Is.False);
            Assert.That(_graphRenderer.DrawCallCount, Is.Zero);
            Assert.That(_root.Q<Label>("feedback-text").text,
                Is.EqualTo("Chưa kết nối được bộ nhận diện phiếu."));
        }

        [Test]
        public void ResetState_ClearsCurrentLessonAndWorksheetRequest_AndSetDependenciesReRequestsMidLesson()
        {
            var firstTracking = new FakeWorksheetTracking();
            var secondTracking = new FakeWorksheetTracking();
            _controller.SetDependencies(firstTracking, _graphRenderer);

            Submit(_root.Q<Button>("mock-lesson-1"));
            Submit(_root.Q<Button>("mock-start-lesson"));
            Assert.That(firstTracking.RequestedId, Is.EqualTo("WS-01"));

            // Swapping provider mid-lesson clears old provider and re-requests on new provider.
            _controller.SetDependencies(secondTracking, _graphRenderer);
            Assert.That(firstTracking.RequestedId, Is.Null);
            Assert.That(secondTracking.RequestedId, Is.EqualTo("WS-01"));

            // ResetState clears both _currentLesson and _selectedWorksheetId and releases tracking request.
            _controller.ResetState();
            Assert.That(secondTracking.RequestedId, Is.Null);
            Assert.That(_controller.SelectedWorksheetId, Is.Null);

            Submit(_root.Q<Button>("mock-start-lesson"));
            AssertFlowScreen("screen-lesson-select");
            Assert.That(_root.Q<Label>("feedback-text").text,
                Is.EqualTo("Hãy chọn bài tập trước khi bắt đầu."));
        }

        [Test]
        public void WorksheetTracking_ExtendedRequestedWithOtherDirectTarget_ShowsWrongWorksheetGuidance_AndNeverUsesOtherOrigin()
        {
            var ws01OriginGo = new GameObject("WS01Origin");
            var ws02OriginGo = new GameObject("WS02Origin");
            try
            {
                var tracking = new FakeWorksheetTracking
                {
                    ResolvedId = "WS-01",
                    State = WorksheetTrackingState.Extended,
                    Origin = ws01OriginGo.transform,
                    InViewport = true,
                    OtherDirectId = "WS-02"
                };
                _controller.SetDependencies(tracking, _graphRenderer);

                Submit(_root.Q<Button>("mock-lesson-1"));
                Submit(_root.Q<Button>("mock-start-lesson"));
                Submit(_root.Q<Button>("mock-q1-b"));
                Submit(_root.Q<Button>("mock-next-q1"));
                Submit(_root.Q<Button>("mock-q2-d"));
                Submit(_root.Q<Button>("mock-next-q2"));
                Submit(_root.Q<Button>("mock-q3-a"));
                Submit(_root.Q<Button>("mock-finish-prediction"));
                Submit(_root.Q<Button>("mock-scan-continue"));

                AssertFlowScreen("screen-scan-worksheet");
                Assert.That(_graphRenderer.DrawCallCount, Is.Zero);

                var statusLabel = _root.Q<Label>("scan-status-text");
                var feedbackLabel = _root.Q<Label>("feedback-text");
                Assert.That(statusLabel.text, Is.EqualTo("Phiếu WS-01 chỉ đang giữ bám. Hãy đưa phiếu vào rõ khung camera."));
                Assert.That(feedbackLabel.text, Is.EqualTo("Phiếu WS-01 chỉ đang giữ bám. Hãy đưa phiếu vào rõ khung camera."));
                Assert.That(feedbackLabel.text, Does.Not.Contain("Đang thấy WS-02"));

                var statusRef = statusLabel.text;
                var feedbackRef = feedbackLabel.text;
                _controller.SyncTrackingState();
                Assert.That(object.ReferenceEquals(statusLabel.text, statusRef), Is.True);
                Assert.That(object.ReferenceEquals(feedbackLabel.text, feedbackRef), Is.True);

                // Even if another origin exists, UI only uses snapshot.Origin when WS-01 becomes Direct.
                tracking.State = WorksheetTrackingState.Direct;
                tracking.OtherDirectId = null;
                tracking.Origin = ws01OriginGo.transform;
                _controller.SyncTrackingState();
                AssertFlowScreen("screen-observe-graph");
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
                Assert.That(_graphRenderer.LastDrawParent, Is.SameAs(ws01OriginGo.transform));
                Assert.That(_graphRenderer.LastDrawParent, Is.Not.SameAs(ws02OriginGo.transform));
                Assert.That(_root.Q("feedback-banner").ClassListContains("hidden"), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(ws01OriginGo);
                Object.DestroyImmediate(ws02OriginGo);
            }
        }

        [Test]
        public void WorksheetTracking_Lifecycle_RequestsOnLessonAndScan_ClearsOnExitAndUnbind()
        {
            var tracking = new FakeWorksheetTracking();
            _controller.SetDependencies(tracking, _graphRenderer);

            Submit(_root.Q<Button>("mock-lesson-1"));
            Assert.That(tracking.RequestedId, Is.EqualTo("WS-01"));

            Submit(_root.Q<Button>("mock-lesson-2"));
            Assert.That(tracking.RequestedId, Is.EqualTo("WS-02"));

            Submit(_root.Q<Button>("mock-start-lesson"));
            Submit(_root.Q<Button>("mock-back-predict-1"));
            AssertFlowScreen("screen-lesson-select");
            Assert.That(tracking.RequestedId, Is.Null);
            Assert.That(tracking.ClearCallCount, Is.GreaterThanOrEqualTo(1));

            // Re-entering Lesson 2 via Start button re-requests WS-02 without clicking lesson card again.
            Submit(_root.Q<Button>("mock-start-lesson"));
            Assert.That(tracking.RequestedId, Is.EqualTo("WS-02"));

            var originGo = new GameObject("WS02Origin");
            try
            {
                tracking.ResolvedId = "WS-02";
                tracking.State = WorksheetTrackingState.Direct;
                tracking.Origin = originGo.transform;
                tracking.InViewport = true;

                Submit(_root.Q<Button>("mock-q1-d"));
                Submit(_root.Q<Button>("mock-next-q1"));
                Submit(_root.Q<Button>("mock-q2-b"));
                Submit(_root.Q<Button>("mock-next-q2"));
                Submit(_root.Q<Button>("mock-q3-a"));
                Submit(_root.Q<Button>("mock-finish-prediction"));
                Submit(_root.Q<Button>("mock-scan-continue"));
                Submit(_root.Q<Button>("flow-axis-ox"));
                Submit(_root.Q<Button>("mock-next-observe"));
                Submit(_root.Q<Button>("mock-view-result"));
                Submit(_root.Q<Button>("mock-view-details"));
                Submit(_root.Q<Button>("mock-explore-ar"));
                AssertFlowScreen("screen-ar-explore");

                var clearsBeforeExit = tracking.ClearCallCount;
                Submit(_root.Q<Button>("mock-back-details"));
                AssertFlowScreen("screen-lesson-select");
                Assert.That(tracking.RequestedId, Is.Null);
                Assert.That(tracking.ClearCallCount, Is.GreaterThan(clearsBeforeExit));

                var clearsBeforeUnbind = tracking.ClearCallCount;
                _controller.Unbind();
                Assert.That(tracking.ClearCallCount, Is.GreaterThan(clearsBeforeUnbind));
            }
            finally
            {
                Object.DestroyImmediate(originGo);
            }
        }

        [Test]
        public void WorksheetTracking_AfterOxSelected_ExtendedInViewportKeepsSolid_OffscreenOrLostHides_DirectRestoresWithoutRedraw()
        {
            var originGo = new GameObject("WS01Origin");
            try
            {
                var tracking = new FakeWorksheetTracking
                {
                    ResolvedId = "WS-01",
                    State = WorksheetTrackingState.Direct,
                    Origin = originGo.transform,
                    InViewport = true
                };
                _controller.SetDependencies(tracking, _graphRenderer);

                Submit(_root.Q<Button>("mock-lesson-1"));
                Submit(_root.Q<Button>("mock-start-lesson"));
                Submit(_root.Q<Button>("mock-q1-b"));
                Submit(_root.Q<Button>("mock-next-q1"));
                Submit(_root.Q<Button>("mock-q2-d"));
                Submit(_root.Q<Button>("mock-next-q2"));
                Submit(_root.Q<Button>("mock-q3-a"));
                Submit(_root.Q<Button>("mock-finish-prediction"));
                Submit(_root.Q<Button>("mock-scan-continue"));
                Submit(_root.Q<Button>("flow-axis-ox"));

                Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.True);
                Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));

                // Extended hides all graph layers immediately (direct-only visibility), even while inside viewport.
                tracking.State = WorksheetTrackingState.Extended;
                tracking.InViewport = true;
                _controller.SyncTrackingState();
                Assert.That(_controller.IsGraphVisible, Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.Axes], Is.False);
                Assert.That(_root.Q("feedback-banner").ClassListContains("hidden"), Is.False);
                Assert.That(_root.Q<Label>("feedback-text").text, Does.Contain("Mất dấu phiếu bài tập"));

                // Extended moved outside viewport keeps all layers hidden.
                tracking.InViewport = false;
                _controller.SyncTrackingState();
                Assert.That(_controller.IsGraphVisible, Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.Axes], Is.False);

                // Direct restores Solid without Area or redraw.
                tracking.State = WorksheetTrackingState.Direct;
                tracking.InViewport = true;
                _controller.SyncTrackingState();
                Assert.That(_controller.IsGraphVisible, Is.True);
                Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.True);
                Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.True);
                Assert.That(_graphRenderer.Layers[GraphLayer.Axes], Is.True);
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));

                // Lost hides all layers; Direct restores Solid without redraw.
                tracking.State = WorksheetTrackingState.Lost;
                _controller.SyncTrackingState();
                Assert.That(_controller.IsGraphVisible, Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);

                tracking.State = WorksheetTrackingState.Direct;
                _controller.SyncTrackingState();
                Assert.That(_controller.IsGraphVisible, Is.True);
                Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.True);
                Assert.That(_graphRenderer.Layers[GraphLayer.Area], Is.False);
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(originGo);
            }
        }

        private void NavigateThroughScanToRegions(string lessonButtonName)
        {
            Submit(_root.Q<Button>(lessonButtonName));
            Submit(_root.Q<Button>("mock-start-lesson"));
            Submit(_root.Q<Button>("mock-q1-a"));
            Submit(_root.Q<Button>("mock-next-q1"));
            Submit(_root.Q<Button>("mock-q2-a"));
            Submit(_root.Q<Button>("mock-next-q2"));
            Submit(_root.Q<Button>("mock-q3-a"));
            Submit(_root.Q<Button>("mock-finish-prediction"));
            Submit(_root.Q<Button>("mock-scan-continue"));
            Submit(_root.Q<Button>("flow-axis-ox"));
            Submit(_root.Q<Button>("mock-next-observe"));
            AssertFlowScreen("screen-observe-regions");
        }

        [TestCase("mock-lesson-1", "WS-01", "lesson-1-completion")]
        [TestCase("mock-lesson-2", "WS-02", "lesson-2-completion")]
        [TestCase("mock-lesson-3", "WS-03", "lesson-3-completion")]
        public void EnteringExplore_MarksSelectedLessonCompleteAndPersists(
            string lessonButtonName, string worksheetId, string badgeName)
        {
            var prefsKey = "Grapher.UI.LessonCompleted." + worksheetId;
            var hadPreviousValue = PlayerPrefs.HasKey(prefsKey);
            var previousValue = PlayerPrefs.GetInt(prefsKey, 0);

            try
            {
                PlayerPrefs.SetInt(prefsKey, 0);
                PlayerPrefs.Save();
                _controller.Bind(_root);
                _targetOrigin.TargetId = worksheetId;
                _targetOrigin.IsTracked = true;

                NavigateThroughScanToRegions(lessonButtonName);
                Submit(_root.Q<Button>("mock-view-result"));
                Submit(_root.Q<Button>("mock-view-details"));
                Assert.That(_root.Q<Label>(badgeName).ClassListContains("hidden"), Is.True);

                Submit(_root.Q<Button>("mock-explore-ar"));

                AssertFlowScreen("screen-ar-explore");
                Assert.That(_root.Q<Label>(badgeName).ClassListContains("hidden"), Is.False);
                Assert.That(PlayerPrefs.GetInt(prefsKey, 0), Is.EqualTo(1));

                _controller.Bind(_root);
                Assert.That(_root.Q<Label>(badgeName).ClassListContains("hidden"), Is.False);
            }
            finally
            {
                if (hadPreviousValue)
                {
                    PlayerPrefs.SetInt(prefsKey, previousValue);
                }
                else
                {
                    PlayerPrefs.DeleteKey(prefsKey);
                }
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void ClearProgress_RequiresConfirmationAndClearsAllCompletionBadges()
        {
            var worksheetIds = new[] { "WS-01", "WS-02", "WS-03" };
            var hadPreviousValues = new bool[worksheetIds.Length];
            var previousValues = new int[worksheetIds.Length];

            try
            {
                for (var i = 0; i < worksheetIds.Length; i++)
                {
                    var key = "Grapher.UI.LessonCompleted." + worksheetIds[i];
                    hadPreviousValues[i] = PlayerPrefs.HasKey(key);
                    previousValues[i] = PlayerPrefs.GetInt(key, 0);
                    PlayerPrefs.SetInt(key, 1);
                }

                PlayerPrefs.Save();
                _controller.Bind(_root);
                Assert.That(_root.Q<Label>("lesson-1-completion").ClassListContains("hidden"), Is.False);
                Assert.That(_root.Q<Label>("lesson-2-completion").ClassListContains("hidden"), Is.False);
                Assert.That(_root.Q<Label>("lesson-3-completion").ClassListContains("hidden"), Is.False);

                Submit(_root.Q<Button>("mock-clear-progress"));
                Assert.That(_root.Q("clear-progress-dialog").ClassListContains("hidden"), Is.False);
                Assert.That(PlayerPrefs.GetInt("Grapher.UI.LessonCompleted.WS-01", 0), Is.EqualTo(1));

                Submit(_root.Q<Button>("mock-cancel-clear-progress"));
                Assert.That(_root.Q("clear-progress-dialog").ClassListContains("hidden"), Is.True);
                Assert.That(PlayerPrefs.GetInt("Grapher.UI.LessonCompleted.WS-01", 0), Is.EqualTo(1));

                Submit(_root.Q<Button>("mock-clear-progress"));
                Submit(_root.Q<Button>("mock-confirm-clear-progress"));

                Assert.That(_root.Q("clear-progress-dialog").ClassListContains("hidden"), Is.True);
                Assert.That(PlayerPrefs.HasKey("Grapher.UI.LessonCompleted.WS-01"), Is.False);
                Assert.That(PlayerPrefs.HasKey("Grapher.UI.LessonCompleted.WS-02"), Is.False);
                Assert.That(PlayerPrefs.HasKey("Grapher.UI.LessonCompleted.WS-03"), Is.False);
                Assert.That(_root.Q<Label>("lesson-1-completion").ClassListContains("hidden"), Is.True);
                Assert.That(_root.Q<Label>("lesson-2-completion").ClassListContains("hidden"), Is.True);
                Assert.That(_root.Q<Label>("lesson-3-completion").ClassListContains("hidden"), Is.True);
            }
            finally
            {
                for (var i = 0; i < worksheetIds.Length; i++)
                {
                    var key = "Grapher.UI.LessonCompleted." + worksheetIds[i];
                    if (hadPreviousValues[i])
                    {
                        PlayerPrefs.SetInt(key, previousValues[i]);
                    }
                    else
                    {
                        PlayerPrefs.DeleteKey(key);
                    }
                }

                PlayerPrefs.Save();
            }
        }

        [Test]
        public void CompletedLesson_SelectionShowsPopup_WithRetryExploreAndDismiss()
        {
            PlayerPrefs.SetInt("Grapher.UI.LessonCompleted.WS-01", 1);
            PlayerPrefs.SetInt("Grapher.UI.LessonCompleted.WS-02", 0);
            PlayerPrefs.Save();
            _controller.Bind(_root);

            var dialog = _root.Q("completed-lesson-dialog");
            var title = _root.Q<Label>("completed-dialog-title");

            // Uncompleted lesson keeps popup hidden
            Submit(_root.Q<Button>("mock-lesson-2"));
            Assert.That(dialog.ClassListContains("hidden"), Is.True);

            // Completed lesson opens popup with Retry & Explore AR buttons
            Submit(_root.Q<Button>("mock-lesson-1"));
            Assert.That(dialog.ClassListContains("hidden"), Is.False);
            Assert.That(title.text, Does.Contain("Bài 1"));
            Assert.That(title.text, Does.Contain("WS-01"));
            Assert.That(_root.Q<Button>("mock-retry-lesson"), Is.Not.Null);
            Assert.That(_root.Q<Button>("mock-direct-explore-ar"), Is.Not.Null);

            // Close button dismisses popup
            Submit(_root.Q<Button>("mock-close-completed-dialog"));
            Assert.That(dialog.ClassListContains("hidden"), Is.True);

            // Retry closes popup, resets answers, and opens predict 1
            Submit(_root.Q<Button>("mock-lesson-1"));
            Assert.That(dialog.ClassListContains("hidden"), Is.False);
            Submit(_root.Q<Button>("mock-retry-lesson"));
            Assert.That(dialog.ClassListContains("hidden"), Is.True);
            AssertFlowScreen("screen-predict-1");
            Assert.That(_root.Q<Button>("mock-q1-a").ClassListContains("answer-option--selected"), Is.False);
            Assert.That(_root.Q<Button>("mock-q1-b").ClassListContains("answer-option--selected"), Is.False);

            // Select an answer, return, re-open popup, retry again -> answer cleared
            Submit(_root.Q<Button>("mock-q1-b"));
            Submit(_root.Q<Button>("mock-back-predict-1"));
            AssertFlowScreen("screen-lesson-select");
            Submit(_root.Q<Button>("mock-lesson-1"));
            Assert.That(dialog.ClassListContains("hidden"), Is.False);
            Submit(_root.Q<Button>("mock-retry-lesson"));
            AssertFlowScreen("screen-predict-1");
            Assert.That(_root.Q<Button>("mock-q1-b").ClassListContains("answer-option--selected"), Is.False);

            // Clear progress prevents popup from appearing when selecting WS-01 again
            Submit(_root.Q<Button>("mock-back-predict-1"));
            AssertFlowScreen("screen-lesson-select");
            Submit(_root.Q<Button>("mock-clear-progress"));
            Submit(_root.Q<Button>("mock-confirm-clear-progress"));
            Submit(_root.Q<Button>("mock-lesson-1"));
            Assert.That(dialog.ClassListContains("hidden"), Is.True);
        }

        [TestCase("mock-lesson-2", "WS-02")]
        [TestCase("mock-lesson-3", "WS-03")]
        public void CompletedLesson_DirectExploreAr_JumpsDirectlyWhenTracked_OrAfterScan_AndBackReturnsToLessonSelect(
            string lessonButtonName, string worksheetId)
        {
            var prefsKey = "Grapher.UI.LessonCompleted." + worksheetId;
            var hadPreviousValue = PlayerPrefs.HasKey(prefsKey);
            var previousValue = PlayerPrefs.GetInt(prefsKey, 0);

            try
            {
                PlayerPrefs.SetInt(prefsKey, 1);
                PlayerPrefs.Save();
                _controller.Bind(_root);

                // Case 1: marker already tracked -> jumps directly to AR Explore
                _targetOrigin.TargetId = worksheetId;
                _targetOrigin.IsTracked = true;
                Submit(_root.Q<Button>(lessonButtonName));
                Submit(_root.Q<Button>("mock-direct-explore-ar"));
                Assert.That(_root.Q("completed-lesson-dialog").ClassListContains("hidden"), Is.True);

                AssertFlowScreen("screen-ar-explore");
                Assert.That(_controller.IsGraphVisible, Is.True);
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));

                Submit(_root.Q<Button>("mock-back-explore"));
                AssertFlowScreen("screen-lesson-select");

                // Case 2: marker not tracked -> goes to scan, back returns to lesson select
                _targetOrigin.IsTracked = false;
                Submit(_root.Q<Button>(lessonButtonName));
                Submit(_root.Q<Button>("mock-direct-explore-ar"));
                AssertFlowScreen("screen-scan-worksheet");
                Assert.That(_controller.IsScanning, Is.True);

                Submit(_root.Q<Button>("mock-back-scan"));
                AssertFlowScreen("screen-lesson-select");
                Assert.That(_controller.IsScanning, Is.False);

                // Case 3: marker arrives while scanning -> skips prediction/axis and jumps straight to Explore
                Submit(_root.Q<Button>(lessonButtonName));
                Submit(_root.Q<Button>("mock-direct-explore-ar"));
                AssertFlowScreen("screen-scan-worksheet");
                _targetOrigin.TargetId = worksheetId;
                _targetOrigin.IsTracked = true;
                _controller.SyncTrackingState();

                AssertFlowScreen("screen-ar-explore");
                Assert.That(_controller.IsGraphVisible, Is.True);
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(2));
            }
            finally
            {
                if (hadPreviousValue)
                {
                    PlayerPrefs.SetInt(prefsKey, previousValue);
                }
                else
                {
                    PlayerPrefs.DeleteKey(prefsKey);
                }

                PlayerPrefs.Save();
            }
        }

        [TestCase("mock-lesson-1", "WS-01")]
        [TestCase("mock-lesson-2", "WS-02")]
        [TestCase("mock-lesson-3", "WS-03")]
        public void ArDrag_HorizontalRotatesOnlyLocalOy_VerticalRotatesOnlyLocalOx_DiagonalCombinesBoth(
            string lessonButtonName, string targetId)
        {
            var originGo = new GameObject("TestTargetOrigin_TwoAxis");
            var rendererGo = new GameObject("TestGraphRenderer_TwoAxis");
            try
            {
                var baseOriginRotation = Quaternion.Euler(12f, -18f, 7f);
                var baseRendererRotation = Quaternion.Euler(17f, -31f, 11f);
                originGo.transform.localRotation = baseOriginRotation;
                rendererGo.transform.localRotation = baseRendererRotation;

                var realTransformOrigin = new FakeTransformTargetOrigin(originGo.transform) { TargetId = targetId, IsTracked = true };
                var componentRenderer = rendererGo.AddComponent<FakeGraphRendererComponent>();
                _controller.SetDependencies(realTransformOrigin, componentRenderer);

                NavigateThroughScanToRegions(lessonButtonName);
                var regionsDragSurface = _root.Q<VisualElement>("regions-ar-drag-surface");
                AssertTwoAxisDragBehavior(regionsDragSurface, rendererGo.transform, baseRendererRotation, originGo.transform, baseOriginRotation, componentRenderer);

                Submit(_root.Q<Button>("mock-view-result"));
                Submit(_root.Q<Button>("mock-view-details"));
                Submit(_root.Q<Button>("mock-explore-ar"));
                AssertFlowScreen("screen-ar-explore");

                var exploreDragSurface = _root.Q<VisualElement>("explore-ar-drag-surface");
                string[] tabNames = targetId == "WS-03"
                    ? new[] { "mock-tab-whole", "mock-tab-top" }
                    : new[] { "mock-tab-whole", "mock-tab-top", "mock-tab-bottom" };
                foreach (var tabName in tabNames)
                {
                    Submit(_root.Q<Button>(tabName));
                    AssertTwoAxisDragBehavior(exploreDragSurface, rendererGo.transform, baseRendererRotation, originGo.transform, baseOriginRotation, componentRenderer);
                }
            }
            finally
            {
                Object.DestroyImmediate(originGo);
                Object.DestroyImmediate(rendererGo);
            }
        }

        private void AssertTwoAxisDragBehavior(
            VisualElement surface,
            Transform rendererTransform,
            Quaternion baseRendererRotation,
            Transform originTransform,
            Quaternion baseOriginRotation,
            FakeGraphRendererComponent renderer)
        {
            var drawCountBefore = renderer.DrawCallCount;
            var startPos = new Vector2(150f, 150f);

            // 1. Pure horizontal drag -> rotates ONLY around local Oy (Vector3.up)
            DispatchPointerDown(surface, startPos);
            DispatchPointerMove(surface, startPos + new Vector2(80f, 0f));
            var relHorizontal = Quaternion.Inverse(baseRendererRotation) * rendererTransform.localRotation;
            var expectedHorizontal = Quaternion.AngleAxis(_controller.DragYawDegrees, Vector3.up);
            Assert.That(_controller.DragPitchDegrees, Is.EqualTo(0f));
            Assert.That(_controller.DragYawDegrees, Is.Not.EqualTo(0f));
            Assert.That(Quaternion.Angle(relHorizontal, expectedHorizontal), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(relHorizontal * Vector3.up, Vector3.up), Is.LessThan(0.0001f));
            Assert.That(Quaternion.Angle(originTransform.localRotation, baseOriginRotation), Is.LessThan(0.001f));
            DispatchPointerUp(surface, startPos + new Vector2(80f, 0f));
            _controller.StepDragReturn(0.5f);
            Assert.That(Quaternion.Angle(rendererTransform.localRotation, baseRendererRotation), Is.LessThan(0.001f));

            // 2. Pure vertical drag -> rotates ONLY around local Ox (Vector3.right); release via cancel
            DispatchPointerDown(surface, startPos);
            DispatchPointerMove(surface, startPos + new Vector2(0f, 60f));
            var relVertical = Quaternion.Inverse(baseRendererRotation) * rendererTransform.localRotation;
            var expectedVertical = Quaternion.AngleAxis(_controller.DragPitchDegrees, Vector3.right);
            Assert.That(_controller.DragYawDegrees, Is.EqualTo(0f));
            Assert.That(_controller.DragPitchDegrees, Is.Not.EqualTo(0f));
            Assert.That(Quaternion.Angle(relVertical, expectedVertical), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(relVertical * Vector3.right, Vector3.right), Is.LessThan(0.0001f));
            Assert.That(Quaternion.Angle(originTransform.localRotation, baseOriginRotation), Is.LessThan(0.001f));
            DispatchPointerCancel(surface, startPos + new Vector2(0f, 60f));
            _controller.StepDragReturn(0.5f);
            Assert.That(Quaternion.Angle(rendererTransform.localRotation, baseRendererRotation), Is.LessThan(0.001f));

            // 3. Diagonal drag -> combines local Oy * local Ox
            DispatchPointerDown(surface, startPos);
            DispatchPointerMove(surface, startPos + new Vector2(80f, 60f));
            var relDiagonal = Quaternion.Inverse(baseRendererRotation) * rendererTransform.localRotation;
            var expectedDiagonal =
                Quaternion.AngleAxis(_controller.DragYawDegrees, Vector3.up) *
                Quaternion.AngleAxis(_controller.DragPitchDegrees, Vector3.right);
            Assert.That(_controller.DragYawDegrees, Is.Not.EqualTo(0f));
            Assert.That(_controller.DragPitchDegrees, Is.Not.EqualTo(0f));
            Assert.That(Quaternion.Angle(relDiagonal, expectedDiagonal), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(relDiagonal * Vector3.up, Vector3.up), Is.GreaterThan(0.01f));
            Assert.That(Vector3.Distance(relDiagonal * Vector3.right, Vector3.right), Is.GreaterThan(0.01f));
            Assert.That(Quaternion.Angle(originTransform.localRotation, baseOriginRotation), Is.LessThan(0.001f));
            Assert.That(renderer.DrawCallCount, Is.EqualTo(drawCountBefore));
            DispatchPointerUp(surface, startPos + new Vector2(80f, 60f));
            _controller.StepDragReturn(0.5f);
            Assert.That(Quaternion.Angle(rendererTransform.localRotation, baseRendererRotation), Is.LessThan(0.001f));
        }

        private static void DispatchPointerDown(VisualElement target, Vector2 position)
        {
            using var evt = PointerDownEvent.GetPooled(new Event
            {
                type = EventType.MouseDown,
                mousePosition = position,
                button = 0
            });
            evt.target = target;
            target.SendEvent(evt);
        }

        private static void DispatchPointerMove(VisualElement target, Vector2 position)
        {
            using var evt = PointerMoveEvent.GetPooled(new Event
            {
                type = EventType.MouseDrag,
                mousePosition = position,
                button = 0
            });
            evt.target = target;
            target.SendEvent(evt);
        }

        private static void DispatchPointerUp(VisualElement target, Vector2 position)
        {
            using var evt = PointerUpEvent.GetPooled(new Event
            {
                type = EventType.MouseUp,
                mousePosition = position,
                button = 0
            });
            evt.target = target;
            target.SendEvent(evt);
        }

        [TestCase("mock-lesson-1", "WS-01")]
        [TestCase("mock-lesson-2", "WS-02")]
        [TestCase("mock-lesson-3", "WS-03")]
        public void ArPinchZoom_ScalesModelAroundCenter_ReanchorsSingleFinger_PersistsUntilLeaveOrLessonChange(
            string lessonButtonName, string targetId)
        {
            var originGo = new GameObject("TestTargetOrigin_Pinch");
            var rendererGo = new GameObject("TestGraphRenderer_Pinch");
            try
            {
                var baseOriginPos = new Vector3(1f, 2f, 3f);
                var baseOriginRot = Quaternion.Euler(10f, -20f, 5f);
                var baseOriginScale = Vector3.one;
                originGo.transform.SetLocalPositionAndRotation(baseOriginPos, baseOriginRot);
                originGo.transform.localScale = baseOriginScale;

                var baseRendererPos = new Vector3(0.25f, 0.5f, -0.1f);
                var baseRendererRot = Quaternion.Euler(15f, -25f, 8f);
                var baseRendererScale = new Vector3(0.8f, 0.8f, 0.8f);
                rendererGo.transform.SetLocalPositionAndRotation(baseRendererPos, baseRendererRot);
                rendererGo.transform.localScale = baseRendererScale;

                var realTransformOrigin = new FakeTransformTargetOrigin(originGo.transform) { TargetId = targetId, IsTracked = true };
                var componentRenderer = rendererGo.AddComponent<FakeGraphRendererComponent>();
                _controller.SetDependencies(realTransformOrigin, componentRenderer);

                NavigateThroughScanToRegions(lessonButtonName);
                AssertSurfacePinchBehavior(
                    _root.Q<VisualElement>("regions-ar-drag-surface"),
                    rendererGo.transform,
                    baseRendererPos,
                    baseRendererRot,
                    baseRendererScale,
                    originGo.transform,
                    baseOriginPos,
                    baseOriginRot,
                    baseOriginScale,
                    componentRenderer);

                // Leaving regions resets zoom back to 1f
                Submit(_root.Q<Button>("mock-view-result"));
                Assert.That(_controller.ArZoomScale, Is.EqualTo(1f).Within(0.001f));
                Assert.That(Vector3.Distance(rendererGo.transform.localScale, baseRendererScale), Is.LessThan(0.001f));

                Submit(_root.Q<Button>("mock-view-details"));
                Submit(_root.Q<Button>("mock-explore-ar"));
                AssertFlowScreen("screen-ar-explore");

                var exploreDragSurface = _root.Q<VisualElement>("explore-ar-drag-surface");
                string[] tabNames = targetId == "WS-03"
                    ? new[] { "mock-tab-whole", "mock-tab-top" }
                    : new[] { "mock-tab-whole", "mock-tab-top", "mock-tab-bottom" };
                foreach (var tabName in tabNames)
                {
                    Submit(_root.Q<Button>(tabName));
                    AssertSurfacePinchBehavior(
                        exploreDragSurface,
                        rendererGo.transform,
                        baseRendererPos,
                        baseRendererRot,
                        baseRendererScale,
                        originGo.transform,
                        baseOriginPos,
                        baseOriginRot,
                        baseOriginScale,
                        componentRenderer);
                }

                // Leaving explore screen resets zoom
                Submit(_root.Q<Button>("mock-back-explore"));
                Assert.That(_controller.ArZoomScale, Is.EqualTo(1f).Within(0.001f));
                Assert.That(Vector3.Distance(rendererGo.transform.localScale, baseRendererScale), Is.LessThan(0.001f));

                // Re-enter explore, zoom in, then change lesson -> resets zoom
                Submit(_root.Q<Button>("mock-explore-ar"));
                DispatchTouchDown(exploreDragSurface, 0, new Vector2(120f, 150f));
                DispatchTouchDown(exploreDragSurface, 1, new Vector2(220f, 150f));
                DispatchTouchMove(exploreDragSurface, 1, new Vector2(320f, 150f));
                DispatchTouchUp(exploreDragSurface, 1, new Vector2(320f, 150f));
                DispatchTouchUp(exploreDragSurface, 0, new Vector2(120f, 150f));
                Assert.That(_controller.ArZoomScale, Is.GreaterThan(1.5f));

                Submit(_root.Q<Button>("mock-lesson-2"));
                Assert.That(_controller.ArZoomScale, Is.EqualTo(1f).Within(0.001f));
                Assert.That(Vector3.Distance(rendererGo.transform.localScale, baseRendererScale), Is.LessThan(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(originGo);
                Object.DestroyImmediate(rendererGo);
            }
        }

        [Test]
        public void ArWheelZoom_WorksInEditor_ClampsLimits_AndResetsOnLeaveScreen()
        {
            var originGo = new GameObject("TestTargetOrigin_Wheel");
            var rendererGo = new GameObject("TestGraphRenderer_Wheel");
            try
            {
                var baseRendererScale = new Vector3(1.2f, 1.2f, 1.2f);
                rendererGo.transform.localScale = baseRendererScale;

                var realTransformOrigin = new FakeTransformTargetOrigin(originGo.transform) { TargetId = "WS-01", IsTracked = true };
                var componentRenderer = rendererGo.AddComponent<FakeGraphRendererComponent>();
                _controller.SetDependencies(realTransformOrigin, componentRenderer);

                NavigateThroughScanToRegions("mock-lesson-1");
                Submit(_root.Q<Button>("mock-view-result"));
                Submit(_root.Q<Button>("mock-view-details"));
                Submit(_root.Q<Button>("mock-explore-ar"));

                var exploreDragSurface = _root.Q<VisualElement>("explore-ar-drag-surface");
                DispatchWheel(exploreDragSurface, -3f);
                Assert.That(_controller.ArZoomScale, Is.GreaterThan(1f));
                Assert.That(Vector3.Distance(rendererGo.transform.localScale, baseRendererScale * _controller.ArZoomScale), Is.LessThan(0.001f));
                Assert.That(originGo.transform.localScale, Is.EqualTo(Vector3.one));

                for (var i = 0; i < 20; i++) DispatchWheel(exploreDragSurface, -5f);
                Assert.That(_controller.ArZoomScale, Is.EqualTo(2.5f).Within(0.001f));

                for (var i = 0; i < 40; i++) DispatchWheel(exploreDragSurface, 5f);
                Assert.That(_controller.ArZoomScale, Is.EqualTo(0.5f).Within(0.001f));

                Submit(_root.Q<Button>("mock-back-explore"));
                Assert.That(_controller.ArZoomScale, Is.EqualTo(1f).Within(0.001f));
                Assert.That(Vector3.Distance(rendererGo.transform.localScale, baseRendererScale), Is.LessThan(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(originGo);
                Object.DestroyImmediate(rendererGo);
            }
        }

        private void AssertSurfacePinchBehavior(
            VisualElement surface,
            Transform rendererTransform,
            Vector3 baseRendererPos,
            Quaternion baseRendererRot,
            Vector3 baseRendererScale,
            Transform originTransform,
            Vector3 baseOriginPos,
            Quaternion baseOriginRot,
            Vector3 baseOriginScale,
            FakeGraphRendererComponent renderer)
        {
            var drawCountBefore = renderer.DrawCallCount;
            var initialZoom = _controller.ArZoomScale;

            // Start finger 0, then finger 1 -> enters pinch, pauses rotation
            DispatchTouchDown(surface, 0, new Vector2(100f, 150f));
            Assert.That(_controller.IsDraggingArModel, Is.True);
            DispatchTouchDown(surface, 1, new Vector2(200f, 150f));
            Assert.That(_controller.IsPinchingArModel, Is.True);
            Assert.That(_controller.IsDraggingArModel, Is.False);

            // Spread 2x (distance 100 -> 200) -> zooms in to 2x (clamped <= 2.5)
            DispatchTouchMove(surface, 1, new Vector2(300f, 150f));
            var expectedSpreadZoom = Mathf.Clamp(initialZoom * 2f, 0.5f, 2.5f);
            Assert.That(_controller.ArZoomScale, Is.EqualTo(expectedSpreadZoom).Within(0.01f));
            Assert.That(Vector3.Distance(rendererTransform.localScale, baseRendererScale * _controller.ArZoomScale), Is.LessThan(0.001f));
            Assert.That(rendererTransform.localPosition, Is.EqualTo(baseRendererPos));
            Assert.That(Quaternion.Angle(rendererTransform.localRotation, baseRendererRot), Is.LessThan(0.001f));

            // Extreme spread clamps at 2.5
            DispatchTouchMove(surface, 1, new Vector2(900f, 150f));
            Assert.That(_controller.ArZoomScale, Is.EqualTo(2.5f).Within(0.001f));

            // Pinch very close clamps at 0.5
            DispatchTouchMove(surface, 1, new Vector2(115f, 150f));
            Assert.That(_controller.ArZoomScale, Is.EqualTo(0.5f).Within(0.001f));

            // Spread to ~1.5x initial distance and lift finger 0 -> exits pinch, keeps zoom, reanchors 1-finger drag without jump
            DispatchTouchMove(surface, 1, new Vector2(175f, 150f));
            var zoomBeforeRelease = _controller.ArZoomScale;
            var rotBeforeRelease = rendererTransform.localRotation;
            DispatchTouchUp(surface, 0, new Vector2(100f, 150f));
            Assert.That(_controller.IsPinchingArModel, Is.False);
            Assert.That(_controller.IsDraggingArModel, Is.True);
            Assert.That(_controller.ArZoomScale, Is.EqualTo(zoomBeforeRelease).Within(0.001f));
            Assert.That(Quaternion.Angle(rendererTransform.localRotation, rotBeforeRelease), Is.LessThan(0.001f));

            // Moving remaining finger 1 rotates normally while preserving zoom
            DispatchTouchMove(surface, 1, new Vector2(235f, 150f));
            Assert.That(Quaternion.Angle(rendererTransform.localRotation, baseRendererRot), Is.GreaterThan(1f));
            Assert.That(_controller.ArZoomScale, Is.EqualTo(zoomBeforeRelease).Within(0.001f));

            // Lift finger 1 -> rotation returns to base pose, zoom scale stays preserved
            DispatchTouchUp(surface, 1, new Vector2(235f, 150f));
            _controller.StepDragReturn(0.5f);
            Assert.That(Quaternion.Angle(rendererTransform.localRotation, baseRendererRot), Is.LessThan(0.001f));
            Assert.That(_controller.ArZoomScale, Is.EqualTo(zoomBeforeRelease).Within(0.001f));
            Assert.That(Vector3.Distance(rendererTransform.localScale, baseRendererScale * zoomBeforeRelease), Is.LessThan(0.001f));

            // OriginTransform and DrawCallCount remain completely untouched
            Assert.That(originTransform.localPosition, Is.EqualTo(baseOriginPos));
            Assert.That(Quaternion.Angle(originTransform.localRotation, baseOriginRot), Is.LessThan(0.001f));
            Assert.That(originTransform.localScale, Is.EqualTo(baseOriginScale));
            Assert.That(renderer.DrawCallCount, Is.EqualTo(drawCountBefore));
        }

        private static void DispatchTouchDown(VisualElement target, int fingerId, Vector2 position)
        {
            var touch = new Touch { fingerId = fingerId, position = position, phase = TouchPhase.Began };
            using var evt = PointerDownEvent.GetPooled(touch);
            evt.target = target;
            target.SendEvent(evt);
        }

        private static void DispatchTouchMove(VisualElement target, int fingerId, Vector2 position)
        {
            var touch = new Touch { fingerId = fingerId, position = position, phase = TouchPhase.Moved };
            using var evt = PointerMoveEvent.GetPooled(touch);
            evt.target = target;
            target.SendEvent(evt);
        }

        private static void DispatchTouchUp(VisualElement target, int fingerId, Vector2 position)
        {
            var touch = new Touch { fingerId = fingerId, position = position, phase = TouchPhase.Ended };
            using var evt = PointerUpEvent.GetPooled(touch);
            evt.target = target;
            target.SendEvent(evt);
        }

        private static void DispatchWheel(VisualElement target, float deltaY)
        {
            using var evt = WheelEvent.GetPooled(new Event
            {
                type = EventType.ScrollWheel,
                delta = new Vector2(0f, deltaY)
            });
            evt.target = target;
            target.SendEvent(evt);
        }

        private static void DispatchPointerCancel(VisualElement target, Vector2 position)
        {
            using var evt = PointerCancelEvent.GetPooled(new Event
            {
                type = EventType.MouseUp,
                mousePosition = position,
                button = 0
            });
            evt.target = target;
            target.SendEvent(evt);
        }

        [Test]
        public void HotspotMarkers_RenderPerLessonKindsAndTags_OnRegionsAndExploreScreens()
        {
            var spaceObject = new GameObject("HotspotMarkersSpace");
            var cameraObject = new GameObject("HotspotMarkersCamera");
            var previousMainCameras = new List<(Camera camera, bool wasEnabled)>();
            try
            {
                foreach (var existingCamera in Object.FindObjectsByType<Camera>())
                {
                    if (existingCamera.CompareTag("MainCamera"))
                    {
                        previousMainCameras.Add((existingCamera, existingCamera.enabled));
                        existingCamera.enabled = false;
                    }
                }

                var camera = cameraObject.AddComponent<Camera>();
                cameraObject.tag = "MainCamera";
                cameraObject.transform.position = new Vector3(1.5f, 0f, -10f);
                _graphRenderer.Space = spaceObject.transform;

                var cases = new[]
                {
                    new
                    {
                        LessonButton = "mock-lesson-1",
                        TargetId = "WS-01",
                        Hotspots = new[]
                        {
                            new HotspotInfo(HotspotKind.Curve, new Vector3(Mathf.PI, 0f, 0f), "sin(x)", float.NaN),
                            new HotspotInfo(HotspotKind.LowerBound, new Vector3(0f, 0f, 0f), null, 0f),
                            new HotspotInfo(HotspotKind.UpperBound, new Vector3(Mathf.PI * 2f, 0f, 0f), null, Mathf.PI * 2f)
                        },
                        ExpectedClasses = new[] { "hotspot-marker--curve", "hotspot-marker--bound", "hotspot-marker--bound" }
                    },
                    new
                    {
                        LessonButton = "mock-lesson-2",
                        TargetId = "WS-02",
                        Hotspots = new[]
                        {
                            new HotspotInfo(HotspotKind.Curve, new Vector3(1f, 0f, 1f), "2*x-x^2", float.NaN),
                            new HotspotInfo(HotspotKind.LowerBound, new Vector3(0f, 0f, 0f), null, 0f),
                            new HotspotInfo(HotspotKind.UpperBound, new Vector3(2f, 0f, 0f), null, 2f),
                            new HotspotInfo(HotspotKind.OuterRadius, new Vector3(1f, 1f, 0f), null, 1f)
                        },
                        ExpectedClasses = new[] { "hotspot-marker--curve", "hotspot-marker--bound", "hotspot-marker--bound", "hotspot-marker--outer-radius" }
                    },
                    new
                    {
                        LessonButton = "mock-lesson-3",
                        TargetId = "WS-03",
                        Hotspots = new[]
                        {
                            new HotspotInfo(HotspotKind.Curve, new Vector3(0.5f, 0f, Mathf.Sqrt(0.5f)), "sqrt(x)", float.NaN),
                            new HotspotInfo(HotspotKind.LowerCurve, new Vector3(0.5f, 0f, 0.25f), "x^2", float.NaN),
                            new HotspotInfo(HotspotKind.LowerBound, new Vector3(0f, 0f, 0f), null, 0f),
                            new HotspotInfo(HotspotKind.UpperBound, new Vector3(1f, 0f, 0f), null, 1f),
                            new HotspotInfo(HotspotKind.OuterRadius, new Vector3(0.25f, 0.5f, 0f), null, 0.5f),
                            new HotspotInfo(HotspotKind.InnerRadius, new Vector3(0.25f, 0.0625f, 0f), null, 0.0625f)
                        },
                        ExpectedClasses = new[]
                        {
                            "hotspot-marker--curve",
                            "hotspot-marker--lower-curve",
                            "hotspot-marker--bound",
                            "hotspot-marker--bound",
                            "hotspot-marker--outer-radius",
                            "hotspot-marker--inner-radius"
                        }
                    }
                };

                foreach (var testCase in cases)
                {
                    _targetOrigin.TargetId = testCase.TargetId;
                    _targetOrigin.IsTracked = true;
                    _graphRenderer.Hotspots.Clear();
                    _graphRenderer.Hotspots.AddRange(testCase.Hotspots);

                    NavigateThroughScanToRegions(testCase.LessonButton);
                    _controller.SyncHotspotMarkers();
                    AssertOverlayMarkers(
                        _root.Q<VisualElement>("regions-hotspot-overlay"),
                        _root.Q<VisualElement>("explore-hotspot-overlay"),
                        testCase.Hotspots,
                        testCase.ExpectedClasses,
                        spaceObject.transform,
                        camera);

                    Submit(_root.Q<Button>("mock-view-result"));
                    Submit(_root.Q<Button>("mock-view-details"));
                    Submit(_root.Q<Button>("mock-explore-ar"));
                    _controller.SyncHotspotMarkers();
                    AssertOverlayMarkers(
                        _root.Q<VisualElement>("explore-hotspot-overlay"),
                        _root.Q<VisualElement>("regions-hotspot-overlay"),
                        testCase.Hotspots,
                        testCase.ExpectedClasses,
                        spaceObject.transform,
                        camera);
                }
            }
            finally
            {
                foreach (var entry in previousMainCameras)
                {
                    if (entry.camera != null)
                    {
                        entry.camera.enabled = entry.wasEnabled;
                    }
                }

                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(spaceObject);
            }
        }

        [Test]
        public void HotspotMarkers_HighlightOnTap_AndHideWhenTrackingLostOrLeavingScreen()
        {
            var spaceObject = new GameObject("HotspotTapSpace");
            var cameraObject = new GameObject("HotspotTapCamera");
            var previousMainCameras = new List<(Camera camera, bool wasEnabled)>();
            try
            {
                foreach (var existingCamera in Object.FindObjectsByType<Camera>())
                {
                    if (existingCamera.CompareTag("MainCamera"))
                    {
                        previousMainCameras.Add((existingCamera, existingCamera.enabled));
                        existingCamera.enabled = false;
                    }
                }

                var camera = cameraObject.AddComponent<Camera>();
                cameraObject.tag = "MainCamera";
                cameraObject.transform.position = new Vector3(1f, 0f, -10f);
                _graphRenderer.Space = spaceObject.transform;
                var curveHotspot = new HotspotInfo(HotspotKind.Curve, new Vector3(1f, 0f, 0f), "2*x-x^2", float.NaN);
                var boundHotspot = new HotspotInfo(HotspotKind.UpperBound, new Vector3(2f, 0f, 0f), null, 2f);
                _graphRenderer.Hotspots.Add(curveHotspot);
                _graphRenderer.Hotspots.Add(boundHotspot);

                _targetOrigin.TargetId = "WS-02";
                _targetOrigin.IsTracked = true;
                NavigateThroughScanToRegions("mock-lesson-2");
                Submit(_root.Q<Button>("mock-view-result"));
                Submit(_root.Q<Button>("mock-view-details"));
                Submit(_root.Q<Button>("mock-explore-ar"));
                _controller.SyncHotspotMarkers();

                var exploreOverlay = _root.Q<VisualElement>("explore-hotspot-overlay");
                var regionsOverlay = _root.Q<VisualElement>("regions-hotspot-overlay");
                Assert.That(exploreOverlay.ClassListContains("hidden"), Is.False);
                Assert.That(regionsOverlay.ClassListContains("hidden"), Is.True);

                var surface = _root.Q<VisualElement>("explore-ar-drag-surface");
                var curvePanelPos = RuntimePanelUtils.CameraTransformWorldToPanel(
                    _root.panel,
                    spaceObject.transform.TransformPoint(curveHotspot.LocalPosition),
                    camera);
                DispatchPointerDown(surface, curvePanelPos);
                DispatchPointerUp(surface, curvePanelPos);

                var popover = _root.Q("hotspot-popover");
                var popoverText = _root.Q<Label>("hotspot-popover-text");
                Assert.That(popover.ClassListContains("hidden"), Is.False);
                Assert.That(popoverText.text, Does.Contain("y = 2x − x²"));
                Assert.That(_root.Q("feedback-banner").ClassListContains("hidden"), Is.True);
                var markers = exploreOverlay.Query<VisualElement>(className: "hotspot-marker").ToList();
                Assert.That(markers.Count, Is.EqualTo(2));
                Assert.That(markers[0].ClassListContains("hotspot-marker--selected"), Is.True);
                Assert.That(markers[1].ClassListContains("hotspot-marker--selected"), Is.False);

                // Lose tracking -> hide overlay and popover
                _targetOrigin.IsTracked = false;
                _controller.SyncTrackingState();
                Assert.That(exploreOverlay.ClassListContains("hidden"), Is.True);
                Assert.That(popover.ClassListContains("hidden"), Is.True);

                // Regain tracking -> overlay shows again
                _targetOrigin.IsTracked = true;
                _controller.SyncTrackingState();
                Assert.That(exploreOverlay.ClassListContains("hidden"), Is.False);

                // Leave AR screen -> both overlays and popover hidden
                Submit(_root.Q<Button>("mock-back-explore"));
                Submit(_root.Q<Button>("mock-back-details-prev"));
                AssertFlowScreen("screen-result");
                Assert.That(exploreOverlay.ClassListContains("hidden"), Is.True);
                Assert.That(regionsOverlay.ClassListContains("hidden"), Is.True);
                Assert.That(popover.ClassListContains("hidden"), Is.True);
            }
            finally
            {
                foreach (var entry in previousMainCameras)
                {
                    if (entry.camera != null)
                    {
                        entry.camera.enabled = entry.wasEnabled;
                    }
                }

                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(spaceObject);
            }
        }

        [Test]
        public void ScreenTransitions_ClearFeedbackAndHotspotBanner_IncludingExploreCompleteAndTabSwitch()
        {
            var spaceObject = new GameObject("ClearFeedbackSpace");
            var cameraObject = new GameObject("ClearFeedbackCamera");
            var previousMainCameras = new List<(Camera camera, bool wasEnabled)>();
            try
            {
                foreach (var existingCamera in Object.FindObjectsByType<Camera>())
                {
                    if (existingCamera.CompareTag("MainCamera"))
                    {
                        previousMainCameras.Add((existingCamera, existingCamera.enabled));
                        existingCamera.enabled = false;
                    }
                }

                var camera = cameraObject.AddComponent<Camera>();
                cameraObject.tag = "MainCamera";
                cameraObject.transform.position = new Vector3(1f, 0f, -10f);
                _graphRenderer.Space = spaceObject.transform;
                var curveHotspot = new HotspotInfo(HotspotKind.Curve, new Vector3(1f, 0f, 0f), "2*x-x^2", float.NaN);
                _graphRenderer.Hotspots.Add(curveHotspot);

                _targetOrigin.TargetId = "WS-02";
                _targetOrigin.IsTracked = true;
                NavigateThroughScanToRegions("mock-lesson-2");
                _controller.SyncHotspotMarkers();

                var feedbackBanner = _root.Q("feedback-banner");
                var feedbackText = _root.Q<Label>("feedback-text");
                var popover = _root.Q("hotspot-popover");
                var popoverText = _root.Q<Label>("hotspot-popover-text");
                var regionsOverlay = _root.Q<VisualElement>("regions-hotspot-overlay");
                var exploreOverlay = _root.Q<VisualElement>("explore-hotspot-overlay");
                var hotspotPanelPos = RuntimePanelUtils.CameraTransformWorldToPanel(
                    _root.panel,
                    spaceObject.transform.TransformPoint(curveHotspot.LocalPosition),
                    camera);

                // 1. Tap hotspot on regions screen -> popover shown (feedback banner stays hidden)
                var regionsSurface = _root.Q<VisualElement>("regions-ar-drag-surface");
                DispatchPointerDown(regionsSurface, hotspotPanelPos);
                DispatchPointerUp(regionsSurface, hotspotPanelPos);
                Assert.That(popover.ClassListContains("hidden"), Is.False);
                Assert.That(popoverText.text, Is.Not.Empty);
                Assert.That(feedbackBanner.ClassListContains("hidden"), Is.True);

                // 2. Navigate to result screen -> popover cleared & hidden
                Submit(_root.Q<Button>("mock-view-result"));
                AssertFlowScreen("screen-result");
                Assert.That(popover.ClassListContains("hidden"), Is.True);
                Assert.That(popoverText.text, Is.Empty);
                Assert.That(feedbackBanner.ClassListContains("hidden"), Is.True);

                // 3. Enter explore screen & tap hotspot -> popover shown and marker selected
                Submit(_root.Q<Button>("mock-view-details"));
                Submit(_root.Q<Button>("mock-explore-ar"));
                AssertFlowScreen("screen-ar-explore");
                _controller.SyncHotspotMarkers();

                var exploreSurface = _root.Q<VisualElement>("explore-ar-drag-surface");
                DispatchPointerDown(exploreSurface, hotspotPanelPos);
                DispatchPointerUp(exploreSurface, hotspotPanelPos);
                Assert.That(popover.ClassListContains("hidden"), Is.False);
                Assert.That(popoverText.text, Is.Not.Empty);
                var markers = exploreOverlay.Query<VisualElement>(className: "hotspot-marker").ToList();
                Assert.That(markers.Count, Is.EqualTo(1));
                Assert.That(markers[0].ClassListContains("hotspot-marker--selected"), Is.True);

                // 4. Switch explore tab -> hotspot popover cleared & marker deselected
                Submit(_root.Q<Button>("mock-tab-whole"));
                Assert.That(popover.ClassListContains("hidden"), Is.True);
                Assert.That(popoverText.text, Is.Empty);
                Assert.That(markers[0].ClassListContains("hotspot-marker--selected"), Is.False);

                // 5. Tap hotspot again, then complete lesson -> popover, feedback, and overlays cleared
                DispatchPointerDown(exploreSurface, hotspotPanelPos);
                DispatchPointerUp(exploreSurface, hotspotPanelPos);
                Assert.That(popover.ClassListContains("hidden"), Is.False);
                Submit(_root.Q<Button>("mock-back-details"));
                AssertFlowScreen("screen-lesson-select");
                Assert.That(popover.ClassListContains("hidden"), Is.True);
                Assert.That(popoverText.text, Is.Empty);
                Assert.That(feedbackBanner.ClassListContains("hidden"), Is.True);
                Assert.That(feedbackText.text, Is.Empty);
                Assert.That(regionsOverlay.ClassListContains("hidden"), Is.True);
                Assert.That(exploreOverlay.ClassListContains("hidden"), Is.True);

                // 6. Tracking-lost warning on explore screen -> cleared on complete lesson
                _targetOrigin.TargetId = "WS-02";
                _targetOrigin.IsTracked = true;
                NavigateThroughScanToRegions("mock-lesson-2");
                Submit(_root.Q<Button>("mock-view-result"));
                Submit(_root.Q<Button>("mock-view-details"));
                Submit(_root.Q<Button>("mock-explore-ar"));
                _targetOrigin.IsTracked = false;
                _controller.SyncTrackingState();
                Assert.That(feedbackBanner.ClassListContains("hidden"), Is.False);
                Assert.That(feedbackText.text, Does.Contain("Mất dấu"));

                Submit(_root.Q<Button>("mock-back-details"));
                AssertFlowScreen("screen-lesson-select");
                Assert.That(feedbackBanner.ClassListContains("hidden"), Is.True);
                Assert.That(feedbackText.text, Is.Empty);
            }
            finally
            {
                foreach (var entry in previousMainCameras)
                {
                    if (entry.camera != null)
                    {
                        entry.camera.enabled = entry.wasEnabled;
                    }
                }

                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(spaceObject);
            }
        }

        [Test]
        public void HotspotPopover_MovesToTappedPoint_AndDismissesWhenTappingElsewhere()
        {
            var spaceObject = new GameObject("PopoverMoveSpace");
            var cameraObject = new GameObject("PopoverMoveCamera");
            var previousMainCameras = new List<(Camera camera, bool wasEnabled)>();
            try
            {
                foreach (var existingCamera in Object.FindObjectsByType<Camera>())
                {
                    if (existingCamera.CompareTag("MainCamera"))
                    {
                        previousMainCameras.Add((existingCamera, existingCamera.enabled));
                        existingCamera.enabled = false;
                    }
                }

                var camera = cameraObject.AddComponent<Camera>();
                cameraObject.tag = "MainCamera";
                cameraObject.transform.position = new Vector3(1f, 0f, -10f);
                _graphRenderer.Space = spaceObject.transform;

                var hotspot1 = new HotspotInfo(HotspotKind.Curve, new Vector3(-1f, 0f, 0f), "2*x-x^2", float.NaN);
                var hotspot2 = new HotspotInfo(HotspotKind.UpperBound, new Vector3(3f, 0f, 0f), null, 2f);
                _graphRenderer.Hotspots.Add(hotspot1);
                _graphRenderer.Hotspots.Add(hotspot2);

                _targetOrigin.TargetId = "WS-02";
                _targetOrigin.IsTracked = true;
                NavigateThroughScanToRegions("mock-lesson-2");
                Submit(_root.Q<Button>("mock-view-result"));
                Submit(_root.Q<Button>("mock-view-details"));
                Submit(_root.Q<Button>("mock-explore-ar"));
                _controller.SyncHotspotMarkers();

                var exploreOverlay = _root.Q<VisualElement>("explore-hotspot-overlay");
                var exploreSurface = _root.Q<VisualElement>("explore-ar-drag-surface");
                var popover = _root.Q("hotspot-popover");
                var popoverText = _root.Q<Label>("hotspot-popover-text");
                var markers = exploreOverlay.Query<VisualElement>(className: "hotspot-marker").ToList();

                var pos1 = RuntimePanelUtils.CameraTransformWorldToPanel(
                    _root.panel, spaceObject.transform.TransformPoint(hotspot1.LocalPosition), camera);
                var pos2 = RuntimePanelUtils.CameraTransformWorldToPanel(
                    _root.panel, spaceObject.transform.TransformPoint(hotspot2.LocalPosition), camera);

                // 1. Tap hotspot 1 -> popover appears at pos1
                DispatchPointerDown(exploreSurface, pos1);
                DispatchPointerUp(exploreSurface, pos1);
                Assert.That(popover.ClassListContains("hidden"), Is.False);
                Assert.That(popoverText.text, Does.Contain("y = 2x − x²"));
                Assert.That(popover.style.left.value.value, Is.EqualTo(pos1.x).Within(0.5f));
                Assert.That(popover.style.top.value.value, Is.EqualTo(pos1.y).Within(0.5f));
                Assert.That(markers[0].ClassListContains("hotspot-marker--selected"), Is.True);
                Assert.That(markers[1].ClassListContains("hotspot-marker--selected"), Is.False);

                // 2. Tap hotspot 2 -> popover moves to pos2 with hotspot 2 content
                DispatchPointerDown(exploreSurface, pos2);
                DispatchPointerUp(exploreSurface, pos2);
                Assert.That(popover.ClassListContains("hidden"), Is.False);
                Assert.That(popoverText.text, Does.Contain("b = 2"));
                Assert.That(popover.style.left.value.value, Is.EqualTo(pos2.x).Within(0.5f));
                Assert.That(popover.style.top.value.value, Is.EqualTo(pos2.y).Within(0.5f));
                Assert.That(markers[0].ClassListContains("hotspot-marker--selected"), Is.False);
                Assert.That(markers[1].ClassListContains("hotspot-marker--selected"), Is.True);

                // 3. Tap empty AR space far from both hotspots -> popover hides & deselects
                var emptyPos = pos1 + new Vector2(-240f, -240f);
                DispatchPointerDown(exploreSurface, emptyPos);
                DispatchPointerUp(exploreSurface, emptyPos);
                Assert.That(popover.ClassListContains("hidden"), Is.True);
                Assert.That(popoverText.text, Is.Empty);
                Assert.That(markers[0].ClassListContains("hotspot-marker--selected"), Is.False);
                Assert.That(markers[1].ClassListContains("hotspot-marker--selected"), Is.False);

                // 4. Tap hotspot 1 again, then tap non-AR UI element -> popover hides immediately
                DispatchPointerDown(exploreSurface, pos1);
                DispatchPointerUp(exploreSurface, pos1);
                Assert.That(popover.ClassListContains("hidden"), Is.False);
                var note = _root.Q("screen-ar-explore").Q<VisualElement>(className: "hotspot-note");
                DispatchPointerDown(note, new Vector2(20f, 20f));
                Assert.That(popover.ClassListContains("hidden"), Is.True);
                Assert.That(popoverText.text, Is.Empty);
                Assert.That(markers[0].ClassListContains("hotspot-marker--selected"), Is.False);

                // 5. Tap hotspot 1 again, then start dragging (> 20px) -> popover hides automatically
                DispatchPointerDown(exploreSurface, pos1);
                DispatchPointerUp(exploreSurface, pos1);
                Assert.That(popover.ClassListContains("hidden"), Is.False);
                DispatchPointerDown(exploreSurface, pos1);
                DispatchPointerMove(exploreSurface, pos1 + new Vector2(40f, 0f));
                Assert.That(popover.ClassListContains("hidden"), Is.True);
                Assert.That(popoverText.text, Is.Empty);
                DispatchPointerUp(exploreSurface, pos1 + new Vector2(40f, 0f));
            }
            finally
            {
                foreach (var entry in previousMainCameras)
                {
                    if (entry.camera != null)
                    {
                        entry.camera.enabled = entry.wasEnabled;
                    }
                }

                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(spaceObject);
            }
        }

        [TestCase("mock-lesson-1", "WS-01", "WS-03")]
        [TestCase("mock-lesson-2", "WS-02", "WS-01")]
        [TestCase("mock-lesson-3", "WS-03", "WS-01")]
        public void GraphDisplay_WhenSelectedIsExtendedAndAnotherWorksheetIsDirect_HidesGraphAndWarns_ThenRecovers(
            string lessonButton, string targetId, string otherDirectId)
        {
            var originGo = new GameObject("SwitchOrigin_" + targetId);
            try
            {
                var tracking = new FakeWorksheetTracking
                {
                    ResolvedId = targetId,
                    State = WorksheetTrackingState.Direct,
                    Origin = originGo.transform,
                    InViewport = true,
                    LastDirectTime = 1f,
                    OtherDirectId = null
                };
                _controller.SetDependencies(tracking, _graphRenderer);

                NavigateThroughScanToRegions(lessonButton);
                Submit(_root.Q<Button>("mock-view-result"));
                Submit(_root.Q<Button>("mock-view-details"));
                Submit(_root.Q<Button>("mock-explore-ar"));
                AssertFlowScreen("screen-ar-explore");
                Assert.That(_controller.IsGraphVisible, Is.True);
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));

                // Selected marker drops to Extended (still in viewport) while another marker is Direct.
                tracking.State = WorksheetTrackingState.Extended;
                tracking.InViewport = true;
                tracking.OtherDirectId = otherDirectId;
                _controller.SyncTrackingState();

                Assert.That(_controller.IsGraphVisible, Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.False);
                Assert.That(_graphRenderer.Layers[GraphLayer.Curve], Is.False);
                Assert.That(_root.Q("feedback-banner").ClassListContains("hidden"), Is.False);
                Assert.That(_root.Q<Label>("feedback-text").text, Does.Contain("Mất dấu phiếu bài tập"));
                Assert.That(_root.Q<Label>("feedback-text").text, Does.Not.Contain("Đang thấy"));

                // Camera returns to the selected worksheet directly -> clears warning and restores graph without redraw.
                tracking.State = WorksheetTrackingState.Direct;
                tracking.OtherDirectId = null;
                _controller.SyncTrackingState();

                Assert.That(_controller.IsGraphVisible, Is.True);
                Assert.That(_graphRenderer.Layers[GraphLayer.Solid], Is.True);
                Assert.That(_root.Q("feedback-banner").ClassListContains("hidden"), Is.True);
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(originGo);
            }
        }

        [Test]
        public void SwitchingLesson_FromWs03ToWs01_ClearsWs03GraphAndStatus_AndDrawsWs01()
        {
            var ws03OriginGo = new GameObject("Switch_WS03");
            var ws01OriginGo = new GameObject("Switch_WS01");
            try
            {
                var tracking = new FakeWorksheetTracking
                {
                    ResolvedId = "WS-03",
                    State = WorksheetTrackingState.Direct,
                    Origin = ws03OriginGo.transform,
                    InViewport = true,
                    LastDirectTime = 1f
                };
                _controller.SetDependencies(tracking, _graphRenderer);

                // Scan WS-03 successfully -> observe screen displays WS-03 graph.
                Submit(_root.Q<Button>("mock-lesson-3"));
                Submit(_root.Q<Button>("mock-start-lesson"));
                Submit(_root.Q<Button>("mock-q1-a"));
                Submit(_root.Q<Button>("mock-next-q1"));
                Submit(_root.Q<Button>("mock-q2-a"));
                Submit(_root.Q<Button>("mock-next-q2"));
                Submit(_root.Q<Button>("mock-q3-a"));
                Submit(_root.Q<Button>("mock-finish-prediction"));
                Submit(_root.Q<Button>("mock-scan-continue"));
                AssertFlowScreen("screen-observe-graph");
                Assert.That(_graphRenderer.LastExpression, Is.EqualTo("sqrt(x)"));
                Assert.That(_graphRenderer.LastLowerExpression, Is.EqualTo("x^2"));
                Assert.That(_controller.IsGraphVisible, Is.True);

                // Go back to lesson select and switch to WS-01.
                Submit(_root.Q<Button>("mock-back-graph"));
                Submit(_root.Q<Button>("mock-back-scan"));
                Submit(_root.Q<Button>("mock-back-predict-3"));
                Submit(_root.Q<Button>("mock-back-predict-2"));
                Submit(_root.Q<Button>("mock-back-predict-1"));
                AssertFlowScreen("screen-lesson-select");

                // Simulate WS-03 still seen directly while user starts WS-01.
                tracking.ResolvedId = "WS-03";
                tracking.State = WorksheetTrackingState.Direct;
                tracking.Origin = ws03OriginGo.transform;
                tracking.OtherDirectId = "WS-03";

                Submit(_root.Q<Button>("mock-lesson-1"));
                Assert.That(_controller.SelectedWorksheetId, Is.EqualTo("WS-01"));
                Assert.That(_controller.IsGraphVisible, Is.False);
                Assert.That(_graphRenderer.ClearCallCount, Is.GreaterThanOrEqualTo(1));

                Submit(_root.Q<Button>("mock-start-lesson"));
                Submit(_root.Q<Button>("mock-q1-a"));
                Submit(_root.Q<Button>("mock-next-q1"));
                Submit(_root.Q<Button>("mock-q2-a"));
                Submit(_root.Q<Button>("mock-next-q2"));
                Submit(_root.Q<Button>("mock-q3-a"));
                Submit(_root.Q<Button>("mock-finish-prediction"));
                AssertFlowScreen("screen-scan-worksheet");

                var scanStatus = _root.Q<Label>("scan-status-text").text;
                Assert.That(scanStatus, Does.Contain("WS-01"));
                Assert.That(scanStatus, Does.Not.Contain("Đã nhận diện marker WS-03"));

                // Pressing scan while only WS-03 is Direct must NOT draw WS-01 and must warn about WS-03.
                var drawCountBefore = _graphRenderer.DrawCallCount;
                Submit(_root.Q<Button>("mock-scan-continue"));
                AssertFlowScreen("screen-scan-worksheet");
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(drawCountBefore));
                Assert.That(_root.Q<Label>("feedback-text").text, Does.Contain("Chưa nhận diện WS-01"));
                Assert.That(_root.Q<Label>("feedback-text").text, Does.Not.Contain("Đang thấy WS-03"));

                // Move camera to WS-01 -> draws sin(x) on WS-01 origin and enters WS-01 observe screen.
                tracking.ResolvedId = "WS-01";
                tracking.State = WorksheetTrackingState.Direct;
                tracking.Origin = ws01OriginGo.transform;
                tracking.OtherDirectId = null;
                _controller.SyncTrackingState();

                AssertFlowScreen("screen-observe-graph");
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(drawCountBefore + 1));
                Assert.That(_graphRenderer.LastExpression, Is.EqualTo("sin(x)"));
                Assert.That(_graphRenderer.LastLowerExpression, Is.Null);
                Assert.That(_graphRenderer.LastDrawParent, Is.EqualTo(ws01OriginGo.transform));
                Assert.That(_controller.IsGraphVisible, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(ws03OriginGo);
                Object.DestroyImmediate(ws01OriginGo);
            }
        }

        [Test]
        public void DirectConfirmDelay_OnScanAndGraphScreens_RequiresContinuousTenthSecond()
        {
            var originGo = new GameObject("WS01Origin");
            try
            {
                var tracking = new FakeWorksheetTracking
                {
                    ResolvedId = "WS-01",
                    State = WorksheetTrackingState.Lost,
                    Origin = originGo.transform,
                    InViewport = false
                };
                _controller.SetDependencies(tracking, _graphRenderer);
                Assert.That(_controller.DirectConfirmDelaySeconds, Is.EqualTo(0.1f).Within(1e-5f));

                Submit(_root.Q<Button>("mock-lesson-1"));
                Submit(_root.Q<Button>("mock-start-lesson"));
                Submit(_root.Q<Button>("mock-q1-b"));
                Submit(_root.Q<Button>("mock-next-q1"));
                Submit(_root.Q<Button>("mock-q2-d"));
                Submit(_root.Q<Button>("mock-next-q2"));
                Submit(_root.Q<Button>("mock-q3-a"));
                Submit(_root.Q<Button>("mock-finish-prediction"));
                Submit(_root.Q<Button>("mock-scan-continue"));
                AssertFlowScreen("screen-scan-worksheet");

                tracking.State = WorksheetTrackingState.Direct;
                tracking.InViewport = true;
                _controller.SyncTrackingState(1.00f, applyConfirmDelay: true);
                AssertFlowScreen("screen-scan-worksheet");
                Assert.That(_graphRenderer.DrawCallCount, Is.Zero);

                _controller.SyncTrackingState(1.05f, applyConfirmDelay: true);
                _controller.SyncTrackingState(1.09f, applyConfirmDelay: true);
                AssertFlowScreen("screen-scan-worksheet");
                Assert.That(_graphRenderer.DrawCallCount, Is.Zero);

                _controller.SyncTrackingState(1.10f, applyConfirmDelay: true);
                AssertFlowScreen("screen-observe-graph");
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
                Assert.That(_controller.IsGraphVisible, Is.True);

                // Dropping out of Direct hides graph immediately.
                tracking.State = WorksheetTrackingState.Lost;
                _controller.SyncTrackingState(2.00f, applyConfirmDelay: true);
                Assert.That(_controller.IsGraphVisible, Is.False);

                // Brief glitch resets confirmation timer.
                tracking.State = WorksheetTrackingState.Direct;
                _controller.SyncTrackingState(2.05f, applyConfirmDelay: true);
                Assert.That(_controller.IsGraphVisible, Is.False);

                tracking.State = WorksheetTrackingState.Lost;
                _controller.SyncTrackingState(2.08f, applyConfirmDelay: true);
                Assert.That(_controller.IsGraphVisible, Is.False);

                tracking.State = WorksheetTrackingState.Direct;
                _controller.SyncTrackingState(2.10f, applyConfirmDelay: true);
                _controller.SyncTrackingState(2.19f, applyConfirmDelay: true);
                Assert.That(_controller.IsGraphVisible, Is.False);

                _controller.SyncTrackingState(2.20f, applyConfirmDelay: true);
                Assert.That(_controller.IsGraphVisible, Is.True);
                Assert.That(_graphRenderer.DrawCallCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(originGo);
            }
        }

        [Test]
        public void PredictionQuestions1And3_ShowMatchingLessonPlotIllustration_ForAllThreeLessons()
        {
            var cases = new[]
            {
                new
                {
                    Button = "mock-lesson-1",
                    ExpectedEquation = "y = sin x",
                    ShowSin = true,
                    ShowParabola = false,
                    ShowTwoCurves = false,
                    ExpectedCaptionPart = "(π, 0)",
                    ForbidPi = false
                },
                new
                {
                    Button = "mock-lesson-2",
                    ExpectedEquation = "y = 2x-x²",
                    ShowSin = false,
                    ShowParabola = true,
                    ShowTwoCurves = false,
                    ExpectedCaptionPart = "2x − x²",
                    ForbidPi = true
                },
                new
                {
                    Button = "mock-lesson-3",
                    ExpectedEquation = "y = √x và y = x²",
                    ShowSin = false,
                    ShowParabola = false,
                    ShowTwoCurves = true,
                    ExpectedCaptionPart = "√x và y = x²",
                    ForbidPi = true
                }
            };

            var screenSpecs = new[]
            {
                new { Name = "screen-predict-1", Prefix = "q1-" },
                new { Name = "screen-predict-2", Prefix = string.Empty },
                new { Name = "screen-predict-3", Prefix = "q3-" }
            };

            foreach (var lessonCase in cases)
            {
                Submit(_root.Q<Button>(lessonCase.Button));
                foreach (var screenSpec in screenSpecs)
                {
                    var screen = _root.Q<VisualElement>(screenSpec.Name);
                    Assert.That(screen.Q<VisualElement>(screenSpec.Prefix + "ws01-sin-plot").ClassListContains("hidden"),
                        Is.EqualTo(!lessonCase.ShowSin), $"{lessonCase.Button} {screenSpec.Name} sin");
                    Assert.That(screen.Q<VisualElement>(screenSpec.Prefix + "ws02-parabola-plot").ClassListContains("hidden"),
                        Is.EqualTo(!lessonCase.ShowParabola), $"{lessonCase.Button} {screenSpec.Name} parabola");
                    Assert.That(screen.Q<VisualElement>(screenSpec.Prefix + "ws03-two-curves-plot").ClassListContains("hidden"),
                        Is.EqualTo(!lessonCase.ShowTwoCurves), $"{lessonCase.Button} {screenSpec.Name} two-curves");

                    Assert.That(screen.Q<Label>(className: "graph-equation").text, Is.EqualTo(lessonCase.ExpectedEquation));
                    var caption = screen.Q<Label>(className: "graph-caption").text;
                    Assert.That(caption, Does.Contain(lessonCase.ExpectedCaptionPart));
                    if (lessonCase.ForbidPi)
                    {
                        Assert.That(caption, Does.Not.Contain("π"));
                    }
                }
            }
        }

        [Test]
        public void ExploreTabs_UpdatePedagogicalModeNote_ForAreaSolidAndDisks()
        {
            const string areaNote = "Quan sát miền phẳng giới hạn trên [a; b] để xác định cận tích phân và vị trí đồ thị so với trục Ox.";
            const string solidNote = "Mỗi lát cắt vuông góc Ox là hình tròn (hoặc vành khăn); thể tích bằng tích phân diện tích mặt cắt S(x).";
            const string disksNote = "Kéo thanh trượt tăng số đĩa n để thấy tổng thể tích các hình trụ mỏng tiến dần tới thể tích khối tròn xoay.";

            var noteLabel = _root.Q<Label>("explore-mode-note");
            Assert.That(noteLabel, Is.Not.Null);
            Assert.That(noteLabel.text, Does.Not.Contain("Chạm gần đường cong"));

            // WS-01 and WS-02 support all 3 tabs.
            foreach (var spec in new[] { ("mock-lesson-1", "WS-01"), ("mock-lesson-2", "WS-02") })
            {
                _targetOrigin.TargetId = spec.Item2;
                _targetOrigin.IsTracked = true;
                NavigateThroughScanToRegions(spec.Item1);
                Submit(_root.Q<Button>("mock-view-result"));
                Submit(_root.Q<Button>("mock-view-details"));
                Submit(_root.Q<Button>("mock-explore-ar"));
                AssertFlowScreen("screen-ar-explore");

                Assert.That(noteLabel.text, Is.EqualTo(solidNote));

                Submit(_root.Q<Button>("mock-tab-whole"));
                Assert.That(noteLabel.text, Is.EqualTo(areaNote));

                Submit(_root.Q<Button>("mock-tab-bottom"));
                Assert.That(noteLabel.text, Is.EqualTo(disksNote));

                Submit(_root.Q<Button>("mock-tab-top"));
                Assert.That(noteLabel.text, Is.EqualTo(solidNote));

                Submit(_root.Q<Button>("mock-back-details"));
            }

            // WS-03 hides Disks tab and switches cleanly between Area and Solid notes.
            _targetOrigin.TargetId = "WS-03";
            _targetOrigin.IsTracked = true;
            NavigateThroughScanToRegions("mock-lesson-3");
            Submit(_root.Q<Button>("mock-view-result"));
            Submit(_root.Q<Button>("mock-view-details"));
            Submit(_root.Q<Button>("mock-explore-ar"));
            AssertFlowScreen("screen-ar-explore");

            Assert.That(noteLabel.text, Is.EqualTo(solidNote));
            Submit(_root.Q<Button>("mock-tab-whole"));
            Assert.That(noteLabel.text, Is.EqualTo(areaNote));
            Submit(_root.Q<Button>("mock-tab-top"));
            Assert.That(noteLabel.text, Is.EqualTo(solidNote));
        }

        private void AssertOverlayMarkers(
            VisualElement activeOverlay,
            VisualElement inactiveOverlay,
            HotspotInfo[] expectedHotspots,
            string[] expectedClasses,
            Transform space,
            Camera camera)
        {
            Assert.That(activeOverlay.ClassListContains("hidden"), Is.False);
            Assert.That(inactiveOverlay.ClassListContains("hidden"), Is.True);
            Assert.That(_root.Q("hotspot-popover").ClassListContains("hidden"), Is.True);

            var markers = activeOverlay.Query<VisualElement>(className: "hotspot-marker").ToList();
            Assert.That(markers.Count, Is.EqualTo(expectedHotspots.Length));

            for (var i = 0; i < expectedHotspots.Length; i++)
            {
                var marker = markers[i];
                Assert.That(marker.ClassListContains("hidden"), Is.False);
                Assert.That(marker.ClassListContains(expectedClasses[i]), Is.True);
                Assert.That(marker.pickingMode, Is.EqualTo(PickingMode.Ignore));

                var ring = marker.Q<VisualElement>(className: "hotspot-marker-ring");
                var dot = marker.Q<VisualElement>(className: "hotspot-marker-dot");
                Assert.That(ring, Is.Not.Null);
                Assert.That(dot, Is.Not.Null);
                Assert.That(ring.pickingMode, Is.EqualTo(PickingMode.Ignore));
                Assert.That(dot.pickingMode, Is.EqualTo(PickingMode.Ignore));
                Assert.That(marker.Q<VisualElement>(className: "hotspot-marker-tag"), Is.Null);
                Assert.That(marker.Q<Label>(className: "hotspot-marker-label"), Is.Null);
                Assert.That(marker.Query<Label>().ToList().Count, Is.Zero);

                var expectedPanelPos = RuntimePanelUtils.CameraTransformWorldToPanel(
                    _root.panel,
                    space.TransformPoint(expectedHotspots[i].LocalPosition),
                    camera);
                Assert.That(marker.style.left.value.value, Is.EqualTo(expectedPanelPos.x).Within(0.5f));
                Assert.That(marker.style.top.value.value, Is.EqualTo(expectedPanelPos.y).Within(0.5f));
            }
        }

        private sealed class FakeTransformTargetOrigin : ITargetOrigin, IWorksheetTracking
        {
            private string _requestedId;

            public FakeTransformTargetOrigin(Transform originTransform)
            {
                OriginTransform = originTransform;
            }

            public string TargetId { get; set; } = "test_target";
            public Transform OriginTransform { get; }
            public bool IsTracked { get; set; }

            public void RequestWorksheet(string id)
            {
                _requestedId = id;
            }

            public WorksheetSnapshot GetWorksheetSnapshot()
            {
                if (string.IsNullOrWhiteSpace(_requestedId))
                {
                    return default;
                }

                var isMatch = !string.IsNullOrEmpty(TargetId)
                    && string.Equals(TargetId, _requestedId, System.StringComparison.OrdinalIgnoreCase);
                var state = isMatch && IsTracked
                    ? WorksheetTrackingState.Direct
                    : WorksheetTrackingState.Lost;
                var otherDirectId = !isMatch && IsTracked && !string.IsNullOrEmpty(TargetId)
                    ? TargetId
                    : null;
                return new WorksheetSnapshot(
                    _requestedId,
                    _requestedId,
                    state,
                    OriginTransform,
                    inViewport: isMatch && IsTracked ? true : (bool?)null,
                    lastDirectTime: isMatch && IsTracked ? 1f : (float?)null,
                    otherDirectId);
            }

            public void ClearWorksheetRequest()
            {
                _requestedId = null;
            }
        }

        private sealed class FakeGraphRendererComponent : MonoBehaviour, IGraphRenderer
        {
            public readonly Dictionary<GraphLayer, bool> Layers = new Dictionary<GraphLayer, bool>();
            public int DrawCallCount { get; private set; }
            public int DiskCount { get; private set; } = 4;
            public float SliceX { get; private set; }
            public float SliceRadius => 1f;
            public float SliceInnerRadius => 0f;
            public float RotationAngle { get; private set; }

            public string Draw(string expression, float a, float b, Transform parent)
            {
                DrawCallCount++;
                return null;
            }

            public string Draw(string upperExpression, string lowerExpression, float a, float b, Transform parent)
            {
                DrawCallCount++;
                return null;
            }

            public string UpdateRange(float a, float b) => null;
            public void SetParameter(string name, float value) { }
            public string SetDiskCount(int count) { DiskCount = count; return null; }
            public string SetSlicePosition(float x) { SliceX = x; return null; }
            public string SetAxes(AxesSpec axes) { return null; }
            public string SetRotationAngle(float degrees) { RotationAngle = degrees; return null; }
            public void SetLayerVisible(GraphLayer layer, bool visible) { Layers[layer] = visible; }
            public void Clear() { Layers.Clear(); }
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

        private sealed class FakeTargetOrigin : ITargetOrigin, IWorksheetTracking
        {
            private string _requestedId;

            public FakeTargetOrigin(Transform originTransform)
            {
                OriginTransform = originTransform;
            }

            public string TargetId { get; set; } = "test_target";
            public Transform OriginTransform { get; }
            public bool IsTracked { get; set; }

            public void RequestWorksheet(string id)
            {
                _requestedId = id;
            }

            public WorksheetSnapshot GetWorksheetSnapshot()
            {
                if (string.IsNullOrWhiteSpace(_requestedId))
                {
                    return default;
                }

                var isMatch = !string.IsNullOrEmpty(TargetId)
                    && string.Equals(TargetId, _requestedId, System.StringComparison.OrdinalIgnoreCase);
                var state = isMatch && IsTracked
                    ? WorksheetTrackingState.Direct
                    : WorksheetTrackingState.Lost;
                var otherDirectId = !isMatch && IsTracked && !string.IsNullOrEmpty(TargetId)
                    ? TargetId
                    : null;
                return new WorksheetSnapshot(
                    _requestedId,
                    _requestedId,
                    state,
                    OriginTransform,
                    inViewport: isMatch && IsTracked ? true : (bool?)null,
                    lastDirectTime: isMatch && IsTracked ? 1f : (float?)null,
                    otherDirectId);
            }

            public void ClearWorksheetRequest()
            {
                _requestedId = null;
            }
        }

        private sealed class LegacyOnlyTargetOrigin : ITargetOrigin
        {
            public string TargetId { get; set; } = "test_target";
            public Transform OriginTransform => null;
            public bool IsTracked { get; set; }
        }

        private sealed class FakeGraphRenderer : IGraphRenderer, IHotspotProvider
        {
            public readonly Dictionary<GraphLayer, bool> Layers = new Dictionary<GraphLayer, bool>();
            public readonly List<HotspotInfo> Hotspots = new List<HotspotInfo>();
            public Transform Space { get; set; }
            public int DrawCallCount { get; private set; }
            public int ClearCallCount { get; private set; }
            public int SetDiskCountCallCount { get; private set; }
            public string DiskStackError { get; set; }
            public string DrawError { get; set; }
            public string LastExpression { get; private set; }
            public string LastLowerExpression { get; private set; }
            public Transform LastDrawParent { get; private set; }
            public float LastA { get; private set; }
            public float LastB { get; private set; }
            public int DiskCount { get; private set; } = 4;
            public float SliceX { get; private set; }
            public float SliceRadius => 1f;
            public float SliceInnerRadius => 0f;
            public float RotationAngle { get; private set; }

            public string Draw(string expression, float a, float b, Transform parent)
            {
                DrawCallCount++;
                LastExpression = expression;
                LastLowerExpression = null;
                LastDrawParent = parent;
                LastA = a;
                LastB = b;
                return DrawError;
            }

            public string Draw(string upperExpression, string lowerExpression, float a, float b, Transform parent)
            {
                DrawCallCount++;
                LastExpression = upperExpression;
                LastLowerExpression = lowerExpression;
                LastDrawParent = parent;
                LastA = a;
                LastB = b;
                return DrawError;
            }

            public string UpdateRange(float a, float b) => null;
            public void SetParameter(string name, float value) { }

            public string SetDiskCount(int count)
            {
                SetDiskCountCallCount++;
                if (!string.IsNullOrEmpty(DiskStackError))
                {
                    return DiskStackError;
                }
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

            public IReadOnlyList<HotspotInfo> GetHotspots() => Hotspots;

            public int SetAxesCallCount { get; private set; }

            public string SetAxes(AxesSpec axes)
            {
                SetAxesCallCount++;
                return null;
            }

            public string SetRotationAngle(float degrees)
            {
                if (degrees < 0f || degrees > 360f)
                {
                    return "Góc quay phải nằm trong khoảng từ 0° đến 360°.";
                }
                RotationAngle = degrees;
                return null;
            }

            public void SetLayerVisible(GraphLayer layer, bool visible)
            {
                Layers[layer] = visible;
            }

            public void Clear()
            {
                ClearCallCount++;
                Layers.Clear();
            }
        }

        private sealed class FakeWorksheetTracking : ITargetOrigin, IWorksheetTracking
        {
            public string RequestedId { get; private set; }
            public string ForcedRequestedId { get; set; }
            public int RequestCallCount { get; private set; }
            public int ClearCallCount { get; private set; }
            public string ResolvedId { get; set; }
            public WorksheetTrackingState State { get; set; } = WorksheetTrackingState.Unknown;
            public Transform Origin { get; set; }
            public bool? InViewport { get; set; }
            public float? LastDirectTime { get; set; }
            public string OtherDirectId { get; set; }

            public string TargetId => ResolvedId ?? string.Empty;
            public Transform OriginTransform => Origin;
            public bool IsTracked => State == WorksheetTrackingState.Direct
                || (State == WorksheetTrackingState.Extended && InViewport != false);

            public void RequestWorksheet(string id)
            {
                RequestedId = id;
                RequestCallCount++;
            }

            public WorksheetSnapshot GetWorksheetSnapshot()
            {
                return new WorksheetSnapshot(
                    ForcedRequestedId ?? RequestedId, ResolvedId, State, Origin, InViewport, LastDirectTime, OtherDirectId);
            }

            public void ClearWorksheetRequest()
            {
                RequestedId = null;
                ClearCallCount++;
            }
        }
    }
}
