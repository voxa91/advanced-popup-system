using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Popups.Tests.Fakes;
using UnityEngine;
using UnityEngine.TestTools;

namespace Popups.Tests
{
    /// <summary>
    /// Tests for the content binder phase, LoadPolicy retry pipeline, OnFailure callback +
    /// fallback popup, and PopupLoadingCompleted firing on final failure.
    /// </summary>
    public sealed class PopupServiceLoadPolicyTests
    {
        // ── Test fakes ─────────────────────────────────────────────

        internal sealed class NoOpController : IPopupController
        {
            public UniTask InitializeAsync(IPopupContext ctx, CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public void Dispose() { }
        }

        // ── Content binder phase ───────────────────────────────────

        [UnityTest]
        public IEnumerator ContentBinder_RunsAfterAssetLoad_BeforeInitializeAsync() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var binder = new FakeContentBinder();
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FakeAssetSource(),
                ContentBinder = binder,
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            Assert.AreEqual(1, binder.BindCount, "ContentBinder should have been awaited exactly once.");
        });

        [UnityTest]
        public IEnumerator ContentBinder_FailureWithNoRetries_PopupCancelsLoadFailed() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var binder = new FakeContentBinder { FailAlways = true };
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FakeAssetSource(),
                ContentBinder = binder,
                LoadPolicy = LoadPolicy.NoRetries,
            };
            var h = svc.Show(req);
            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(2));

            Assert.AreEqual(PopupCancelReason.LoadFailed, result.CancelReason);
            Assert.AreEqual(1, binder.BindCount, "Default policy: 1 attempt.");
        });

        [UnityTest]
        public IEnumerator ContentBinder_ReceivesView() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            IPopupView capturedView = null;
            var binder = new FakeContentBinder { OnBind = v => capturedView = v };
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FakeAssetSource(),
                ContentBinder = binder,
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            Assert.IsNotNull(capturedView, "Binder should receive the instantiated view.");
            Assert.IsNotNull(capturedView.GameObject);
        });

        // ── Retries succeed after transient failure ────────────────

        [UnityTest]
        public IEnumerator AssetLoad_FailsTwiceThenSucceeds_OpensAfterRetries() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var source = new FlakyFakeAssetSource(failuresBeforeSuccess: 2);
            var policy = new LoadPolicy
            {
                MaxRetries = 3,
                RetryDelay = RetryDelayStrategy.Constant(TimeSpan.FromMilliseconds(20)),
            };
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = source,
                LoadPolicy = policy,
            };

            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(3));

            Assert.AreEqual(PopupState.Open, h.State);
            Assert.AreEqual(3, source.LoadCount, "2 failures + 1 success = 3 calls.");
        });

        [UnityTest]
        public IEnumerator ContentBinder_FailsOnceThenSucceeds_WithRetries() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var binder = new FakeContentBinder { FailOnce = true };
            var policy = new LoadPolicy
            {
                MaxRetries = 1,
                RetryDelay = RetryDelayStrategy.Constant(TimeSpan.FromMilliseconds(20)),
            };
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FakeAssetSource(),
                ContentBinder = binder,
                LoadPolicy = policy,
            };

            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(3));

            Assert.AreEqual(PopupState.Open, h.State);
            Assert.AreEqual(2, binder.BindCount, "FailOnce → 2 attempts total.");
        });

        // ── Retries exhausted → final failure ──────────────────────

        [UnityTest]
        public IEnumerator AllRetriesExhausted_ResolvesAsLoadFailed() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            // Source that always fails: 3 attempts total (1 + 2 retries) all fail.
            var source = new FlakyFakeAssetSource(failuresBeforeSuccess: 99);
            var policy = new LoadPolicy
            {
                MaxRetries = 2,
                RetryDelay = RetryDelayStrategy.Constant(TimeSpan.FromMilliseconds(10)),
            };
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = source,
                LoadPolicy = policy,
            };

            var h = svc.Show(req);
            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(3));

            Assert.AreEqual(PopupCancelReason.LoadFailed, result.CancelReason);
            Assert.AreEqual(3, source.LoadCount, "3 attempts (1 + 2 retries) before final failure.");
        });

        // ── OnFailure callback ─────────────────────────────────────

        [UnityTest]
        public IEnumerator OnFailure_FiredOnFinalFailureWithCorrectMetadata() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();

            PopupLoadFailure? captured = null;
            var policy = new LoadPolicy
            {
                MaxRetries = 1,
                RetryDelay = RetryDelayStrategy.Constant(TimeSpan.FromMilliseconds(10)),
                OnFailure = f => captured = f,
            };
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = FakeAssetSource.Failing("simulated asset failure"),
                LoadPolicy = policy,
            };

            var h = svc.Show(req);
            await h.Completion.Timeout(TimeSpan.FromSeconds(3));

            Assert.IsTrue(captured.HasValue, "OnFailure must fire on final failure.");
            Assert.AreEqual(typeof(NoOpController), captured.Value.ControllerType);
            Assert.AreEqual(2, captured.Value.AttemptsMade, "1 + 1 retry = 2 attempts.");
            Assert.AreEqual(PopupLoadPhase.AssetLoad, captured.Value.Phase);
            Assert.IsNotNull(captured.Value.Exception);
            Assert.AreEqual("simulated asset failure", captured.Value.Exception.Message);
        });

        [UnityTest]
        public IEnumerator OnFailure_PhaseIsContentBindWhenContentFails() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();

            PopupLoadFailure? captured = null;
            var policy = new LoadPolicy
            {
                MaxRetries = 0,
                OnFailure = f => captured = f,
            };
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FakeAssetSource(),
                ContentBinder = new FakeContentBinder { FailAlways = true },
                LoadPolicy = policy,
            };

            var h = svc.Show(req);
            await h.Completion.Timeout(TimeSpan.FromSeconds(2));

            Assert.IsTrue(captured.HasValue);
            Assert.AreEqual(PopupLoadPhase.ContentBind, captured.Value.Phase,
                "View was set before content binder failed → phase = ContentBind.");
        });

        // ── PopupLoadingCompleted fires on final failure ───────────

        [UnityTest]
        public IEnumerator PopupLoadingCompleted_FiresOnFinalFailure() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            int loadingCompletedCount = 0;
            svc.PopupLoadingCompleted += _ => loadingCompletedCount++;

            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = FakeAssetSource.Failing(),
                LoadPolicy = LoadPolicy.NoRetries,
            };

            var h = svc.Show(req);
            await h.Completion.Timeout(TimeSpan.FromSeconds(2));

            Assert.AreEqual(1, loadingCompletedCount,
                "PopupLoadingCompleted must fire exactly once even on final failure.");
        });

        // ── Fallback popup ─────────────────────────────────────────

        [UnityTest]
        public IEnumerator Fallback_ShownAfterPrimaryFails() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();

            // Fallback request — succeeds with a normal source.
            var fallbackRequest = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FakeAssetSource(),
            };

            var policy = new LoadPolicy
            {
                MaxRetries = 0,
                Fallback = fallbackRequest,
            };
            var primary = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = FakeAssetSource.Failing(),
                LoadPolicy = policy,
            };

            // Track all opened popups via service event.
            int openedCount = 0;
            svc.PopupOpened += _ => openedCount++;

            var hPrimary = svc.Show(primary);
            var primaryResult = await hPrimary.Completion.Timeout(TimeSpan.FromSeconds(2));
            Assert.AreEqual(PopupCancelReason.LoadFailed, primaryResult.CancelReason);

            // Fallback should have been queued and opened. Wait briefly.
            await UniTask.WaitUntil(() => openedCount >= 1).Timeout(TimeSpan.FromSeconds(2));
            Assert.GreaterOrEqual(openedCount, 1, "Fallback popup should have opened.");
        });

        [UnityTest]
        public IEnumerator NoFallback_OnlyPrimaryFinishes() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var policy = LoadPolicy.NoRetries;   // no Fallback

            int openedCount = 0;
            svc.PopupOpened += _ => openedCount++;

            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = FakeAssetSource.Failing(),
                LoadPolicy = policy,
            };
            var h = svc.Show(req);
            await h.Completion.Timeout(TimeSpan.FromSeconds(2));

            // Give a frame in case anything would queue.
            await UniTask.Yield();
            Assert.AreEqual(0, openedCount, "No fallback specified — nothing else opens.");
        });

        // ── RetryDelay strategy is invoked ─────────────────────────

        [UnityTest]
        public IEnumerator RetryDelayStrategy_InvokedBetweenAttempts() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();

            int delayCallCount = 0;
            var customStrategy = new TestDelayStrategy(attempt =>
            {
                delayCallCount++;
                return TimeSpan.FromMilliseconds(10);
            });

            var policy = new LoadPolicy
            {
                MaxRetries = 2,
                RetryDelay = customStrategy,
            };
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FlakyFakeAssetSource(failuresBeforeSuccess: 99),
                LoadPolicy = policy,
            };

            var h = svc.Show(req);
            await h.Completion.Timeout(TimeSpan.FromSeconds(3));

            Assert.AreEqual(2, delayCallCount,
                "RetryDelay should be queried between attempts (after attempts 1 and 2, not after the last).");
        });

        private sealed class TestDelayStrategy : IRetryDelayStrategy
        {
            private readonly Func<int, TimeSpan> _f;
            public TestDelayStrategy(Func<int, TimeSpan> f) => _f = f;
            public TimeSpan GetDelay(int attemptNumber) => _f(attemptNumber);
        }
    }
}
