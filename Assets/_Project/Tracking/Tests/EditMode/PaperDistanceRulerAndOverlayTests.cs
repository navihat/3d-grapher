using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Grapher.Tracking.Calibration;

namespace Grapher.Tracking.Tests
{
    public class PaperDistanceRulerAndOverlayTests : TrackingTestFixtureBase
    {
        [Test]
        public void Overlay_HotspotCorner_DefaultsToTopLeftAndDetectsEachCorner()
        {
            var overlayGo = new GameObject("TestHotspotOverlay");
            _createdObjects.Add(overlayGo);
            var overlay = overlayGo.AddComponent<RuntimeCalibrationOverlay>();

            Assert.AreEqual(RuntimeCalibrationOverlay.HotspotCorner.TopLeft, overlay.TriggerCorner);

            const int width = 1080;
            const int height = 2400;
            const float cornerPx = 240f;

            var topLeft = new Vector2(80f, height - 80f);
            var topRight = new Vector2(width - 80f, height - 80f);
            var bottomLeft = new Vector2(80f, 80f);
            var bottomRight = new Vector2(width - 80f, 80f);
            var center = new Vector2(width * 0.5f, height * 0.5f);

            var corners = new[]
            {
                (RuntimeCalibrationOverlay.HotspotCorner.TopLeft, topLeft),
                (RuntimeCalibrationOverlay.HotspotCorner.TopRight, topRight),
                (RuntimeCalibrationOverlay.HotspotCorner.BottomLeft, bottomLeft),
                (RuntimeCalibrationOverlay.HotspotCorner.BottomRight, bottomRight)
            };

            foreach (var (corner, expectedHit) in corners)
            {
                Assert.IsTrue(RuntimeCalibrationOverlay.IsInCornerHotspot(expectedHit, width, height, cornerPx, corner));
                Assert.IsFalse(RuntimeCalibrationOverlay.IsInCornerHotspot(center, width, height, cornerPx, corner));
                Assert.IsFalse(RuntimeCalibrationOverlay.IsInCornerHotspot(new Vector2(-10f, height - 10f), width, height, cornerPx, corner));

                foreach (var (otherCorner, otherPoint) in corners)
                {
                    if (otherCorner != corner)
                    {
                        Assert.IsFalse(RuntimeCalibrationOverlay.IsInCornerHotspot(otherPoint, width, height, cornerPx, corner));
                    }
                }
            }
        }

        [Test]
        public void PaperDistanceRuler_ComputeCameraToPaperMetrics_ComputesDistanceHeightHorizontalAndTilt()
        {
            var paperGo = new GameObject("TestPaperOrigin");
            _createdObjects.Add(paperGo);
            paperGo.transform.position = new Vector3(0.1f, 0f, 0.2f);
            paperGo.transform.rotation = Quaternion.identity;

            // Camera đặt cao 30 cm, lệch ngang 40 cm theo trục X -> khoảng cách 3D = 50 cm, góc nghiêng = atan2(40, 30) ≈ 53.13°
            var camPos = new Vector3(0.5f, 0.3f, 0.2f);
            var metrics = PaperDistanceRuler.ComputeCameraToPaperMetrics(camPos, paperGo.transform);

            Assert.IsTrue(metrics.IsValid);
            Assert.AreEqual(50f, metrics.DistanceToOriginCm, 0.01f);
            Assert.AreEqual(30f, metrics.PerpendicularHeightCm, 0.01f);
            Assert.AreEqual(40f, metrics.HorizontalOffsetCm, 0.01f);
            Assert.AreEqual(Mathf.Atan2(40f, 30f) * Mathf.Rad2Deg, metrics.TiltDegrees, 0.05f);

            var invalid = PaperDistanceRuler.ComputeCameraToPaperMetrics(camPos, null);
            Assert.IsFalse(invalid.IsValid);
        }

