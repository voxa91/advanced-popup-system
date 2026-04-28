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
    public sealed class PopupServiceTransitionTests
    {
        // ── Test fakes ─────────────────────────────────────────────

        /// <summary>Controller that doesn't supply its own asset source — tests pass one
        /// via the request so we can build it with an attached transition component.</summary>
        internal sealed class NoOpController : IPopupController
        {
            public UniTask InitializeAsync(IPopupContext ctx, CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public void Dispose() { }
        }

        // ── In-transition is invoked between Opening and Open ──────

        [UnityTest]
        public IEnumerator InTransition_PlaysOnceDuringOpening() => UniTask.ToCoroutine(async () =>
        {
            ObservableTransition trans = null;
            var source = new FakeAssetSource(viewFactory: () =>
            {
                var go = new GameObject("FakePopup");
                go.AddComponent<Canvas>();
                trans = go.AddComponent<ObservableTransition>();
                trans.InDuration = TimeSpan.FromMilliseconds(80);
                go.AddComponent<FakeView>();
                return go;
            });

            using var svc = new PopupService();
            var h = svc.Show(new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = source,
            });

            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            Assert.NotNull(trans, "Transition should have been instantiated by the time popup opens.");
            Assert.AreEqual(1, trans.PlayInCount);
            Assert.AreEqual(0, trans.PlayOutCount);
            Assert.IsFalse(trans.InRunning, "PlayInAsync should have completed before reaching Open state.");
        });

        // ── Out-transition is invoked during Closing ───────────────

        [UnityTest]
        public IEnumerator OutTransition_PlaysOnceDuringClosing() => UniTask.ToCoroutine(async () =>
        {
            ObservableTransition trans = null;
            var source = new FakeAssetSource(viewFactory: () =>
            {
                var go = new GameObject("FakePopup");
                go.AddComponent<Canvas>();
                trans = go.AddComponent<ObservableTransition>();
                trans.InDuration = TimeSpan.FromMilliseconds(50);
                trans.OutDuration = TimeSpan.FromMilliseconds(50);
                go.AddComponent<FakeView>();
                return go;
            });

            using var svc = new PopupService();
            var h = svc.Show(new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = source,
            });

            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            h.RequestClose();
            await h.Completion.Timeout(TimeSpan.FromSeconds(2));

            Assert.AreEqual(1, trans.PlayInCount);
            Assert.AreEqual(1, trans.PlayOutCount);
            Assert.IsFalse(trans.OutRunning);
            Assert.AreEqual(PopupState.Closed, h.State);
        });

        // ── No transition → engine uses Immediate (no-op) fallback ──

        [UnityTest]
        public IEnumerator NoTransition_OpensAndClosesImmediately() => UniTask.ToCoroutine(async () =>
        {
            // FakeAssetSource's default factory creates Canvas + FakeView (no transition).
            using var svc = new PopupService();
            var h = svc.Show(new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FakeAssetSource(),
            });

            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            h.RequestClose();
            await h.Completion.Timeout(TimeSpan.FromSeconds(1));
            Assert.AreEqual(PopupState.Closed, h.State);
        });

        // ── RequestClose during in-transition: engine completes a normal close ──

        [UnityTest]
        public IEnumerator RequestCloseDuringInTransition_CompletesAsNormalClose() => UniTask.ToCoroutine(async () =>
        {
            ObservableTransition trans = null;
            var source = new FakeAssetSource(viewFactory: () =>
            {
                var go = new GameObject("FakePopup");
                go.AddComponent<Canvas>();
                trans = go.AddComponent<ObservableTransition>();
                trans.InDuration = TimeSpan.FromSeconds(2);   // long in-transition
                trans.OutDuration = TimeSpan.FromMilliseconds(50);
                go.AddComponent<FakeView>();
                return go;
            });

            using var svc = new PopupService();
            var h = svc.Show(new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = source,
            });

            // Wait for Opening (in-transition started).
            await UniTask.WaitUntil(() => trans != null && trans.InRunning).Timeout(TimeSpan.FromSeconds(2));
            Assert.AreEqual(PopupState.Opening, h.State);

            // RequestClose during in-transition.
            h.RequestClose();
            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(3));

            // Once Opening starts, popup completes via Closing → Closed (NOT Cancelled).
            // The in-transition was cancelled mid-flight; the engine then ran the close path.
            Assert.IsFalse(result.CancelReason.HasValue,
                "Once Opening starts, the close path is forward-only — no Cancelled state.");
            Assert.IsTrue(result.WasOpened);
            Assert.AreEqual(1, trans.PlayInCount, "In-transition was started.");
            Assert.AreEqual(1, trans.PlayOutCount, "Out-transition played as part of the close path.");
        });

        // ── Pre-Opening cancellation does NOT play any transition ──

        [UnityTest]
        public IEnumerator MidLoadCancellation_NoTransitionsPlay() => UniTask.ToCoroutine(async () =>
        {
            ObservableTransition trans = null;
            var slowSource = new FakeAssetSource(
                viewFactory: () =>
                {
                    var go = new GameObject("FakePopup");
                    go.AddComponent<Canvas>();
                    trans = go.AddComponent<ObservableTransition>();
                    go.AddComponent<FakeView>();
                    return go;
                },
                delay: TimeSpan.FromSeconds(2));

            using var svc = new PopupService();
            var h = svc.Show(new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = slowSource,
            });

            await UniTask.Yield();
            Assert.AreEqual(PopupState.Loading, h.State);

            h.RequestClose();
            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(1));

            Assert.AreEqual(PopupCancelReason.CancelledByToken, result.CancelReason);
            Assert.IsFalse(result.WasOpened);
            // Transition was never even instantiated (load was cancelled mid-await).
            Assert.IsNull(trans);
        });

        // ── Safety timeout for misbehaving in-transition ───────────

        [UnityTest]
        public IEnumerator InTransition_HangsForever_SafetyTimeoutForceAdvances() => UniTask.ToCoroutine(async () =>
        {
            ObservableTransition trans = null;
            var source = new FakeAssetSource(viewFactory: () =>
            {
                var go = new GameObject("FakePopup");
                go.AddComponent<Canvas>();
                trans = go.AddComponent<ObservableTransition>();
                trans.Hang = true;   // forever
                go.AddComponent<FakeView>();
                return go;
            });

            // Short safety timeout so the test runs fast.
            var policy = new LoadPolicy
            {
                TransitionSafetyTimeout = TimeSpan.FromMilliseconds(200),
            };

            // Engine logs an error — whitelist it.
            LogAssert.Expect(UnityEngine.LogType.Error,
                new System.Text.RegularExpressions.Regex("exceeded safety timeout"));

            using var svc = new PopupService();
            var h = svc.Show(new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = source,
                LoadPolicy = policy,
            });

            // Despite the in-transition hanging, popup should reach Open after the safety timeout.
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));
            Assert.AreEqual(PopupState.Open, h.State);
            Assert.AreEqual(1, trans.PlayInCount);

            // Cleanup: request close. Out-transition will also hang (Hang is shared); safety
            // timeout fires again. Whitelist that error too.
            LogAssert.Expect(UnityEngine.LogType.Error,
                new System.Text.RegularExpressions.Regex("exceeded safety timeout"));

            h.RequestClose();
            await h.Completion.Timeout(TimeSpan.FromSeconds(2));
        });

        // ── Service disposal aborts an in-flight out-transition ────

        [UnityTest]
        public IEnumerator DisposeDuringOutTransition_AbortsOutTransition() => UniTask.ToCoroutine(async () =>
        {
            ObservableTransition trans = null;
            var source = new FakeAssetSource(viewFactory: () =>
            {
                var go = new GameObject("FakePopup");
                go.AddComponent<Canvas>();
                trans = go.AddComponent<ObservableTransition>();
                trans.InDuration = TimeSpan.FromMilliseconds(50);
                trans.OutDuration = TimeSpan.FromSeconds(5);   // long out-transition
                go.AddComponent<FakeView>();
                return go;
            });

            var svc = new PopupService();
            var h = svc.Show(new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = source,
            });

            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            h.RequestClose();
            // Wait until out-transition is running.
            await UniTask.WaitUntil(() => trans.OutRunning).Timeout(TimeSpan.FromSeconds(1));

            // Dispose mid out-transition — should cancel the out-transition cleanly.
            svc.Dispose();

            await h.Completion.Timeout(TimeSpan.FromSeconds(1));

            Assert.IsFalse(trans.OutRunning, "Out-transition should have been cancelled by Dispose.");
            // Result: per record's existing close path, the popup completes; service disposal
            // doesn't override the cancel reason since the close path was already past Open.
            // Acceptable result: either Closed or Cancelled(ServiceDisposed) — assert finished.
            Assert.IsTrue(h.State.IsTerminal());
        });
    }
}
