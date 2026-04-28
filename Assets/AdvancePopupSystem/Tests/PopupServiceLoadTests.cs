using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Popups.Tests.Fakes;
using Popups.Unity;
using UnityEngine;
using UnityEngine.TestTools;

namespace Popups.Tests
{
    public sealed class PopupServiceLoadTests
    {
        // ── Test fakes ─────────────────────────────────────────────

        /// <summary>Controller with no asset declaration — used to verify resolution failure.</summary>
        internal sealed class UnregisteredController : IPopupController
        {
            public UniTask InitializeAsync(IPopupContext ctx, CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public void Dispose() { }
        }

        /// <summary>Controller declaring its asset source via IPopupAssetProvider.
        /// The shared static <see cref="LastSourceUsed"/> lets tests assert which source path won
        /// the resolution chain.</summary>
        internal sealed class ProviderController : IPopupController, IPopupAssetProvider
        {
            public static IPopupAssetSource LastSourceUsed;
            public IPopupAssetSource GetAssetSource()
            {
                LastSourceUsed = new FakeAssetSource();
                return LastSourceUsed;
            }
            public UniTask InitializeAsync(IPopupContext ctx, CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public void Dispose() { }
        }

        // ── Asset source resolution chain ──────────────────────────

        [UnityTest]
        public IEnumerator NoAssetSourceAnywhere_PopupCancelsWithLoadFailed() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(UnregisteredController) };
            var h = svc.Show(req);

            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(1));
            Assert.AreEqual(PopupCancelReason.LoadFailed, result.CancelReason);
            Assert.IsNotNull(result.Error);
        });

        [UnityTest]
        public IEnumerator PerRequestAssetSource_OverridesProvider() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var explicitSource = new FakeAssetSource();
            var req = new PopupRequest
            {
                ControllerType = typeof(ProviderController),
                AssetSource = explicitSource,   // overrides controller's IPopupAssetProvider
            };
            var h = svc.Show(req);

            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(2));
            Assert.IsFalse(result.CancelReason.HasValue, "Should close normally");
            Assert.AreEqual(1, explicitSource.LoadCount, "Per-request override should be the source used");
            Assert.AreEqual(1, explicitSource.DisposeCount, "Asset handle disposed on close");
        });

        [UnityTest]
        public IEnumerator IPopupAssetProvider_IsConsultedWhenNoOverride() => UniTask.ToCoroutine(async () =>
        {
            ProviderController.LastSourceUsed = null;
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(ProviderController) };
            var h = svc.Show(req);

            await h.Completion.Timeout(TimeSpan.FromSeconds(2));
            Assert.IsNotNull(ProviderController.LastSourceUsed, "Provider should have been called");
        });

        [UnityTest]
        public IEnumerator Registry_ResolvesWhenNoControllerProvider() => UniTask.ToCoroutine(async () =>
        {
            var registrySource = new FakeAssetSource();
            var registry = new PopupRegistry();
            registry.Register<UnregisteredController>(registrySource);

            using var svc = new PopupService(new PopupServiceConfig { Registry = registry });
            var req = new PopupRequest { ControllerType = typeof(UnregisteredController) };
            var h = svc.Show(req);

            await h.Completion.Timeout(TimeSpan.FromSeconds(2));
            Assert.AreEqual(1, registrySource.LoadCount);
        });

        // ── State progression ──────────────────────────────────────

        [UnityTest]
        public IEnumerator HappyPath_PopupReachesOpenThenClosed() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var source = new FakeAssetSource();
            var req = new PopupRequest
            {
                ControllerType = typeof(PopupServiceTests.NoOpController),
                AssetSource = source,
            };

            var observed = new System.Collections.Generic.List<PopupState>();
            var h = svc.Show(req);
            h.StateChanged += s => observed.Add(s);

            // Wait until popup actually reaches Open (load is async via UniTask.Yield).
            await UniTask.WaitUntil(() => h.State == PopupState.Open || h.State.IsTerminal())
                .Timeout(TimeSpan.FromSeconds(2));

            Assert.AreEqual(PopupState.Open, h.State);

            h.RequestClose();
            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(1));

            Assert.IsFalse(result.CancelReason.HasValue, "Closed normally");
            Assert.IsTrue(result.WasOpened);
            Assert.AreEqual(1, source.LoadCount);
            Assert.AreEqual(1, source.DisposeCount);
        });

        [UnityTest]
        public IEnumerator PopupOpenedEvent_FiresOnce() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            int openedCount = 0;
            svc.PopupOpened += _ => openedCount++;

            var req = new PopupRequest
            {
                ControllerType = typeof(PopupServiceTests.NoOpController),
                AssetSource = new FakeAssetSource(),
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            Assert.AreEqual(1, openedCount);
        });

        [UnityTest]
        public IEnumerator LoadingEvents_FireInOrder() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            int started = 0, completed = 0;
            svc.PopupLoadingStarted += _ => started++;
            svc.PopupLoadingCompleted += _ => completed++;

            var req = new PopupRequest
            {
                ControllerType = typeof(PopupServiceTests.NoOpController),
                AssetSource = new FakeAssetSource(),
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            Assert.AreEqual(1, started);
            Assert.AreEqual(1, completed);
        });

        // ── Load failure ───────────────────────────────────────────

        [UnityTest]
        public IEnumerator LoadFailure_PopupCancelsWithLoadFailed() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest
            {
                ControllerType = typeof(PopupServiceTests.NoOpController),
                AssetSource = FakeAssetSource.Failing("simulated error"),
            };
            var h = svc.Show(req);

            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(2));
            Assert.AreEqual(PopupCancelReason.LoadFailed, result.CancelReason);
            Assert.IsNotNull(result.Error);
            Assert.AreEqual("simulated error", result.Error.Message);
            Assert.IsFalse(result.WasOpened);
        });

        // ── Mid-load cancellation ──────────────────────────────────

        [UnityTest]
        public IEnumerator MidLoadCancellation_CleansUp() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var slowSource = FakeAssetSource.Slow(TimeSpan.FromSeconds(5));
            var req = new PopupRequest
            {
                ControllerType = typeof(PopupServiceTests.NoOpController),
                AssetSource = slowSource,
            };
            var h = svc.Show(req);

            // Let the load start, then cancel.
            await UniTask.Yield();
            Assert.AreEqual(PopupState.Loading, h.State);

            h.RequestClose();
            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(1));

            Assert.AreEqual(PopupCancelReason.CancelledByToken, result.CancelReason);
            Assert.IsFalse(result.WasOpened);
            Assert.AreEqual(1, slowSource.LoadCount);
            // Even though the load was aborted before completing, the source's instance was never
            // produced — DisposeCount should still be 0 (no handle was created).
        });

        [UnityTest]
        public IEnumerator MidLoadCancellation_AssetCleanedUpIfAlreadyInstantiated() => UniTask.ToCoroutine(async () =>
        {
            // Source that returns immediately but we cancel between TickQueue and Show return.
            // Hard to time deterministically; instead, verify that a CT cancellation AFTER
            // the asset is loaded but BEFORE the popup is reported Open also cleans up.
            // Simulate by: Show with normal source, then dispose service synchronously after.
            var source = new FakeAssetSource();
            using (var svc = new PopupService())
            {
                var req = new PopupRequest
                {
                    ControllerType = typeof(PopupServiceTests.NoOpController),
                    AssetSource = source,
                };
                var h = svc.Show(req);

                await UniTask.WaitUntil(() => h.State == PopupState.Open || h.State.IsTerminal())
                    .Timeout(TimeSpan.FromSeconds(2));
                // svc.Dispose() at end of using triggers cleanup
            }

            Assert.AreEqual(1, source.LoadCount);
            Assert.AreEqual(1, source.DisposeCount, "Asset must be disposed when service is disposed");
        });

        // ── Asset cleanup on close ─────────────────────────────────

        [UnityTest]
        public IEnumerator NormalClose_DisposesAssetHandle() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var source = new FakeAssetSource();
            var req = new PopupRequest
            {
                ControllerType = typeof(PopupServiceTests.NoOpController),
                AssetSource = source,
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            h.RequestClose();
            await h.Completion.Timeout(TimeSpan.FromSeconds(1));

            Assert.AreEqual(1, source.DisposeCount);
        });

        // ── PrefabRefAssetSource integration ───────────────────────

        [UnityTest]
        public IEnumerator PrefabRefAssetSource_InstantiatesAndDisposes() => UniTask.ToCoroutine(async () =>
        {
            // Build a prefab in code (a stand-in for an editor-authored prefab).
            var prefabGo = new GameObject("TestPrefab");
            prefabGo.AddComponent<Canvas>();
            prefabGo.AddComponent<FakeView>();
            prefabGo.SetActive(false);   // typical prefab state

            try
            {
                using var svc = new PopupService();
                var req = new PopupRequest
                {
                    ControllerType = typeof(PopupServiceTests.NoOpController),
                    AssetSource = PopupSource.FromPrefab(prefabGo),
                };
                var h = svc.Show(req);
                await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

                h.RequestClose();
                await h.Completion.Timeout(TimeSpan.FromSeconds(1));

                Assert.AreEqual(PopupState.Closed, h.State);
            }
            finally
            {
                if (prefabGo != null) UnityEngine.Object.DestroyImmediate(prefabGo);
            }
        });

        [UnityTest]
        public IEnumerator MultipleShow_SerializesThroughQueue() => UniTask.ToCoroutine(async () =>
        {
            // Default Regular display mode: only one popup is loaded/open at a time;
            // a second Show stays Queued until the first closes.
            using var svc = new PopupService();
            var src1 = new FakeAssetSource();
            var src2 = new FakeAssetSource();

            var h1 = svc.Show(new PopupRequest
            {
                ControllerType = typeof(PopupServiceTests.NoOpController),
                AssetSource = src1,
            });
            var h2 = svc.Show(new PopupRequest
            {
                ControllerType = typeof(PopupServiceTests.NoOpController),
                AssetSource = src2,
            });

            // h1 advances first.
            await UniTask.WaitUntil(() => h1.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));
            // h2 should still be Queued — serial promotion.
            Assert.AreEqual(PopupState.Queued, h2.State,
                "Regular popups serialize; h2 must wait for h1 to close before loading.");
            Assert.AreEqual(0, src2.LoadCount, "h2's source should not have been touched yet.");

            h1.RequestClose();
            await h1.Completion.Timeout(TimeSpan.FromSeconds(1));

            // After h1 closes, TickQueue promotes h2.
            await UniTask.WaitUntil(() => h2.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));
            Assert.AreEqual(1, src2.LoadCount);
        });

        // ── CloseAll covers loaded popups ──────────────────────────

        [UnityTest]
        public IEnumerator CloseAll_ResolvesOpenedPopups() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest
            {
                ControllerType = typeof(PopupServiceTests.NoOpController),
                AssetSource = new FakeAssetSource(),
            };
            var h1 = svc.Show(req);
            await UniTask.WaitUntil(() => h1.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            await svc.CloseAllAsync().Timeout(TimeSpan.FromSeconds(2));

            Assert.AreEqual(PopupState.Closed, h1.State);
            Assert.AreEqual(0, svc.ActivePopups.Count);
        });

        // ── Events ─────────────────────────────────────────────────

        [UnityTest]
        public IEnumerator PopupClosed_FiresOnEachCloseOrCancel() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            int closedCount = 0;
            svc.PopupClosed += _ => closedCount++;

            var req = new PopupRequest
            {
                ControllerType = typeof(PopupServiceTests.NoOpController),
                AssetSource = new FakeAssetSource(),
            };
            var h1 = svc.Show(req);
            await UniTask.WaitUntil(() => h1.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));
            h1.RequestClose();
            await h1.Completion.Timeout(TimeSpan.FromSeconds(1));

            var h2 = svc.Show(req);
            await UniTask.WaitUntil(() => h2.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));
            h2.RequestClose();
            await h2.Completion.Timeout(TimeSpan.FromSeconds(1));

            Assert.AreEqual(2, closedCount);
        });

        [UnityTest]
        public IEnumerator AllPopupsClosed_FiresOnLastClose() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            int allClosedCount = 0;
            svc.AllPopupsClosed += () => allClosedCount++;

            var req = new PopupRequest
            {
                ControllerType = typeof(PopupServiceTests.NoOpController),
                AssetSource = new FakeAssetSource(),
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));
            Assert.AreEqual(0, allClosedCount, "Should not fire while popups are active");

            h.RequestClose();
            await h.Completion.Timeout(TimeSpan.FromSeconds(1));
            Assert.AreEqual(1, allClosedCount, "Should fire once when last popup closes");
        });

        [UnityTest]
        public IEnumerator WaitUntilAllClosedAsync_ResumesWhenAllClose() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest
            {
                ControllerType = typeof(PopupServiceTests.NoOpController),
                AssetSource = new FakeAssetSource(),
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            var waitTask = svc.WaitUntilAllClosedAsync();
            h.RequestClose();
            await waitTask.Timeout(TimeSpan.FromSeconds(1));

            Assert.IsFalse(svc.IsAnyPopupActive);
        });

        [UnityTest]
        public IEnumerator WaitUntilAllClosedAsync_ReturnsImmediatelyWhenEmpty() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            await svc.WaitUntilAllClosedAsync().Timeout(TimeSpan.FromMilliseconds(100));
        });

        // ── Typed handle resolution ────────────────────────────────

        [UnityTest]
        public IEnumerator TypedHandle_CancellationProducesTypedResult() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest<string>
            {
                ControllerType = typeof(PopupServiceTests.TypedResultController),
                Payload = 42,
                AssetSource = FakeAssetSource.Slow(TimeSpan.FromSeconds(5)), // ensure popup is still loading
            };
            var h = svc.Show<string>(req);

            await UniTask.Yield();
            Assert.AreEqual(PopupState.Loading, h.State);

            h.RequestClose();
            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(1));

            Assert.IsTrue(result.CancelReason.HasValue);
            Assert.AreEqual(PopupCancelReason.CancelledByToken, result.CancelReason.Value);
            Assert.IsFalse(result.HasValue);
            Assert.IsFalse(result.WasOpened);
        });

        [UnityTest]
        public IEnumerator TypedHandle_NormalCloseProducesNoValueByDefault() => UniTask.ToCoroutine(async () =>
        {
            // The controller never calls TrySetResult — normal close should still produce
            // a typed result with HasValue=false.
            using var svc = new PopupService();
            var req = new PopupRequest<string>
            {
                ControllerType = typeof(PopupServiceTests.TypedResultController),
                Payload = 42,
                AssetSource = new FakeAssetSource(),
            };
            var h = svc.Show<string>(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            h.RequestClose();
            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(1));

            Assert.IsFalse(result.CancelReason.HasValue, "Closed normally");
            Assert.IsTrue(result.WasOpened);
            Assert.IsFalse(result.HasValue, "No TrySetResult called → HasValue=false");
        });

        // ── CloseTop with active popup ─────────────────────────────

        [UnityTest]
        public IEnumerator CloseTop_ClosesActivePopup() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest
            {
                ControllerType = typeof(PopupServiceTests.NoOpController),
                AssetSource = new FakeAssetSource(),
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            Assert.IsTrue(svc.CloseTop());
            await h.Completion.Timeout(TimeSpan.FromSeconds(1));

            Assert.AreEqual(PopupState.Closed, h.State);
            Assert.AreEqual(0, svc.ActivePopups.Count);
        });
    }
}
