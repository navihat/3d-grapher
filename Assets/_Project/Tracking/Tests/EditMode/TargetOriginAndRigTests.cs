using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Vuforia;
using Grapher.Tracking.Calibration;

namespace Grapher.Tracking.Tests
{
    public class TargetOriginAndRigTests : TrackingTestFixtureBase
    {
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
        public void TargetOrigin_RepeatedDirectFramesUpdateTimeWithoutRepeatingEvents()
        {
            var target = CreateTargetOrigin("WS-01", true);
            var transitions = new List<TrackingState>();
            target.OnTrackingStatusChanged += change => transitions.Add(change.CurrentState);
            target.SetTrackingStateForEditorTest(TrackingState.Tracked, 0f);
            target.SetTrackingStateForEditorTest(TrackingState.Tracked, 10f);
            target.SetTrackingStateForEditorTest(TrackingState.ExtendedTracked, 10.1f);
            target.SetTrackingStateForEditorTest(TrackingState.ExtendedTracked, 15f);
            Assert.AreEqual(10f, target.LastDirectTime);
            CollectionAssert.AreEqual(new[] { TrackingState.Tracked, TrackingState.ExtendedTracked }, transitions);
        }

        [Test]
        public void TargetOrigin_ResumeAndObserverReactivationRequireFreshObservation()
        {
            var target = CreateTargetOrigin("WS-01", true);
            var observer = target.GetComponent<ImageTargetBehaviour>();
            var pause = typeof(TargetOrigin).GetMethod("OnApplicationPause",
                BindingFlags.Instance | BindingFlags.NonPublic);
            target.SetTrackingStateForEditorTest(TrackingState.Tracked, 3f);
            var router = CreateWorksheetRouter(target);
            router.RequestWorksheet("WS-01");
            Assert.IsTrue(router.GetWorksheetSnapshot().CanScan);
            pause.Invoke(target, new object[] { true });
            target.SetTrackingStateForEditorTest(TrackingState.Tracked, 4f);
            pause.Invoke(target, new object[] { false });
            Assert.IsFalse(router.GetWorksheetSnapshot().CanScan);
            Assert.IsNull(target.LastDirectTime);
            target.SetTrackingStateForEditorTest(TrackingState.Tracked, 5f);
            Assert.IsTrue(router.GetWorksheetSnapshot().CanScan);
            observer.enabled = false;
            Assert.IsFalse(target.IsTracked);
            target.SetTrackingStateForEditorTest(TrackingState.Tracked, 6f);
            observer.enabled = true;
            Assert.IsFalse(router.GetWorksheetSnapshot().CanScan);
            target.SetTrackingStateForEditorTest(TrackingState.Tracked, 7f);
            Assert.AreEqual(7f, router.GetWorksheetSnapshot().LastDirectTime);
        }

        [Test]
        public void TargetOrigin_ObserverCallbacksAndWorldUpdates_RespectPauseAndDisable()
        {
            // EditMode không tự chạy vòng đời MonoBehaviour. Dùng observer thật, không khởi động camera.
            var target = CreateTargetOrigin(NewTestTargetId("lifecycle"), true);
            var observer = target.GetComponent<ImageTargetBehaviour>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            void Invoke(string method, params object[] args) =>
                typeof(TargetOrigin).GetMethod(method, flags).Invoke(target, args);
            void SetStatus(Status status) =>
                typeof(ObserverBehaviour).GetMethod("SetTargetStatus", flags)
                    .Invoke(observer, new object[] { new TargetStatus(status, StatusInfo.NORMAL) });

            Invoke("Awake");
            for (var cycle = 0; cycle < 2; cycle++)
            {
                Invoke("OnEnable");
                try
                {
                    CollectionAssert.Contains(TargetOrigin.ActiveTargets, target);
                    Invoke("HandleEnginePause", false);
                    SetStatus(Status.TRACKED);
                    Assert.IsFalse(target.IsTracked);
                    Invoke("HandleWorldUpdated");
                    Assert.AreEqual(TrackingState.Tracked, target.CurrentState);
                    Invoke("OnApplicationPause", true);
                    Invoke("OnApplicationPause", false);
                    Assert.IsFalse(target.IsTracked);
                    Assert.IsNull(target.LastDirectTime);
                    Invoke("HandleWorldUpdated");
                    Assert.AreEqual(TrackingState.Tracked, target.CurrentState);
                    SetStatus(Status.EXTENDED_TRACKED);
                    Assert.AreEqual(TrackingState.ExtendedTracked, target.CurrentState);
                    SetStatus(Status.LIMITED);
                    Assert.AreEqual(TrackingState.TrackingLost, target.CurrentState);
                    SetStatus(Status.NO_POSE);
                    Assert.IsFalse(target.IsTracked);
                }
                finally
                {
                    Invoke("OnDisable");
                }
                CollectionAssert.DoesNotContain(TargetOrigin.ActiveTargets, target);
                Assert.IsNull(target.LastDirectTime);
                SetStatus(Status.TRACKED);
                Assert.IsFalse(target.IsTracked);
            }
        }
    }
}
