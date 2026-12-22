using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Grapher.Tracking.Calibration;

namespace Grapher.Tracking.Tests
{
    public class MarkerFeatureVerificationTests : TrackingTestFixtureBase
    {
        [Test]
        public void MarkerFeatureSpec_CoordinatesAndPresets_MatchA15UniversalV2Geometry()
        {
            Assert.AreEqual(5, MarkerFeatureSpec.StandardPresets.Length);
            Assert.AreEqual(-0.0725f, MarkerFeatureSpec.LeftRulerXMeters, 1e-6f);
            Assert.AreEqual(-0.0479f, MarkerFeatureSpec.BottomRulerZMeters, 1e-6f);
            Assert.AreEqual(0.0725f, MarkerFeatureSpec.RightBracketXMeters, 1e-6f);

            var bottom4 = MarkerFeatureSpec.StandardPresets[0];
            Assert.AreEqual("bottom_4cm", bottom4.Id);
            Assert.AreEqual(40.0f, bottom4.ExpectedMm, 1e-4f);
            Assert.AreEqual(40.0f, Vector2.Distance(bottom4.StartLocalMeters, bottom4.EndLocalMeters) * 1000f, 1e-3f);

            var bottom2 = MarkerFeatureSpec.StandardPresets[1];
            Assert.AreEqual("bottom_2cm", bottom2.Id);
            Assert.AreEqual(20.0f, Vector2.Distance(bottom2.StartLocalMeters, bottom2.EndLocalMeters) * 1000f, 1e-3f);

            var left2 = MarkerFeatureSpec.StandardPresets[2];
            Assert.AreEqual("left_unit_2cm", left2.Id);
            Assert.AreEqual(20.0f, Vector2.Distance(left2.StartLocalMeters, left2.EndLocalMeters) * 1000f, 1e-3f);

            var span145 = MarkerFeatureSpec.StandardPresets[3];
            Assert.AreEqual("lr_span_145mm", span145.Id);
            Assert.AreEqual(145.0f, Vector2.Distance(span145.StartLocalMeters, span145.EndLocalMeters) * 1000f, 1e-3f);

            var diag = MarkerFeatureSpec.StandardPresets[4];
            Assert.AreEqual("lframe_diag", diag.Id);
            Assert.AreEqual(183.1f, diag.ExpectedMm, 0.05f);
            Assert.AreEqual(diag.ExpectedMm, Vector2.Distance(diag.StartLocalMeters, diag.EndLocalMeters) * 1000f, 1e-2f);
        }

        [Test]
        public void MarkerFeatureSpec_ComputeMetrics_EvaluatesRaycastAndVisualErrorAndGate1Verdict()
        {
            var good = MarkerFeatureSpec.ComputeRaycastVerification(40f, 41.5f);
            Assert.IsTrue(good.IsValid);
            Assert.AreEqual(1.5f, good.SignedErrorMm, 1e-4f);
            Assert.AreEqual(1.5f, good.AbsoluteErrorMm, 1e-4f);
            Assert.AreEqual(3.75f, good.ErrorPercent, 1e-3f);
            Assert.AreEqual(40f / 41.5f, good.ScaleRatio, 1e-4f);
            Assert.AreEqual("Đạt (<= 2 mm)", good.Verdict);

            var pass = MarkerFeatureSpec.ComputeRaycastVerification(40f, 37.5f);
            Assert.IsTrue(pass.IsValid);
            Assert.AreEqual(-2.5f, pass.SignedErrorMm, 1e-4f);
            Assert.AreEqual(2.5f, pass.AbsoluteErrorMm, 1e-4f);
            Assert.AreEqual("Đạt (<= 3 mm)", pass.Verdict);

            var fail = MarkerFeatureSpec.ComputeVisualVerification(20f, 3.5f);
            Assert.IsTrue(fail.IsValid);
            Assert.AreEqual(23.5f, fail.MeasuredArMm, 1e-4f);
            Assert.AreEqual(17.5f, fail.ErrorPercent, 1e-3f);
            Assert.AreEqual("Không đạt (> 3 mm)", fail.Verdict);

            Assert.IsFalse(MarkerFeatureSpec.ComputeRaycastVerification(0f, 40f).IsValid);
            Assert.IsFalse(MarkerFeatureSpec.ComputeRaycastVerification(40f, 0f).IsValid);
        }