        [Test]
        public void PaperDistanceRuler_TryIntersectPaperPlane_ReturnsExpectedLocalMetersAndRejectsParallelRay()
        {
            var targetGo = new GameObject("TestTargetPlane");
            _createdObjects.Add(targetGo);
            targetGo.transform.position = new Vector3(1.0f, 0.5f, -0.5f);
            targetGo.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            const float lift = 0.0005f;
            var expectedWorld = targetGo.transform.TransformPoint(new Vector3(0.03f, lift, -0.02f));
            var ray = new Ray(expectedWorld + Vector3.up * 0.4f, Vector3.down);

            var hitOk = PaperDistanceRuler.TryIntersectPaperPlane(ray, targetGo.transform, lift, out var localPt, out var worldHit);
            Assert.IsTrue(hitOk);
            Assert.AreEqual(0.03f, localPt.x, 1e-4f);
            Assert.AreEqual(-0.02f, localPt.y, 1e-4f);
            Assert.AreEqual(0f, Vector3.Distance(expectedWorld, worldHit), 1e-4f);

            // Tia song song với mặt giấy hoặc hướng ngược lên trời phải trả về false
            var parallelRay = new Ray(expectedWorld + Vector3.up * 0.1f, Vector3.right);
            Assert.IsFalse(PaperDistanceRuler.TryIntersectPaperPlane(parallelRay, targetGo.transform, lift, out _, out _));

            var upwardRay = new Ray(expectedWorld + Vector3.up * 0.1f, Vector3.up);
            Assert.IsFalse(PaperDistanceRuler.TryIntersectPaperPlane(upwardRay, targetGo.transform, lift, out _, out _));
        }

        [Test]
        public void PaperDistanceRuler_ComputeMeasurement_CalculatesMmCmUnitsAndOriginRelativeCoords()
        {
            var originOffset = new Vector2(-0.02f, -0.01f);
            var pointA = new Vector2(-0.02f, -0.01f); // trùng O
            var pointB = new Vector2(0.013f, 0.034f); // ΔX = +33 mm, ΔZ = +44 mm -> d = 55 mm = 5.5 cm = 5 đv (với 0.011 m/đv)

            var m = PaperDistanceRuler.ComputeMeasurement(pointA, pointB, originOffset, 0.011f);
            Assert.AreEqual(33f, m.DeltaXMm, 0.01f);
            Assert.AreEqual(44f, m.DeltaZMm, 0.01f);
            Assert.AreEqual(55f, m.DistanceMm, 0.01f);
            Assert.AreEqual(5.5f, m.DistanceCm, 0.001f);
            Assert.AreEqual(5f, m.DistanceUnits, 0.001f);
            Assert.AreEqual(0f, m.PointAFromOriginMm.x, 0.01f);
            Assert.AreEqual(0f, m.PointAFromOriginMm.y, 0.01f);
            Assert.AreEqual(33f, m.PointBFromOriginMm.x, 0.01f);
            Assert.AreEqual(44f, m.PointBFromOriginMm.y, 0.01f);
        }

        [Test]
        public void PaperDistanceRuler_ComputeScaleCalibration_ComputesRatioErrorAndClamps()
        {
            // Đo trên AR được 52.0 mm cho đoạn mẫu 50.0 mm -> tỉ số 1.04, scale mới = 0.011 * 1.04 = 0.01144
            var ok = PaperDistanceRuler.ComputeScaleCalibration(52f, 50f, 0.011f, 0.011f, 0.10f);
            Assert.IsTrue(ok.IsValid);
            Assert.AreEqual(2f, ok.ErrorMm, 0.01f);
            Assert.AreEqual(4f, ok.ErrorPercent, 0.05f);
            Assert.AreEqual(1.04f, ok.ScaleRatio, 1e-4f);
            Assert.AreEqual(0.01144f, ok.SuggestedMetersPerUnit, 1e-5f);
            Assert.AreEqual(0.01144f, ok.ClampedMetersPerUnit, 1e-5f);

            // Sai lệch quá ±10% phải bị kẹp an toàn về +10% mặc định
            var clampedHigh = PaperDistanceRuler.ComputeScaleCalibration(70f, 50f, 0.010f, 0.010f, 0.10f);
            Assert.IsTrue(clampedHigh.IsValid);
            Assert.AreEqual(0.011f, clampedHigh.ClampedMetersPerUnit, 1e-5f);

            Assert.IsFalse(PaperDistanceRuler.ComputeScaleCalibration(0f, 50f, 0.010f, 0.010f).IsValid);
        }

