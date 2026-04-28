#if UNITY_EDITOR
using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Popups.Diagnostics;
using Popups.Tests.Fakes;
using UnityEngine.TestTools;

namespace Popups.Tests
{
    public sealed class PopupServiceDebugRegistryTests
    {
        // Test fakes
        internal sealed class NoOpController : IPopupController, IPopupAssetProvider
        {
            public IPopupAssetSource GetAssetSource() => new FakeAssetSource();
            public UniTask InitializeAsync(IPopupContext ctx, CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public void Dispose() { }
        }

        [SetUp]
        public void SetUp() => PopupServiceDebugRegistry.ClearForTests();

        [TearDown]
        public void TearDown() => PopupServiceDebugRegistry.ClearForTests();

        // ── Registry lifecycle ─────────────────────────────────────

        [Test]
        public void NewService_RegistersItself()
        {
            using var svc = new PopupService();
            var instances = PopupServiceDebugRegistry.ActiveInstances;
            Assert.AreEqual(1, instances.Count);
            Assert.AreSame(svc, instances[0]);
        }

        [Test]
        public void DisposedService_Unregisters()
        {
            var svc = new PopupService();
            Assert.AreEqual(1, PopupServiceDebugRegistry.ActiveInstances.Count);
            svc.Dispose();
            Assert.AreEqual(0, PopupServiceDebugRegistry.ActiveInstances.Count);
        }

        [Test]
        public void MultipleServices_AllRegistered()
        {
            using var s1 = new PopupService();
            using var s2 = new PopupService();
            using var s3 = new PopupService();
            Assert.AreEqual(3, PopupServiceDebugRegistry.ActiveInstances.Count);
        }

        [Test]
        public void InstancesChanged_FiresOnRegister()
        {
            int callCount = 0;
            void Handler() => callCount++;
            PopupServiceDebugRegistry.InstancesChanged += Handler;
            try
            {
                using var svc = new PopupService();
                Assert.AreEqual(1, callCount);
            }
            finally
            {
                PopupServiceDebugRegistry.InstancesChanged -= Handler;
            }
        }

        [Test]
        public void InstancesChanged_FiresOnUnregister()
        {
            var svc = new PopupService();
            int callCount = 0;
            void Handler() => callCount++;
            PopupServiceDebugRegistry.InstancesChanged += Handler;
            try
            {
                svc.Dispose();
                Assert.AreEqual(1, callCount);
            }
            finally
            {
                PopupServiceDebugRegistry.InstancesChanged -= Handler;
            }
        }

        [Test]
        public void DoubleRegister_DoesNotDuplicate()
        {
            using var svc = new PopupService();
            // Manual extra register attempt — should be deduplicated.
            PopupServiceDebugRegistry.Register(svc);
            Assert.AreEqual(1, PopupServiceDebugRegistry.ActiveInstances.Count);
        }

        // ── Snapshot ───────────────────────────────────────────────

        [Test]
        public void Snapshot_Empty_WhenNoActivePopups()
        {
            using var svc = new PopupService();
            var snapshot = svc.GetDebugSnapshot();
            Assert.AreEqual(0, snapshot.Count);
        }

        [UnityTest]
        public IEnumerator Snapshot_PopulatesFieldsForActivePopup() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(NoOpController) };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            var snapshot = svc.GetDebugSnapshot();
            Assert.AreEqual(1, snapshot.Count);

            var info = snapshot[0];
            Assert.AreEqual(h.Id, info.Id);
            Assert.AreEqual(typeof(NoOpController), info.ControllerType);
            Assert.AreEqual(PopupState.Open, info.State);
            Assert.AreEqual(PopupDisplayMode.Regular, info.DisplayMode);
            Assert.AreEqual(0, info.Priority);
            Assert.AreSame(h, info.Handle);
            Assert.IsNotNull(info.ViewGameObject);
            Assert.IsFalse(info.HasContentBinder);
            Assert.IsFalse(info.HasBackdrop);
        });

        [UnityTest]
        public IEnumerator Snapshot_HasBackdrop_WhenRequestSpecifiesOne() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                Backdrop = PopupBackdrop.Default,
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            var info = svc.GetDebugSnapshot()[0];
            Assert.IsTrue(info.HasBackdrop);
            Assert.IsNotNull(info.BackdropGameObject);
        });

        [UnityTest]
        public IEnumerator Snapshot_RemovesPopupAfterClose() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(NoOpController) };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            Assert.AreEqual(1, svc.GetDebugSnapshot().Count);

            h.RequestClose();
            await h.Completion.Timeout(TimeSpan.FromSeconds(2));

            Assert.AreEqual(0, svc.GetDebugSnapshot().Count);
        });
    }
}
#endif