        [Test]
        public void MarkerFeatureReferenceOverlay_BuildsUnderTargetTransformAt1to1Scale_AndTogglesCleanly()
        {
            var ws03 = CreateTargetOrigin(NewTestTargetId("ws03_ref"), withGraphRoot: true);
            ws03.SetDefaultCalibrationInEditor(new Vector2(-0.021f, -0.0245f), 0.04f);

            var overlay = new MarkerFeatureReferenceOverlay();
            try
            {
                Assert.IsFalse(overlay.IsVisible);

                overlay.UpdateVisual(ws03, visible: true);
                Assert.IsTrue(overlay.IsVisible);
                Assert.IsNotNull(overlay.RootObject);
                Assert.AreEqual(MarkerFeatureReferenceOverlay.OverlayRootName, overlay.RootObject.name);
                // Bắt buộc gắn trực tiếp dưới TargetOrigin.transform để không bị nhân scale 0.04 của GraphRoot.
                Assert.AreEqual(ws03.transform, overlay.RootObject.transform.parent);
                Assert.AreEqual(Vector3.one, overlay.RootObject.transform.localScale);

                var bottomAxis = overlay.RootObject.transform.Find("BottomRuler_Axis")?.GetComponent<LineRenderer>();
                Assert.IsNotNull(bottomAxis);
                Assert.AreEqual(40.0f, Vector3.Distance(bottomAxis.GetPosition(0), bottomAxis.GetPosition(1)) * 1000f, 1e-3f);

                var leftAxis = overlay.RootObject.transform.Find("LeftRuler_Axis")?.GetComponent<LineRenderer>();
                Assert.IsNotNull(leftAxis);
                Assert.AreEqual(20.0f, Vector3.Distance(leftAxis.GetPosition(0), leftAxis.GetPosition(1)) * 1000f, 1e-3f);

                Assert.IsNotNull(overlay.RootObject.transform.Find("RightBracket_Axis"));
                Assert.IsNotNull(overlay.RootObject.transform.Find("Corner_TL_H"));
                Assert.IsNotNull(overlay.RootObject.transform.Find("Corner_BR_V"));

                overlay.UpdateVisual(ws03, visible: false);
                Assert.IsFalse(overlay.IsVisible);
            }
            finally
            {
                overlay.Dispose();
                Assert.IsNull(overlay.RootObject);
            }
        }

        [Test]
        public void MeasurementSession_Table3MarkerVerification_UpsertsAndExportsJsonCsvMarkdown()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "grapher_table3_test_" + Guid.NewGuid().ToString("N"));
            _tempDirectories.Add(tempDir);

            var session = new CalibrationMeasurementSession();
            session.RecordMarkerVerificationSample(new CalibrationReport.MarkerVerificationSample
            {
                featureId = "bottom_4cm",
                featureLabel = "Thước đáy 0→4 cm (1:1)",
                method = MarkerFeatureSpec.MethodRaycast2Point,
                expectedMm = 40f,
                measuredArMm = 44f,
                signedErrorMm = 4f,
                errorMm = 4f,
                errorPercent = 10f,
                scaleRatio = 40f / 44f,
                trackingState = "Tracked",
                markerMatch = true
            });
            // Upsert cùng (featureId, method)
            session.RecordMarkerVerificationSample(new CalibrationReport.MarkerVerificationSample
            {
                featureId = "bottom_4cm",
                featureLabel = "Thước đáy 0→4 cm (1:1)",
                method = MarkerFeatureSpec.MethodRaycast2Point,
                expectedMm = 40f,
                measuredArMm = 40.8f,
                signedErrorMm = 0.8f,
                errorMm = 0.8f,
                errorPercent = 2.0f,
                scaleRatio = 40f / 40.8f,
                trackingState = "Tracked",
                markerMatch = true
            });
            // Khác method -> lưu thêm 1 dòng độc lập
            session.RecordMarkerVerificationSample(new CalibrationReport.MarkerVerificationSample
            {
                featureId = "bottom_4cm",
                featureLabel = "Thước đáy 0→4 cm (1:1)",
                method = MarkerFeatureSpec.MethodVisualOverlay,
                expectedMm = 40f,
                measuredArMm = 41.0f,
                signedErrorMm = 1.0f,
                errorMm = 1.0f,
                errorPercent = 2.5f,
                scaleRatio = 40f / 41.0f,
                trackingState = "Tracked",
                markerMatch = true
            });

