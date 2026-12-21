using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Grapher.Tracking.Tests
{
    public class ActiveTargetOriginRouterTests : TrackingTestFixtureBase
    {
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