        [Test]
        public void Overlay_RulerAndMiniHud_SnapsOriginMeasuresAndAppliesCalibration()
        {
            var ws01 = CreateTargetOrigin(NewTestTargetId("ws01_ruler"), withGraphRoot: true);
            ws01.SetDefaultCalibrationInEditor(new Vector2(-0.02f, -0.01f), 0.010f);

            var overlayGo = new GameObject("TestRulerOverlay");
            _createdObjects.Add(overlayGo);
            var overlay = overlayGo.AddComponent<RuntimeCalibrationOverlay>();

            ws01.SetActiveRegistryForEditorTest(true);
            try
            {
                overlay.ShowMiniDistanceHud = true;
                Assert.IsTrue(overlay.ShowMiniDistanceHud);

                overlay.SelectTarget(ws01, disableAutoFollow: true);
                overlay.SnapPointAToVirtualOrigin();
                Assert.IsTrue(overlay.IsRulerPickMode);

                // Đặt B = (-0.018, -0.006) -> lệch +2 mm theo X và +4 mm theo Z
                overlay.SetRulerPoints(ws01.ActiveOriginOffsetMeters, new Vector2(-0.018f, -0.006f));
                Assert.IsTrue(overlay.TryGetCurrentRulerMeasurement(out var m));
                Assert.AreEqual(2f, m.DeltaXMm, 0.01f);
                Assert.AreEqual(4f, m.DeltaZMm, 0.01f);

                Assert.IsTrue(overlay.TryApplyRulerOffsetCompensation());
                Assert.AreEqual(-0.018f, ws01.ActiveOriginOffsetMeters.x, 1e-5f);
                Assert.AreEqual(-0.006f, ws01.ActiveOriginOffsetMeters.y, 1e-5f);

                // Đặt 2 điểm cách nhau 52 mm ứng với L_thực = 50 mm -> tỉ lệ tăng +4% (0.0104)
                overlay.SetRulerPoints(Vector2.zero, new Vector2(0.052f, 0f));
                Assert.IsTrue(overlay.TryApplyRulerScaleCalibration(50f));
                Assert.AreEqual(0.0104f, ws01.ActiveMetersPerUnit, 1e-5f);

                overlay.ClearRulerPoints();
                Assert.IsFalse(overlay.TryGetCurrentRulerMeasurement(out _));
            }
            finally
            {
                overlay.ClearRulerPoints();
                ws01.SetActiveRegistryForEditorTest(false);
            }
        }