            Assert.AreEqual(2, session.MarkerVerificationSampleCount);
            Assert.AreEqual(0.8f, session.FindMarkerVerificationSample("bottom_4cm", MarkerFeatureSpec.MethodRaycast2Point).errorMm, 1e-4f);

            var report = session.BuildReport(new CalibrationReport.SessionInfo
            {
                targetId = "WS-02",
                vuforiaTargetName = "ws-02",
                targetWidthMeters = 0.18f,
                activeMetersPerUnit = 0.02f
            });

            Assert.AreEqual(2, report.summary.markerVerificationRecorded);
            Assert.AreEqual(5, report.summary.markerVerificationTotal);
            Assert.AreEqual(1.0f, report.summary.markerVerificationMaxErrorMm, 1e-4f);
            Assert.IsTrue(report.summary.markerVerificationPass);

            var result = CalibrationReportExporter.ExportToDirectory(report, tempDir, new DateTime(2026, 12, 20, 23, 0, 0));
            var json = File.ReadAllText(result.JsonPath);
            var csv = File.ReadAllText(result.CsvPath);
            var md = File.ReadAllText(result.MarkdownPath);

            StringAssert.Contains("\"markerVerificationSamples\"", json);
            StringAssert.Contains("# Table 3 - Marker 1:1 Reference Verification", csv);
            StringAssert.Contains("bottom_4cm", csv);
            StringAssert.Contains("Bảng 1:", md);
            StringAssert.Contains("Bảng 2:", md);
            StringAssert.Contains("Bảng 3:", md);
            StringAssert.Contains("Đo 2 điểm", md);
            StringAssert.Contains("Đối chứng mắt", md);
        }

        [Test]
        public void Overlay_MarkerReferenceAndVerification_TogglesOverlayAndRecordsBothModes()
        {
            var ws01 = CreateTargetOrigin(NewTestTargetId("ws01_mv"), withGraphRoot: true);
            ws01.SetDefaultCalibrationInEditor(new Vector2(-0.032f, -0.005f), 0.01f);

            var overlayGo = new GameObject("TestMarkerVerifyOverlay");
            _createdObjects.Add(overlayGo);
            var overlay = overlayGo.AddComponent<RuntimeCalibrationOverlay>();

            ws01.SetActiveRegistryForEditorTest(true);
            try
            {
                overlay.SelectTarget(ws01, disableAutoFollow: true);
                overlay.SetOverlayVisible(true);
                overlay.SetMarkerReferenceOverlayVisible(true);
                Assert.IsTrue(overlay.ShowMarkerReferenceOverlay);
                Assert.IsNotNull(ws01.transform.Find(MarkerFeatureReferenceOverlay.OverlayRootName));

                // Preset 0 = thước đáy 0→4 cm (40 mm); đặt 2 điểm cách nhau 41.2 mm (+1.2 mm)
                overlay.SelectMarkerFeaturePreset(0);
                overlay.SetRulerPoints(new Vector2(-0.020f, -0.0479f), new Vector2(0.0212f, -0.0479f));
                Assert.IsTrue(overlay.RecordCurrentRulerMarkerVerification());

                // Lưu thêm đối chứng mắt (+0.5 mm)
                Assert.IsTrue(overlay.RecordVisualMarkerVerification(0.5f));

                Assert.AreEqual(2, overlay.Session.MarkerVerificationSampleCount);
                var raySample = overlay.Session.FindMarkerVerificationSample("bottom_4cm", MarkerFeatureSpec.MethodRaycast2Point);
                Assert.IsNotNull(raySample);
                Assert.AreEqual(1.2f, raySample.errorMm, 0.05f);
                Assert.AreEqual("Đạt (<= 2 mm)", raySample.verdict);

                var visSample = overlay.Session.FindMarkerVerificationSample("bottom_4cm", MarkerFeatureSpec.MethodVisualOverlay);
                Assert.IsNotNull(visSample);
                Assert.AreEqual(0.5f, visSample.errorMm, 1e-4f);

                overlay.SetMarkerReferenceOverlayVisible(false);
                Assert.IsFalse(overlay.ShowMarkerReferenceOverlay);
                Assert.IsFalse(ws01.transform.Find(MarkerFeatureReferenceOverlay.OverlayRootName).gameObject.activeSelf);
            }
            finally
            {
                overlay.SetMarkerReferenceOverlayVisible(false);
                overlay.ClearRulerPoints();
                ws01.SetActiveRegistryForEditorTest(false);
            }
        }
    }
}
