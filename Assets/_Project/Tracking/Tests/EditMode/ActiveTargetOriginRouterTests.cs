using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Vuforia;
using Grapher.Core;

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

        [Test]
        public void Worksheet_RequestOverridesCenterAndLock_ThenReturnsToAuto()
        {
            var edge = CreateTargetOrigin("WS-01", true);
            var center = CreateTargetOrigin("WS-02", true);
            edge.transform.position = new Vector3(0.24f, 0f, 0f);
            edge.SetTrackingStateForEditorTest(TrackingState.Tracked, 0f);
            center.SetTrackingStateForEditorTest(TrackingState.Tracked);
            var router = CreateWorksheetRouter(center, edge);
            router.SetLockedTarget(center);
            IWorksheetTracking tracking = router;
            var switches = 0;
            router.ActiveTargetChanged += (_, _) => switches++;

            tracking.RequestWorksheet("ws-01");
            router.SetLockedTarget(center);
            router.RefreshActiveTarget(0.01f, true);
            tracking.RequestWorksheet("ws-01");
            var snapshot = tracking.GetWorksheetSnapshot();
            Assert.IsTrue(snapshot.CanScan);
            Assert.AreEqual("ws-01", snapshot.RequestedId);
            Assert.AreEqual("WS-01", snapshot.ResolvedId);
            Assert.AreEqual("WS-02", snapshot.OtherDirectId);
            Assert.AreEqual(0f, snapshot.LastDirectTime);
            Assert.AreSame(edge.GraphRoot, snapshot.Origin);
            Assert.AreSame(edge, router.ActiveTarget);
            Assert.IsNull(router.LockedTarget);
            Assert.AreEqual(1, switches);

            tracking.ClearWorksheetRequest();
            Assert.AreSame(center, router.ActiveTarget);
            Assert.IsNull(router.LockedTarget);
            Assert.IsFalse(tracking.GetWorksheetSnapshot().CanScan);
            Assert.AreEqual(2, switches);
        }

        [Test]
        public void Worksheet_LostExtendedAndDirect_UpdateImmediatelyWithoutChangingRoot()
        {
            var wanted = CreateTargetOrigin("WS-01", true);
            var other = CreateTargetOrigin("WS-02", true);
            wanted.SetTrackingStateForEditorTest(TrackingState.TrackingLost);
            other.SetTrackingStateForEditorTest(TrackingState.Tracked);
            var router = CreateWorksheetRouter(other, wanted);
            router.RequestWorksheet("WS-01");
            var switches = 0;
            router.ActiveTargetChanged += (_, _) => switches++;
            var missing = router.GetWorksheetSnapshot();
            Assert.AreEqual(WorksheetTrackingState.Lost, missing.State);
            Assert.AreEqual("WS-02", missing.OtherDirectId);
            Assert.IsFalse(missing.CanScan);
            Assert.IsNull(missing.LastDirectTime);
            Assert.IsNull(missing.InViewport);

            wanted.SetTrackingStateForEditorTest(TrackingState.ExtendedTracked);
            var extended = router.GetWorksheetSnapshot();
            Assert.IsTrue(router.IsTracked, "ITargetOrigin giữ hành vi cũ cho Extended trong khung.");
            Assert.AreEqual(WorksheetTrackingState.Extended, extended.State);
            Assert.AreEqual("WS-02", extended.OtherDirectId);
            Assert.AreSame(wanted.GraphRoot, extended.Origin);
            Assert.IsFalse(extended.CanScan);
            wanted.SetTrackingStateForEditorTest(TrackingState.Tracked, 2f);
            Assert.IsTrue(router.GetWorksheetSnapshot().CanScan);
            Assert.IsFalse(extended.CanScan, "Bản đọc trước không được thay đổi theo lần đọc sau.");
            Assert.AreEqual(0, switches);
        }

        [Test]
        public void Worksheet_AllExtendedNeverConfirmANewScan_EvenAfterSwitchingLessons()
        {
            var first = CreateTargetOrigin("WS-01", true);
            var second = CreateTargetOrigin("WS-02", true);
            var third = CreateTargetOrigin("WS-03", true);
            var router = CreateWorksheetRouter(first, second, third);
            foreach (var target in new[] { first, second, third })
            {
                target.SetTrackingStateForEditorTest(TrackingState.ExtendedTracked);
            }
            foreach (var target in new[] { first, third, first })
            {
                router.RequestWorksheet(target.TargetId);
                var snapshot = router.GetWorksheetSnapshot();
                Assert.IsFalse(snapshot.CanScan);
                Assert.IsNull(snapshot.OtherDirectId);
                Assert.AreSame(target.GraphRoot, snapshot.Origin);
                Assert.IsNull(snapshot.LastDirectTime);
            }
            third.SetTrackingStateForEditorTest(TrackingState.Tracked, 7f);
            Assert.IsFalse(router.GetWorksheetSnapshot().CanScan);
            router.RequestWorksheet(third.TargetId);
            Assert.IsTrue(router.GetWorksheetSnapshot().CanScan);
            router.RequestWorksheet(first.TargetId);
            Assert.IsFalse(router.GetWorksheetSnapshot().CanScan);
        }

        [Test]
        public void Worksheet_OtherMarkerMustBeDirectAndInFrame_ViewportHasNoPadding()
        {
            var first = CreateTargetOrigin("WS-01", true);
            var second = CreateTargetOrigin("WS-02", true);
            var third = CreateTargetOrigin("WS-03", true);
            first.transform.position = new Vector3(0.32f, 0f, 0f);
            second.transform.position = new Vector3(0.2f, 0f, 0f);
            first.SetTrackingStateForEditorTest(TrackingState.ExtendedTracked);
            second.SetTrackingStateForEditorTest(TrackingState.Tracked);
            third.SetTrackingStateForEditorTest(TrackingState.Tracked);
            var router = CreateWorksheetRouter(first, second, third);
            router.RequestWorksheet("WS-01");
            Assert.IsTrue(router.IsTracked, "Gốc trong biên mở rộng 0,12.");
            Assert.AreEqual(false, router.GetWorksheetSnapshot().InViewport);
            Assert.AreEqual("WS-03", router.GetWorksheetSnapshot().OtherDirectId);
            third.transform.position = new Vector3(0f, 1f, 0f);
            Assert.AreEqual("WS-02", router.GetWorksheetSnapshot().OtherDirectId);
            second.SetTrackingStateForEditorTest(TrackingState.ExtendedTracked);
            Assert.IsNull(router.GetWorksheetSnapshot().OtherDirectId);
        }

        [TestCase("missing", "Không tìm thấy phiếu đang bật")]
        [TestCase("duplicate", "Trùng mã phiếu")]
        [TestCase("root", "Thiếu GraphRoot")]
        [TestCase("foreignRoot", "GraphRoot không thuộc phiếu")]
        [TestCase("inactiveRoot", "GraphRoot đang tắt")]
        [TestCase("disabled", "Observer chưa sẵn sàng")]
        public void Worksheet_ConfigErrorDoesNotUseAnotherRoot_LogsOnlyOnce(string scenario, string warning)
        {
            var first = CreateTargetOrigin(scenario == "missing" ? "WS-03" : "WS-01", scenario != "root");
            var other = CreateTargetOrigin(scenario == "duplicate" ? "ws-01" : "WS-02", true);
            first.SetTrackingStateForEditorTest(TrackingState.Tracked);
            other.SetTrackingStateForEditorTest(TrackingState.Tracked);
            if (scenario == "disabled")
            {
                first.GetComponent<ImageTargetBehaviour>().enabled = false;
            }
            if (scenario == "foreignRoot")
            {
                first.GraphRoot.SetParent(other.transform);
            }
            if (scenario == "inactiveRoot")
            {
                first.GraphRoot.gameObject.SetActive(false);
            }
            var router = CreateWorksheetRouter(first, other);
            var warnings = new List<string>();
            void CollectWarning(string message, string stack, LogType type)
            {
                if (type == LogType.Warning)
                {
                    warnings.Add(message);
                }
            }
            Application.logMessageReceived += CollectWarning;
            try
            {
                router.RequestWorksheet("WS-01");
                router.RefreshActiveTarget();
                var snapshot = router.GetWorksheetSnapshot();
                Assert.IsFalse(snapshot.CanScan);
                Assert.IsNull(snapshot.Origin);
                Assert.IsNull(snapshot.ResolvedId);
                Assert.IsNull(router.ActiveTarget);
                Assert.IsFalse(router.IsTracked);
                CollectionAssert.AreEqual(new[] { $"[Tracking] {warning} (WS-01)." }, warnings);
            }
            finally
            {
                Application.logMessageReceived -= CollectWarning;
            }
        }

        [Test]
        public void Worksheet_RegistryCanResolveLateAndLoseARoot_WithoutFallingBack()
        {
            var first = CreateTargetOrigin(NewTestTargetId("late"), true);
            var other = CreateTargetOrigin(NewTestTargetId("other"), true);
            first.SetTrackingStateForEditorTest(TrackingState.Tracked);
            other.SetTrackingStateForEditorTest(TrackingState.Tracked);
            var router = CreateWorksheetRouter();
            try
            {
                other.SetActiveRegistryForEditorTest(true);
                router.RequestWorksheet(first.TargetId);
                Assert.IsFalse(router.GetWorksheetSnapshot().CanScan);
                first.SetActiveRegistryForEditorTest(true);
                var before = router.GetWorksheetSnapshot();
                Assert.IsTrue(before.CanScan);
                Object.DestroyImmediate(first.GraphRoot.gameObject);
                Assert.IsFalse(before.CanScan);
                Assert.IsFalse(router.GetWorksheetSnapshot().CanScan);
                Assert.IsNull(router.ActiveTarget);
                first.EnsureGraphRootExists();
                Assert.AreSame(first.GraphRoot, router.GetWorksheetSnapshot().Origin);
            }
            finally
            {
                first.SetActiveRegistryForEditorTest(false);
                other.SetActiveRegistryForEditorTest(false);
            }
        }

        [Test]
        public void Worksheet_ObserverIsolation_EnablesOnlyRequestedObserverAndRestoresOnClear()
        {
            var ws01 = CreateTargetOrigin("WS-01", withGraphRoot: true);
            var ws02 = CreateTargetOrigin("WS-02", withGraphRoot: true);
            var ws03 = CreateTargetOrigin("WS-03", withGraphRoot: true);
            var ws04 = CreateTargetOrigin("WS-04", withGraphRoot: true);

            var obs01 = ws01.GetComponent<ImageTargetBehaviour>();
            var obs02 = ws02.GetComponent<ImageTargetBehaviour>();
            var obs03 = ws03.GetComponent<ImageTargetBehaviour>();
            var obs04 = ws04.GetComponent<ImageTargetBehaviour>();
            obs04.enabled = false;

            var router = CreateWorksheetRouter(ws01, ws02, ws03, ws04);
            router.ForceObserverIsolationForEditorTest = true;

            router.RequestWorksheet("WS-01");
            Assert.IsTrue(obs01.enabled);
            Assert.IsFalse(obs02.enabled);
            Assert.IsFalse(obs03.enabled);
            Assert.IsFalse(obs04.enabled);

            router.RequestWorksheet("WS-03");
            Assert.IsFalse(obs01.enabled);
            Assert.IsFalse(obs02.enabled);
            Assert.IsTrue(obs03.enabled);
            Assert.IsFalse(obs04.enabled);

            router.ClearWorksheetRequest();
            Assert.IsTrue(obs01.enabled);
            Assert.IsTrue(obs02.enabled);
            Assert.IsTrue(obs03.enabled);
            Assert.IsFalse(obs04.enabled, "Observer vốn bị tắt sẵn không được bật lại.");
        }
    }
}
