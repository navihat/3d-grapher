using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Vuforia;
using Grapher.Tracking.Calibration;
using Grapher.Tracking.Editor;
using Object = UnityEngine.Object;

namespace Grapher.Tracking.Tests
{
    public class CalibrationToolTests
    {
        private const string SampleManifestJson = @"{
  ""schema_version"": ""1.0"",
  ""target_width_meters"": 0.18,
  ""target_height_meters"": 0.135,
  ""unit_scale_meters"": 0.01,
  ""targets"": [
    {
      ""target_id"": ""WS-01"",
      ""seed_code_final"": 101,
      ""corner_code_16bit"": ""0xA3F1"",
      ""image_file"": ""targets/WS-01.png"",
      ""origin_mm"": { ""x"": 57.0, ""y"": 91.5 },
      ""origin_offset_meters"": { ""x"": -0.033, ""z"": -0.024 },
      ""math"": {
        ""expr"": ""sqrt(x)"",
        ""domain"": [0.0, 4.0],
        ""x_axis_range"": [-0.5, 5.5],
        ""y_axis_range"": [-0.5, 3.2]
      }
    }
  ]
}";

        private const string GenMakerManifestJson = @"{
  ""schemaVersion"": ""1.0"",
  ""cornerStyle"": ""A1.5"",
  ""vuforiaTargetWidthMeters"": 0.18,
  ""worksheets"": [
    {
      ""ws_id"": ""WS-01"",
      ""code16_hex"": ""0x45D1"",
      ""targetWidthMeters"": 0.18,
      ""targetHeightMeters"": 0.135,
      ""unitScaleMeters"": 0.01,
      ""originTargetMm"": [73.5, 49.5],
      ""originOffsetMeters"": { ""x"": -0.0165, ""y"": 0.0, ""z"": -0.018 },
      ""expression"": ""sqrt(x)"",
      ""domain"": [0.0, 4.0],
      ""exactVolume"": 25.132741,
      ""curveSamples"": [[0.0, 0.00032], [4.0, 2.0]]
    },
    {
      ""ws_id"": ""WS-02"",
      ""code16_hex"": ""0x9CB7"",
      ""targetWidthMeters"": 0.18,
      ""targetHeightMeters"": 0.135,
      ""unitScaleMeters"": 0.01,
      ""originTargetMm"": [78.5, 50.5],
      ""originOffsetMeters"": { ""x"": -0.0115, ""y"": 0.0, ""z"": -0.017 },
      ""expression"": ""2*sin(x)""
    }
  ]
}";

        private readonly List<GameObject> _createdObjects = new List<GameObject>();
        private readonly List<string> _usedTargetIds = new List<string>();
        private readonly List<string> _tempDirectories = new List<string>();

        [TearDown]
        public void TearDown()
        {
            for (var i = 0; i < _createdObjects.Count; i++)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            for (var i = 0; i < _usedTargetIds.Count; i++)
            {
                CalibrationPersistence.Clear(_usedTargetIds[i]);
            }
            _usedTargetIds.Clear();

            for (var i = 0; i < _tempDirectories.Count; i++)
            {
                if (Directory.Exists(_tempDirectories[i]))
                {
                    Directory.Delete(_tempDirectories[i], true);
                }
            }
            _tempDirectories.Clear();
        }

        private string NewTestTargetId(string suffix)
        {
            var id = "test_calib_" + suffix + "_" + Guid.NewGuid().ToString("N");
            _usedTargetIds.Add(id);
            return id;
        }

        private TargetOrigin CreateTargetOrigin(string targetId, bool withGraphRoot)
        {
            var go = new GameObject("TestTarget_" + targetId);
            _createdObjects.Add(go);

            go.AddComponent<ImageTargetBehaviour>();
            var origin = go.AddComponent<TargetOrigin>();

            var serialized = new SerializedObject(origin);
            serialized.FindProperty("_targetId").stringValue = targetId;

            if (withGraphRoot)
            {
                var rootGo = new GameObject("GraphRoot");
                rootGo.transform.SetParent(go.transform, false);
                serialized.FindProperty("_graphRoot").objectReferenceValue = rootGo.transform;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return origin;
        }

        [Test]
        public void ManifestParse_SampleJson_ExtractsOffsetAndScale()
        {
            var manifest = CalibrationManifest.Parse(SampleManifestJson);

            Assert.AreEqual("1.0", manifest.schema_version);
            Assert.AreEqual(0.18f, manifest.target_width_meters, 1e-6f);
            Assert.AreEqual(0.135f, manifest.target_height_meters, 1e-6f);
            Assert.AreEqual(0.01f, manifest.unit_scale_meters, 1e-6f);
            Assert.IsNotNull(manifest.targets);
            Assert.AreEqual(1, manifest.targets.Length);

            var entry = manifest.FindTarget("ws-01", ignoreCase: true);
            Assert.IsNotNull(entry);
            Assert.AreEqual("WS-01", entry.ResolveTargetId());
            Assert.AreEqual(new Vector2(-0.033f, -0.024f), entry.ResolveOffsetMeters());
        }

        [Test]
        public void ManifestParse_GenMakerCamelCaseJson_ExtractsWorksheetsOffsetWidthAndScale()
        {
            var manifest = CalibrationManifest.Parse(GenMakerManifestJson);

            Assert.AreEqual("1.0", manifest.EffectiveSchemaVersion);
            Assert.AreEqual(0.18f, manifest.EffectiveTargetWidthMeters, 1e-6f);
            var entries = manifest.GetEntries();
            Assert.IsNotNull(entries);
            Assert.AreEqual(2, entries.Length);

            var ws01 = manifest.FindTarget("ws-01", ignoreCase: true);
            Assert.IsNotNull(ws01);
            Assert.AreEqual("WS-01", ws01.ResolveTargetId());
            Assert.AreEqual(new Vector2(-0.0165f, -0.018f), ws01.ResolveOffsetMeters());
            Assert.AreEqual(0.01f, ws01.ResolveUnitScale(manifest.EffectiveUnitScaleMeters), 1e-6f);
            Assert.AreEqual(0.18f, ws01.ResolveTargetWidth(manifest.EffectiveTargetWidthMeters), 1e-6f);
            Assert.AreEqual(0.135f, ws01.ResolveTargetHeight(manifest.target_height_meters), 1e-6f);

            var origin = CreateTargetOrigin("ws-01", withGraphRoot: true);
            var plan = ManifestOriginSyncWindow.BuildSyncPlan(manifest, new[] { origin }, true, false);
            Assert.AreEqual(1, plan.Matched.Count);
            Assert.AreEqual(1, plan.MissingInScene.Count);

            ManifestOriginSyncWindow.ApplySyncPlan(plan, createMissingGraphRoot: true, syncImageTargetWidth: true);
            Assert.AreEqual(new Vector2(-0.0165f, -0.018f), origin.DefaultOriginOffsetMeters);
            Assert.AreEqual(0.18f, origin.GetComponent<ImageTargetBehaviour>().GetSize().x, 1e-4f);
        }

        [Test]
        public void ManifestParse_InvalidJson_ThrowsVietnameseFormatException()
        {
            Assert.Throws<FormatException>(() => CalibrationManifest.Parse(""));
            Assert.Throws<FormatException>(() => CalibrationManifest.Parse("{}"));
        }

        [Test]
        public void Persistence_SaveAndTryLoad_MatchingSignatureRestoresValues()
        {
            var targetId = NewTestTargetId("match");
            var sig = CalibrationPersistence.ComputeDefaultSignature(new Vector2(-0.033f, -0.024f), 0.01f);
            var tunedOffset = new Vector2(-0.0315f, -0.0225f);
            var tunedScale = 0.0103f;

            CalibrationPersistence.Save(targetId, tunedOffset, tunedScale, sig);

            Assert.IsTrue(CalibrationPersistence.HasSavedData(targetId));
            Assert.IsTrue(CalibrationPersistence.TryLoad(targetId, sig, out var loadedOffset, out var loadedScale));
            Assert.AreEqual(tunedOffset.x, loadedOffset.x, 1e-6f);
            Assert.AreEqual(tunedOffset.y, loadedOffset.y, 1e-6f);
            Assert.AreEqual(tunedScale, loadedScale, 1e-6f);
        }

        [Test]
        public void Persistence_ChangedDefaultSignature_ClearsStaleDataAndReturnsFalse()
        {
            var targetId = NewTestTargetId("stale");
            var oldSig = CalibrationPersistence.ComputeDefaultSignature(new Vector2(-0.033f, -0.024f), 0.01f);
            var newSig = CalibrationPersistence.ComputeDefaultSignature(new Vector2(-0.035f, -0.024f), 0.01f);

            CalibrationPersistence.Save(targetId, new Vector2(-0.031f, -0.022f), 0.0102f, oldSig);
            Assert.IsTrue(CalibrationPersistence.HasSavedData(targetId));

            var loaded = CalibrationPersistence.TryLoad(targetId, newSig, out _, out _);

            Assert.IsFalse(loaded);
            Assert.IsFalse(CalibrationPersistence.HasSavedData(targetId), "Dữ liệu cũ phải tự động bị xóa khi APK đổi mặc định.");
        }

        [Test]
        public void TargetOrigin_SetDefaultAndApplyRuntime_UpdatesGraphRootPositionAndScale()
        {
            var targetId = NewTestTargetId("transform");
            var origin = CreateTargetOrigin(targetId, withGraphRoot: true);

            origin.SetDefaultCalibrationInEditor(new Vector2(-0.033f, -0.024f), 0.01f);

            Assert.AreEqual(new Vector3(-0.033f, TargetOrigin.DefaultSurfaceLiftMeters, -0.024f),
                origin.GraphRoot.localPosition);
            Assert.AreEqual(Quaternion.identity, origin.GraphRoot.localRotation);
            Assert.AreEqual(Vector3.one * 0.01f, origin.GraphRoot.localScale);

            origin.ApplyRuntimeCalibration(new Vector2(-0.030f, -0.020f), 0.080f);

            Assert.AreEqual(TargetOrigin.MaxMetersPerUnit, origin.ActiveMetersPerUnit, 1e-6f);
            Assert.AreEqual(new Vector3(-0.030f, TargetOrigin.DefaultSurfaceLiftMeters, -0.020f),
                origin.GraphRoot.localPosition);
            Assert.AreEqual(Vector3.one * TargetOrigin.MaxMetersPerUnit, origin.GraphRoot.localScale);
        }

        [Test]
        public void TargetOrigin_WorksheetScalesForWs02AndWs03_ArePreservedWithoutClamping()
        {
            var ws02 = CreateTargetOrigin(NewTestTargetId("ws02"), withGraphRoot: true);
            ws02.SetDefaultCalibrationInEditor(new Vector2(-0.0203f, -0.0188f), 0.026f);
            Assert.AreEqual(0.026f, ws02.ActiveMetersPerUnit, 1e-6f);
            Assert.AreEqual(Vector3.one * 0.026f, ws02.GraphRoot.localScale);

            var ws03 = CreateTargetOrigin(NewTestTargetId("ws03"), withGraphRoot: true);
            ws03.SetDefaultCalibrationInEditor(new Vector2(-0.0128f, -0.0225f), 0.036f);
            Assert.AreEqual(0.036f, ws03.ActiveMetersPerUnit, 1e-6f);
            Assert.AreEqual(Vector3.one * 0.036f, ws03.GraphRoot.localScale);
        }

        [Test]
        public void TargetOrigin_SaveAndResetRuntime_RestoresDefaultAndClearsOverride()
        {
            var targetId = NewTestTargetId("reset");
            var origin = CreateTargetOrigin(targetId, withGraphRoot: true);
            origin.SetDefaultCalibrationInEditor(new Vector2(-0.033f, -0.024f), 0.01f);

            origin.ApplyRuntimeCalibration(new Vector2(-0.031f, -0.022f), 0.0105f);
            origin.SaveRuntimeCalibration();
            Assert.IsTrue(origin.HasSavedOverride);
            Assert.IsTrue(CalibrationPersistence.HasSavedData(targetId));

            origin.ResetRuntimeCalibration(clearSaved: true);

            Assert.IsFalse(origin.HasSavedOverride);
            Assert.IsFalse(CalibrationPersistence.HasSavedData(targetId));
            Assert.AreEqual(new Vector2(-0.033f, -0.024f), origin.ActiveOriginOffsetMeters);
            Assert.AreEqual(0.01f, origin.ActiveMetersPerUnit, 1e-6f);
            Assert.AreEqual(new Vector3(-0.033f, TargetOrigin.DefaultSurfaceLiftMeters, -0.024f),
                origin.GraphRoot.localPosition);
        }

        [Test]
        public void TestRig_SetVisible_TogglesContainerAndCreatesGate1Cube()
        {
            var targetId = NewTestTargetId("rig");
            var origin = CreateTargetOrigin(targetId, withGraphRoot: true);
            var rig = origin.gameObject.AddComponent<CalibrationTestRig>();

            rig.SetRigVisible(true);
            Assert.IsTrue(rig.IsRigVisible);

            var rigRoot = origin.GraphRoot.Find("_CalibrationRig");
            Assert.IsNotNull(rigRoot);
            Assert.IsTrue(rigRoot.gameObject.activeSelf);

            var cube = rigRoot.Find("Gate1Cube_1x1x1");
            Assert.IsNotNull(cube);
            Assert.AreEqual(new Vector3(1f, 0.5f, 1f), cube.localPosition);
            Assert.AreEqual(Vector3.one, cube.localScale);
            Assert.IsNull(cube.GetComponent<Collider>());

            rig.SetRigVisible(false);
            Assert.IsFalse(rig.IsRigVisible);
            Assert.IsFalse(rigRoot.gameObject.activeSelf);
        }

        [Test]
        public void ManifestSync_BuildAndApplyPlan_MatchesCaseInsensitiveAndCreatesGraphRoot()
        {
            var manifest = CalibrationManifest.Parse(SampleManifestJson);
            var matchingOrigin = CreateTargetOrigin("ws-01", withGraphRoot: false);
            var unmatchedOrigin = CreateTargetOrigin("other_target", withGraphRoot: true);

            var plan = ManifestOriginSyncWindow.BuildSyncPlan(
                manifest,
                new[] { matchingOrigin, unmatchedOrigin },
                caseInsensitive: true,
                fallbackToObserverTargetName: false);

            Assert.AreEqual(1, plan.Matched.Count);
            Assert.AreEqual(0, plan.MissingInScene.Count);
            Assert.AreEqual(1, plan.MissingInManifest.Count);

            ManifestOriginSyncWindow.ApplySyncPlan(plan, createMissingGraphRoot: true, syncImageTargetWidth: false);

            Assert.IsNotNull(matchingOrigin.GraphRoot);
            Assert.AreEqual(new Vector2(-0.033f, -0.024f), matchingOrigin.DefaultOriginOffsetMeters);
            Assert.AreEqual(0.01f, matchingOrigin.DefaultMetersPerUnit, 1e-6f);
            Assert.AreEqual(new Vector3(-0.033f, TargetOrigin.DefaultSurfaceLiftMeters, -0.024f),
                matchingOrigin.GraphRoot.localPosition);
        }

        [Test]
        public void TargetOrigin_EnsureGraphRootExists_CreatesChildAndAppliesDefaults()
        {
            var targetId = NewTestTargetId("ensure_root");
            var origin = CreateTargetOrigin(targetId, withGraphRoot: false);

            var root = origin.EnsureGraphRootExists();

            Assert.IsNotNull(root);
            Assert.AreEqual("GraphRoot", root.name);
            Assert.AreEqual(origin.transform, root.parent);
            Assert.AreEqual(root, origin.OriginTransform);
        }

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

        [Test]
        public void ManifestSync_FallbackMatchedByTargetName_UpdatesTargetIdAndScale()
        {
            var manifest = CalibrationManifest.Parse(GenMakerManifestJson);
            var ws01Entry = manifest.FindTarget("WS-01", ignoreCase: true);
            Assert.IsNotNull(ws01Entry);

            var legacyOrigin = CreateTargetOrigin("worksheet_lesson13_01", withGraphRoot: true);
            _usedTargetIds.Add("WS-01");

            var plan = new ManifestOriginSyncWindow.SyncPlan { Manifest = manifest };
            plan.Matched.Add(new ManifestOriginSyncWindow.SyncMatch
            {
                SceneOrigin = legacyOrigin,
                Entry = ws01Entry,
                MatchedBy = "ObserverBehaviour.TargetName",
                PreviousOffset = legacyOrigin.DefaultOriginOffsetMeters,
                NewOffset = ws01Entry.ResolveOffsetMeters(),
                PreviousScale = legacyOrigin.DefaultMetersPerUnit,
                NewScale = 0.011f
            });

            ManifestOriginSyncWindow.ApplySyncPlan(
                plan,
                createMissingGraphRoot: true,
                syncImageTargetWidth: false,
                syncTargetIdWhenFallback: true);

            Assert.AreEqual("WS-01", legacyOrigin.TargetId);
            Assert.AreEqual(0.011f, legacyOrigin.DefaultMetersPerUnit, 1e-6f);
            Assert.AreEqual(new Vector2(-0.0165f, -0.018f), legacyOrigin.DefaultOriginOffsetMeters);
        }

        [Test]
        public void Router_SelectsTrackedOverExtended_RespectsHysteresisAndFallback()
        {
            var ws01 = CreateTargetOrigin(NewTestTargetId("ws01_router"), withGraphRoot: true);
            var ws02 = CreateTargetOrigin(NewTestTargetId("ws02_router"), withGraphRoot: true);
            var ws03 = CreateTargetOrigin(NewTestTargetId("ws03_router"), withGraphRoot: true);

            var routerGo = new GameObject("TestTrackingRouter");
            _createdObjects.Add(routerGo);
            var router = routerGo.AddComponent<ActiveTargetOriginRouter>();

            var changes = new List<(TargetOrigin prev, TargetOrigin curr)>();
            router.ActiveTargetChanged += (prev, curr) => changes.Add((prev, curr));

            router.SetExplicitTargets(new[] { ws01, ws02, ws03 });
            Assert.AreEqual(ws01, router.ActiveTarget);
            Assert.AreEqual(ws01.TargetId, router.TargetId);
            Assert.AreEqual(ws01.OriginTransform, router.OriginTransform);
            Assert.IsFalse(router.IsTracked);

            ws02.SetTrackingStateForEditorTest(TrackingState.ExtendedTracked);
            router.RefreshActiveTarget();
            Assert.AreEqual(ws02, router.ActiveTarget);
            Assert.IsTrue(router.IsTracked);
            Assert.AreEqual((ws01, ws02), changes[changes.Count - 1]);

            ws03.SetTrackingStateForEditorTest(TrackingState.Tracked);
            router.RefreshActiveTarget();
            Assert.AreEqual(ws03, router.ActiveTarget);
            Assert.AreEqual(TrackingState.Tracked, router.CurrentState);
            Assert.AreEqual((ws02, ws03), changes[changes.Count - 1]);

            // Hysteresis: khi ws03 vẫn đang Tracked và ws01 mới Tracked sau thì giữ nguyên ws03.
            ws01.SetTrackingStateForEditorTest(TrackingState.Tracked);
            router.RefreshActiveTarget();
            Assert.AreEqual(ws03, router.ActiveTarget);

            ws03.SetTrackingStateForEditorTest(TrackingState.TrackingLost);
            router.RefreshActiveTarget();
            Assert.AreEqual(ws01, router.ActiveTarget);
            Assert.IsTrue(router.IsTracked);

            // Khi tất cả đều TrackingLost thì vẫn giữ ws01 làm fallback và báo IsTracked = false.
            ws01.SetTrackingStateForEditorTest(TrackingState.TrackingLost);
            ws02.SetTrackingStateForEditorTest(TrackingState.TrackingLost);
            router.RefreshActiveTarget();
            Assert.AreEqual(ws01, router.ActiveTarget);
            Assert.IsFalse(router.IsTracked);
        }

        [Test]
        public void Router_WhenExplicitTargetsEmpty_UsesActiveTargetsRegistry()
        {
            var ws01 = CreateTargetOrigin(NewTestTargetId("ws01_reg"), withGraphRoot: true);
            var ws02 = CreateTargetOrigin(NewTestTargetId("ws02_reg"), withGraphRoot: true);

            var routerGo = new GameObject("TestRegistryRouter");
            _createdObjects.Add(routerGo);
            var router = routerGo.AddComponent<ActiveTargetOriginRouter>();

            try
            {
                ws01.SetActiveRegistryForEditorTest(true);
                ws02.SetActiveRegistryForEditorTest(true);
                ws02.SetTrackingStateForEditorTest(TrackingState.Tracked);
                router.RefreshActiveTarget();

                Assert.AreEqual(ws02, router.ActiveTarget);
                Assert.IsTrue(router.IsTracked);
                Assert.AreNotEqual(ws01, router.ActiveTarget);
            }
            finally
            {
                ws01.SetActiveRegistryForEditorTest(false);
                ws02.SetActiveRegistryForEditorTest(false);
            }
        }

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
            Assert.AreEqual(0, count0);
            Assert.AreEqual(3, snapshot.Count);
            Assert.IsTrue(snapshot[0].IsSelected);
            Assert.IsFalse(snapshot[1].IsSelected);
            Assert.AreEqual("○WS-01 · ○WS-02 · ○WS-03", RuntimeCalibrationOverlay.FormatCompactSignalLine(snapshot));

            ws01.SetTrackingStateForEditorTest(TrackingState.Tracked);
            ws02.SetTrackingStateForEditorTest(TrackingState.ExtendedTracked);
            var count2 = RuntimeCalibrationOverlay.BuildMarkerSignalSnapshot(targets, ws02, snapshot);
            Assert.AreEqual(2, count2);
            Assert.IsTrue(snapshot[0].IsDetected);
            Assert.IsTrue(snapshot[1].IsDetected);
            Assert.IsFalse(snapshot[2].IsDetected);
            Assert.AreEqual("●WS-01 · ◐WS-02 · ○WS-03", RuntimeCalibrationOverlay.FormatCompactSignalLine(snapshot));

            ws03.SetTrackingStateForEditorTest(TrackingState.Tracked);
            var count3 = RuntimeCalibrationOverlay.BuildMarkerSignalSnapshot(targets, ws03, snapshot);
            Assert.AreEqual(3, count3);
            Assert.AreEqual("●WS-01 · ◐WS-02 · ●WS-03", RuntimeCalibrationOverlay.FormatCompactSignalLine(snapshot));
        }

        private Camera CreateTopDownTestCamera()
        {
            var camGo = new GameObject("TestTopDownCamera");
            _createdObjects.Add(camGo);
            camGo.transform.position = new Vector3(0f, 0.5f, 0f);
            camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.aspect = 1f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 100f;
            return cam;
        }

        [Test]
        public void Router_WithCamera_PrefersCenteredTrackedTargetAndRespectsMargin()
        {
            var cam = CreateTopDownTestCamera();
            var ws01 = CreateTargetOrigin(NewTestTargetId("cam_ws01"), withGraphRoot: false);
            var ws03 = CreateTargetOrigin(NewTestTargetId("cam_ws03"), withGraphRoot: false);

            ws01.transform.position = new Vector3(-0.20f, 0f, 0f); // gần rìa trái khung hình
            ws03.transform.position = new Vector3(0f, 0f, 0f);     // chính giữa tâm camera

            var routerGo = new GameObject("TestCameraRouter");
            _createdObjects.Add(routerGo);
            var router = routerGo.AddComponent<ActiveTargetOriginRouter>();
            router.SetCameraForTest(cam);
            router.SetExplicitTargets(new[] { ws01, ws03 });

            ws01.SetTrackingStateForEditorTest(TrackingState.Tracked);
            router.RefreshActiveTarget();
            Assert.AreEqual(ws01, router.ActiveTarget);

            // Cả hai cùng Tracked nhưng ws03 nằm giữa tâm camera (> 0.08 biên) -> chuyển sang ws03
            ws03.SetTrackingStateForEditorTest(TrackingState.Tracked);
            router.RefreshActiveTarget();
            Assert.AreEqual(ws03, router.ActiveTarget);

            // Khi ws01 dời lại gần tâm (chênh lệch < 0.08) -> hysteresis giữ nguyên ws03
            ws03.transform.position = new Vector3(0.02f, 0f, 0f);
            ws01.transform.position = new Vector3(0f, 0f, 0f);
            router.RefreshActiveTarget();
            Assert.AreEqual(ws03, router.ActiveTarget);
        }

        [Test]
        public void Router_WithCamera_IgnoresOffscreenExtendedTrackedTarget()
        {
            var cam = CreateTopDownTestCamera();
            var ws01 = CreateTargetOrigin(NewTestTargetId("off_ws01"), withGraphRoot: false);
            var ws03 = CreateTargetOrigin(NewTestTargetId("off_ws03"), withGraphRoot: false);

            ws01.transform.position = new Vector3(5.0f, 0f, 0f); // ngoài hẳn khung hình
            ws03.transform.position = new Vector3(0f, 0f, 0f);   // trong tâm khung hình

            var routerGo = new GameObject("TestOffscreenRouter");
            _createdObjects.Add(routerGo);
            var router = routerGo.AddComponent<ActiveTargetOriginRouter>();
            router.SetCameraForTest(cam);
            router.SetExplicitTargets(new[] { ws01, ws03 });

            // ws01 ở ngoài khung hình nhưng đang ExtendedTracked, ws03 mất dấu: không giữ nhầm ws01 là IsTracked = true
            ws01.SetTrackingStateForEditorTest(TrackingState.ExtendedTracked);
            ws03.SetTrackingStateForEditorTest(TrackingState.TrackingLost);
            router.RefreshActiveTarget();
            Assert.IsFalse(router.IsTracked);

            // Nếu ws03 trong khung hình chuyển sang ExtendedTracked (che tay) thì giữ bám đúng ws03
            ws03.SetTrackingStateForEditorTest(TrackingState.ExtendedTracked);
            router.RefreshActiveTarget();
            Assert.AreEqual(ws03, router.ActiveTarget);
            Assert.IsTrue(router.IsTracked);
        }

        [Test]
        public void Router_DwellDebounceAndManualLock_FiltersBriefFlickerAndHonorsLock()
        {
            var cam = CreateTopDownTestCamera();
            var ws01 = CreateTargetOrigin(NewTestTargetId("dwell_ws01"), withGraphRoot: false);
            var ws03 = CreateTargetOrigin(NewTestTargetId("dwell_ws03"), withGraphRoot: false);

            ws01.transform.position = new Vector3(-0.20f, 0f, 0f);
            ws03.transform.position = new Vector3(0f, 0f, 0f);

            var routerGo = new GameObject("TestDwellRouter");
            _createdObjects.Add(routerGo);
            var router = routerGo.AddComponent<ActiveTargetOriginRouter>();
            router.SetCameraForTest(cam);
            router.SetExplicitTargets(new[] { ws01, ws03 });

            ws01.SetTrackingStateForEditorTest(TrackingState.Tracked);
            router.RefreshActiveTarget(1.00f, applyDwell: false);
            Assert.AreEqual(ws01, router.ActiveTarget);

            // ws03 mới lóe Tracked ở t=1.10s (chưa đủ 0.25s dwell) -> chưa chuyển
            ws03.SetTrackingStateForEditorTest(TrackingState.Tracked);
            router.RefreshActiveTarget(1.10f, applyDwell: true);
            Assert.AreEqual(ws01, router.ActiveTarget);

            router.RefreshActiveTarget(1.30f, applyDwell: true);
            Assert.AreEqual(ws01, router.ActiveTarget);

            // Đủ 0.25s ổn định (1.36s - 1.10s >= 0.25s) -> mới chuyển sang ws03
            router.RefreshActiveTarget(1.36f, applyDwell: true);
            Assert.AreEqual(ws03, router.ActiveTarget);

            // Khóa cứng vào ws03: dù ws03 mất dấu và ws01 nằm tâm vẫn giữ ws03 cho tới khi bỏ khóa
            router.SetLockedTarget(ws03);
            ws03.SetTrackingStateForEditorTest(TrackingState.TrackingLost);
            ws01.transform.position = new Vector3(0f, 0f, 0f);
            router.RefreshActiveTarget(2.00f, applyDwell: true);
            Assert.AreEqual(ws03, router.ActiveTarget);

            router.SetLockedTarget(null);
            router.RefreshActiveTarget(2.01f, applyDwell: false);
            Assert.AreEqual(ws01, router.ActiveTarget);
        }
    }
}
