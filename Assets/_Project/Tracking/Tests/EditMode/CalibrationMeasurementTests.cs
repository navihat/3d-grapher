using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Grapher.Tracking.Calibration;

namespace Grapher.Tracking.Tests
{
    public class CalibrationMeasurementTests : TrackingTestFixtureBase
    {
        [Test]
        public void MeasurementSession_RecordAndUpsert_ReplacesMatchingCellsWithoutDuplicates()
        {
            var session = new CalibrationMeasurementSession();

            session.RecordTrackingSample(new CalibrationReport.TrackingSample
            {
                distanceCm = 40,
                condition = "0°",
                trackingState = "TrackingLost",
                stabilityPercent = 20f,
                selectedMarker = "WS-01",
                trackedMarkers = "None",
                markerMatch = false
            });
            session.RecordTrackingSample(new CalibrationReport.TrackingSample
            {
                distanceCm = 40,
                condition = "0°",
                trackingState = "Tracked",
                stabilityPercent = 100f,
                selectedMarker = "WS-01",
                trackedMarkers = "WS-01 [Tracked]",
                markerMatch = true
            });

            Assert.AreEqual(1, session.TrackingSampleCount);
            Assert.AreEqual("Tracked", session.FindTrackingSample(40, "0°").trackingState);

            session.RecordAlignmentSample(new CalibrationReport.AlignmentSample
            {
                viewAngle = "0°",
                point = "O",
                deviationMm = 4.5f,
                markerMatch = true
            });
            session.RecordAlignmentSample(new CalibrationReport.AlignmentSample
            {
                viewAngle = "0°",
                point = "O",
                deviationMm = 1.5f,
                markerMatch = true
            });

            Assert.AreEqual(1, session.AlignmentSampleCount);
            var recorded = session.FindAlignmentSample("0°", "O");
            Assert.AreEqual(1.5f, recorded.deviationMm, 1e-5f);
            Assert.AreEqual("Đạt (<= 2 mm)", recorded.verdict);
        }

        [Test]
        public void MeasurementSession_BuildReport_EvaluatesGate1PassAndMarkerMismatch()
        {
            var session = new CalibrationMeasurementSession();

            foreach (var dist in new[] { 20, 40 })
            {
                foreach (var cond in CalibrationMeasurementSession.StandardConditions)
                {
                    session.RecordTrackingSample(new CalibrationReport.TrackingSample
                    {
                        distanceCm = dist,
                        condition = cond,
                        trackingState = cond == CalibrationMeasurementSession.ConditionHandCover
                            ? "ExtendedTracked"
                            : "Tracked",
                        stabilityPercent = 96f,
                        measuredDistanceCm = dist,
                        measuredTiltDeg = 10f,
                        selectedMarker = "WS-02",
                        trackedMarkers = "WS-02 [Tracked]",
                        markerMatch = true
                    });
                }
            }

            foreach (var pt in CalibrationMeasurementSession.StandardCheckPoints)
            {
                session.RecordAlignmentSample(new CalibrationReport.AlignmentSample
                {
                    viewAngle = "0°",
                    point = pt.Name,
                    xUnits = pt.XUnits,
                    yUnits = pt.YUnits,
                    paperXCm = pt.XUnits * 2.6f,
                    paperYCm = pt.YUnits * 2.6f,
                    deviationMm = 2.0f,
                    trackingState = "Tracked",
                    selectedMarker = "WS-02",
                    trackedMarkers = "WS-02 [Tracked]",
                    markerMatch = true
                });
            }

            var report = session.BuildReport(new CalibrationReport.SessionInfo
            {
                targetId = "WS-02",
                vuforiaTargetName = "ws-02",
                targetWidthMeters = 0.18f,
                activeMetersPerUnit = 0.026f
            });

            Assert.IsTrue(report.summary.trackingPass);
            Assert.IsTrue(report.summary.alignmentPass);
            Assert.AreEqual(0, report.summary.markerMismatchCount);
            Assert.AreEqual(2.0f, report.summary.straightViewMaxDeviationMm, 1e-5f);
            StringAssert.Contains("Đạt Gate 1", report.summary.verdict);

            session.RecordTrackingSample(new CalibrationReport.TrackingSample
            {
                distanceCm = 60,
                condition = "60°",
                trackingState = "Tracked",
                selectedMarker = "WS-02",
                trackedMarkers = "WS-01 [Tracked]",
                markerMatch = false
            });

            var mismatchReport = session.BuildReport(new CalibrationReport.SessionInfo { targetId = "WS-02" });
            Assert.AreEqual(1, mismatchReport.summary.markerMismatchCount);
            StringAssert.Contains("lệch marker", mismatchReport.summary.verdict);
        }

