using System;
using NUnit.Framework;
using UnityEngine;
using Vuforia;
using Grapher.Tracking.Calibration;
using Grapher.Tracking.Editor;

namespace Grapher.Tracking.Tests
{
    public class CalibrationManifestAndSyncTests : TrackingTestFixtureBase
    {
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
    }
}