        [Test]
        public void Overlay_MarkerSignalSnapshot_ReportsDetectedCountAndCompactSummary()
        {
            var ws01 = CreateTargetOrigin(NewTestTargetId("sig_ws01"), withGraphRoot: true);
            var ws02 = CreateTargetOrigin(NewTestTargetId("sig_ws02"), withGraphRoot: true);
            var ws03 = CreateTargetOrigin(NewTestTargetId("sig_ws03"), withGraphRoot: true);

            var serialized01 = new SerializedObject(ws01);
            serialized01.FindProperty("_targetId").stringValue = "WS-01";
            serialized01.ApplyModifiedPropertiesWithoutUndo();

            var serialized02 = new SerializedObject(ws02);
            serialized02.FindProperty("_targetId").stringValue = "WS-02";
            serialized02.ApplyModifiedPropertiesWithoutUndo();

            var serialized03 = new SerializedObject(ws03);
            serialized03.FindProperty("_targetId").stringValue = "WS-03";
            serialized03.ApplyModifiedPropertiesWithoutUndo();

            var targets = new List<TargetOrigin> { ws01, ws02, ws03 };
            var snapshot = new List<RuntimeCalibrationOverlay.MarkerSignalInfo>();

            var count0 = RuntimeCalibrationOverlay.BuildMarkerSignalSnapshot(targets, ws01, snapshot);
            Assert.AreEqual((0, 0), count0);
            Assert.AreEqual(3, snapshot.Count);
            Assert.IsTrue(snapshot[0].IsSelected);
            Assert.IsFalse(snapshot[1].IsSelected);
            Assert.AreEqual("○WS-01 · ○WS-02 · ○WS-03", RuntimeCalibrationOverlay.FormatCompactSignalLine(snapshot));

            ws01.SetTrackingStateForEditorTest(TrackingState.Tracked);
            ws02.SetTrackingStateForEditorTest(TrackingState.ExtendedTracked);
            var count2 = RuntimeCalibrationOverlay.BuildMarkerSignalSnapshot(targets, ws02, snapshot);
            Assert.AreEqual((1, 1), count2);
            Assert.IsTrue(snapshot[0].IsDetected);
            Assert.IsFalse(snapshot[1].IsDetected);
            Assert.IsFalse(snapshot[2].IsDetected);
            Assert.AreEqual("●WS-01 · ◐WS-02 · ○WS-03", RuntimeCalibrationOverlay.FormatCompactSignalLine(snapshot));

            ws03.SetTrackingStateForEditorTest(TrackingState.Tracked);
            var count3 = RuntimeCalibrationOverlay.BuildMarkerSignalSnapshot(targets, ws03, snapshot);
            Assert.AreEqual((2, 1), count3);
            Assert.AreEqual("●WS-01 · ◐WS-02 · ●WS-03", RuntimeCalibrationOverlay.FormatCompactSignalLine(snapshot));

            ws03.SetTrackingStateForEditorTest(TrackingState.ExtendedTracked);
            Assert.AreEqual((1, 2), RuntimeCalibrationOverlay.BuildMarkerSignalSnapshot(targets, ws01, snapshot));
            Assert.AreEqual("●WS-01 · ◐WS-02 · ◐WS-03", RuntimeCalibrationOverlay.FormatCompactSignalLine(snapshot));
            ws01.SetTrackingStateForEditorTest(TrackingState.ExtendedTracked);
            Assert.AreEqual((0, 3), RuntimeCalibrationOverlay.BuildMarkerSignalSnapshot(targets, ws01, snapshot));
            Assert.AreEqual("◐WS-01 · ◐WS-02 · ◐WS-03", RuntimeCalibrationOverlay.FormatCompactSignalLine(snapshot));
        }

        [Test]
        public void Overlay_InspectingAnotherMarkerPreservesLessonAndGate1ExtendedMeasurement()
        {
            var first = CreateTargetOrigin(NewTestTargetId("lesson"), true);
            var other = CreateTargetOrigin(NewTestTargetId("calibration"), true);
            first.SetTrackingStateForEditorTest(TrackingState.Tracked);
            other.SetTrackingStateForEditorTest(TrackingState.ExtendedTracked);
            var router = CreateWorksheetRouter(first, other);
            router.RequestWorksheet(first.TargetId);
            var overlay = router.gameObject.AddComponent<RuntimeCalibrationOverlay>();
            try
            {
                first.SetActiveRegistryForEditorTest(true);
                other.SetActiveRegistryForEditorTest(true);
                overlay.SelectTarget(other, disableAutoFollow: true);
                var record = typeof(RuntimeCalibrationOverlay).GetMethod("RecordCurrentTrackingSample",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                record.Invoke(overlay, new object[] { 40, "0°", "" });
                var sample = overlay.Session.FindTrackingSample(40, "0°");
                Assert.IsTrue(sample.markerMatch);
                Assert.AreEqual("ExtendedTracked", sample.trackingState);
                StringAssert.Contains("[Extended]", sample.trackedMarkers);
                Assert.AreSame(first.GraphRoot, router.GetWorksheetSnapshot().Origin);
                Assert.IsNull(router.LockedTarget);
            }
            finally
            {
                first.SetActiveRegistryForEditorTest(false);
                other.SetActiveRegistryForEditorTest(false);
            }
        }
    }
}