        [Test]
        public void MeasurementSession_ExportToDirectory_WritesValidJsonCsvAndMarkdownFiles()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "grapher_calib_test_" + Guid.NewGuid().ToString("N"));
            _tempDirectories.Add(tempDir);

            var session = new CalibrationMeasurementSession();
            session.RecordTrackingSample(new CalibrationReport.TrackingSample
            {
                distanceCm = 40,
                condition = "0°",
                trackingState = "Tracked",
                stabilityPercent = 100f,
                measuredDistanceCm = 40.2f,
                measuredTiltDeg = 4.5f,
                selectedMarker = "WS-01",
                trackedMarkers = "WS-01 [Tracked]",
                markerMatch = true,
                note = "Ổn định"
            });
            session.RecordAlignmentSample(new CalibrationReport.AlignmentSample
            {
                viewAngle = "0°",
                point = "O",
                xUnits = 0f,
                yUnits = 0f,
                paperXCm = 0f,
                paperYCm = 0f,
                deviationMm = 1.0f,
                trackingState = "Tracked",
                selectedMarker = "WS-01",
                trackedMarkers = "WS-01 [Tracked]",
                markerMatch = true
            });

            var report = session.BuildReport(new CalibrationReport.SessionInfo
            {
                exportedAt = "2026-12-05 09:15:00",
                targetId = "WS-01",
                vuforiaTargetName = "ws-01",
                targetWidthMeters = 0.18f,
                deviceModel = "Pixel 7",
                operatingSystem = "Android 14",
                appVersion = "0.1.1",
                activeOffsetXMm = -28.2f,
                activeOffsetZMm = -5.05f,
                defaultMetersPerUnit = 0.011f,
                activeMetersPerUnit = 0.011f
            });

            var result = CalibrationMeasurementSession.ExportToDirectory(
                report,
                tempDir,
                new DateTime(2026, 12, 5, 9, 15, 0));

            Assert.IsTrue(File.Exists(result.JsonPath));
            Assert.IsTrue(File.Exists(result.CsvPath));
            Assert.IsTrue(File.Exists(result.MarkdownPath));

            var json = File.ReadAllText(result.JsonPath);
            var csv = File.ReadAllText(result.CsvPath);
            var md = File.ReadAllText(result.MarkdownPath);

            StringAssert.Contains("\"targetId\": \"WS-01\"", json);
            StringAssert.Contains("WS-01 [Tracked]", csv);
            StringAssert.Contains("Bảng 1:", md);
            StringAssert.Contains("Bảng 2:", md);
            StringAssert.Contains("1.0 mm (Tracked)", md);
        }

        [Test]
        public void Overlay_PerTargetSessions_IsolatesMeasurementsAcrossTargets()
        {
            var ws01 = CreateTargetOrigin(NewTestTargetId("ws01_iso"), withGraphRoot: true);
            var ws02 = CreateTargetOrigin(NewTestTargetId("ws02_iso"), withGraphRoot: true);

            var overlayGo = new GameObject("TestOverlay");
            _createdObjects.Add(overlayGo);
            var overlay = overlayGo.AddComponent<RuntimeCalibrationOverlay>();

            overlay.SelectTarget(ws01, disableAutoFollow: true);
            overlay.Session.RecordTrackingSample(new CalibrationReport.TrackingSample
            {
                distanceCm = 20,
                condition = "0°",
                trackingState = "Tracked",
                markerMatch = true
            });
            Assert.AreEqual(1, overlay.Session.TrackingSampleCount);

            overlay.SelectTarget(ws02, disableAutoFollow: true);
            Assert.AreEqual(0, overlay.Session.TrackingSampleCount);
            overlay.Session.RecordTrackingSample(new CalibrationReport.TrackingSample
            {
                distanceCm = 40,
                condition = "30°",
                trackingState = "Tracked",
                markerMatch = true
            });
            Assert.AreEqual(1, overlay.Session.TrackingSampleCount);

            overlay.SelectTarget(ws01, disableAutoFollow: true);
            Assert.AreEqual(1, overlay.Session.TrackingSampleCount);
            Assert.IsNotNull(overlay.Session.FindTrackingSample(20, "0°"));
            Assert.IsNull(overlay.Session.FindTrackingSample(40, "30°"));

            overlay.Session.Clear();
            Assert.AreEqual(0, overlay.Session.TrackingSampleCount);
            Assert.AreEqual(1, overlay.GetSessionForTargetId(ws02.TargetId).TrackingSampleCount);
        }
    }
}
