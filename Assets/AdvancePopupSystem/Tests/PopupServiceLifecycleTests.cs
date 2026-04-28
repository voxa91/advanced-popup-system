using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Popups.Tests.Fakes;
using UnityEngine.TestTools;

namespace Popups.Tests
{
    /// <summary>
    /// Tests for lifecycle hook ordering, _ctx.CT cancellation at entry to Closing, and
    /// typed result pickup.
    ///
    /// Test fakes self-capture into <c>LastInstance</c> static slots since the engine creates
    /// the controller via <c>Activator.CreateInstance</c> and doesn't hand the instance back
    /// to callers. Each test calling these fakes must <c>ResetAll()</c> first.
    /// </summary>
    public sealed class PopupServiceLifecycleTests
    {
        // ── Lifecycle order ────────────────────────────────────────

        [UnityTest]
        public IEnumerator LifecycleHooks_FireInOrderWithIncreasingSequence() => UniTask.ToCoroutine(async () =>
        {
            LifecycleObservingFake.ResetAll();
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(LifecycleObservingFake) };
            var h = svc.Show(req);

            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            var c = LifecycleObservingFake.LastInstance;
            Assert.IsNotNull(c, "Controller should have been instantiated and self-captured.");
            Assert.IsTrue(c.InitializeSeq > 0, "InitializeAsync should have fired.");
            Assert.IsTrue(c.OnOpeningSeq > c.InitializeSeq, "OnOpeningAsync fires after InitializeAsync.");
            Assert.IsTrue(c.OnOpenedSeq > c.OnOpeningSeq, "OnOpenedAsync fires after OnOpeningAsync.");
            Assert.AreEqual(-1, c.OnClosingSeq, "OnClosingAsync must not have fired yet (popup is Open).");
            Assert.AreEqual(-1, c.OnClosedSeq);
            Assert.AreEqual(-1, c.DisposeSeq);

            h.RequestClose();
            await h.Completion.Timeout(TimeSpan.FromSeconds(2));

            Assert.IsTrue(c.OnClosingSeq > c.OnOpenedSeq, "OnClosingAsync fires after OnOpenedAsync.");
            Assert.IsTrue(c.OnClosedSeq > c.OnClosingSeq, "OnClosedAsync fires after OnClosingAsync.");
            Assert.IsTrue(c.DisposeSeq > c.OnClosedSeq, "Dispose runs after OnClosedAsync (cleanup ordering).");
        });

        // ── Context wiring ─────────────────────────────────────────

        [UnityTest]
        public IEnumerator Context_HasHandleViewServiceAndUncancelledCt() => UniTask.ToCoroutine(async () =>
        {
            LifecycleObservingFake.ResetAll();
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(LifecycleObservingFake) };
            var h = svc.Show(req);

            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            var c = LifecycleObservingFake.LastInstance;
            Assert.IsNotNull(c.CapturedContext);
            Assert.AreSame(h, c.CapturedContext.Handle);
            Assert.IsNotNull(c.CapturedContext.View);
            Assert.AreSame(svc, c.CapturedContext.Service);
            Assert.IsFalse(c.CapturedContext.CancellationToken.IsCancellationRequested,
                "Context CT should be uncancelled while popup is open.");
        });

        // ── _ctx.CT cancels at entry to Closing ────────────────────

        [UnityTest]
        public IEnumerator ContextCt_NotCancelledDuringInitOrOpened() => UniTask.ToCoroutine(async () =>
        {
            LifecycleObservingFake.ResetAll();
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(LifecycleObservingFake) };
            var h = svc.Show(req);

            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            var c = LifecycleObservingFake.LastInstance;
            Assert.IsFalse(c.CtCancelledDuringInit, "CT must not be cancelled during InitializeAsync.");
            Assert.IsFalse(c.CtCancelledDuringOpened, "CT must not be cancelled during OnOpenedAsync.");
        });

        [UnityTest]
        public IEnumerator ContextCt_CancelledAtEntryToClosing() => UniTask.ToCoroutine(async () =>
        {
            LifecycleObservingFake.ResetAll();
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(LifecycleObservingFake) };
            var h = svc.Show(req);

            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            h.RequestClose();
            await h.Completion.Timeout(TimeSpan.FromSeconds(2));

            var c = LifecycleObservingFake.LastInstance;
            Assert.IsTrue(c.CtCancelledDuringClosing,
                "_ctx.CT must be cancelled before OnClosingAsync runs (children cascade).");
        });

        // ── Lifecycle hook failures ────────────────────────────────

        [UnityTest]
        public IEnumerator InitializeAsyncThrows_PopupCancelsWithLoadFailed() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(ThrowOnInitFake) };
            var h = svc.Show(req);

            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(2));
            Assert.AreEqual(PopupCancelReason.LoadFailed, result.CancelReason);
            Assert.IsNotNull(result.Error);
            Assert.AreEqual("init failed", result.Error.Message);
            Assert.IsFalse(result.WasOpened, "Popup never reached Opening, so WasOpened is false.");
        });

        [UnityTest]
        public IEnumerator OnOpeningAsyncThrows_PopupCancelsWithLoadFailed() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(ThrowOnOpeningFake) };
            var h = svc.Show(req);

            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(2));
            Assert.AreEqual(PopupCancelReason.LoadFailed, result.CancelReason);
            Assert.AreEqual("opening failed", result.Error.Message);
            Assert.IsTrue(result.WasOpened, "State advanced to Opening before the throw.");
        });

        [UnityTest]
        public IEnumerator OnClosingAsyncThrows_StillCompletesAsClosed() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(ThrowOnClosingFake) };
            var h = svc.Show(req);

            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            // The engine logs the exception via Debug.LogException — Unity Test Framework will
            // fail the test unless we whitelist it.
            LogAssert.Expect(UnityEngine.LogType.Exception, "InvalidOperationException: closing threw");

            h.RequestClose();
            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(2));

            // Despite the throw, the popup completes the close path normally.
            Assert.IsFalse(result.CancelReason.HasValue);
            Assert.AreEqual(PopupState.Closed, h.State);
        });

        // ── Typed result pickup ────────────────────────────────────

        [UnityTest]
        public IEnumerator TypedHandle_ResultProducedBeforeClose_HasValueTrue() => UniTask.ToCoroutine(async () =>
        {
            ResultProducingFake.Reset();
            using var svc = new PopupService();
            var req = new PopupRequest<string>
            {
                ControllerType = typeof(ResultProducingFake),
                Payload = 7,
            };
            var h = svc.Show<string>(req);

            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            ResultProducingFake.LastInstance.ProduceResultAndClose("the-value");

            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(2));
            Assert.IsTrue(result.WasOpened);
            Assert.IsFalse(result.CancelReason.HasValue);
            Assert.IsTrue(result.HasValue);
            Assert.AreEqual("the-value", result.Value);
        });

        [UnityTest]
        public IEnumerator TypedHandle_NoResultProduced_HasValueFalse() => UniTask.ToCoroutine(async () =>
        {
            ResultProducingFake.Reset();
            using var svc = new PopupService();
            var req = new PopupRequest<string>
            {
                ControllerType = typeof(ResultProducingFake),
                Payload = 99,
            };
            var h = svc.Show<string>(req);

            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));
            h.RequestClose();   // close without producing a result
            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(2));

            Assert.IsTrue(result.WasOpened);
            Assert.IsFalse(result.CancelReason.HasValue);
            Assert.IsFalse(result.HasValue, "Controller never set a result.");
        });

        [UnityTest]
        public IEnumerator TypedHandle_PayloadFlowsToBindBeforeInitialize() => UniTask.ToCoroutine(async () =>
        {
            ResultProducingFake.Reset();
            using var svc = new PopupService();
            var req = new PopupRequest<string>
            {
                ControllerType = typeof(ResultProducingFake),
                Payload = 42,
            };
            var h = svc.Show<string>(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            // Bind ran synchronously during Show, Initialize ran asynchronously after load.
            var c = ResultProducingFake.LastInstance;
            Assert.AreEqual(42, c.BoundPayload);
            Assert.IsNotNull(c.Context);
        });
    }

    // ── Test fakes (top-level so tests can self-capture across instances) ──

    /// <summary>Records every lifecycle hook with a global sequence number, plus CT-state
    /// snapshots. Self-captures via static <see cref="LastInstance"/>.</summary>
    internal sealed class LifecycleObservingFake : IPopupController, IPopupAssetProvider
    {
        public static LifecycleObservingFake LastInstance;
        private static int _seq;

        public int InitializeSeq = -1;
        public int OnOpeningSeq = -1;
        public int OnOpenedSeq = -1;
        public int OnClosingSeq = -1;
        public int OnClosedSeq = -1;
        public int DisposeSeq = -1;

        public IPopupContext CapturedContext;
        public bool CtCancelledDuringInit;
        public bool CtCancelledDuringOpened;
        public bool CtCancelledDuringClosing;

        public LifecycleObservingFake() { LastInstance = this; }

        public static void ResetAll() { LastInstance = null; _seq = 0; }
        private static int Next() => System.Threading.Interlocked.Increment(ref _seq);

        public IPopupAssetSource GetAssetSource() => new FakeAssetSource();

        public UniTask InitializeAsync(IPopupContext context, CancellationToken ct)
        {
            InitializeSeq = Next();
            CapturedContext = context;
            CtCancelledDuringInit = ct.IsCancellationRequested;
            return UniTask.CompletedTask;
        }

        public UniTask OnOpeningAsync(CancellationToken ct)
        {
            OnOpeningSeq = Next();
            return UniTask.CompletedTask;
        }

        public UniTask OnOpenedAsync(CancellationToken ct)
        {
            OnOpenedSeq = Next();
            CtCancelledDuringOpened = ct.IsCancellationRequested;
            return UniTask.CompletedTask;
        }

        public UniTask OnClosingAsync(CancellationToken ct)
        {
            OnClosingSeq = Next();
            CtCancelledDuringClosing = ct.IsCancellationRequested;
            return UniTask.CompletedTask;
        }

        public UniTask OnClosedAsync(CancellationToken ct)
        {
            OnClosedSeq = Next();
            return UniTask.CompletedTask;
        }

        public void Dispose() { DisposeSeq = Next(); }
    }

    internal sealed class ThrowOnInitFake : IPopupController, IPopupAssetProvider
    {
        public IPopupAssetSource GetAssetSource() => new FakeAssetSource();
        public UniTask InitializeAsync(IPopupContext context, CancellationToken ct)
            => throw new InvalidOperationException("init failed");
        public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
        public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
        public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
        public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
        public void Dispose() { }
    }

    internal sealed class ThrowOnOpeningFake : IPopupController, IPopupAssetProvider
    {
        public IPopupAssetSource GetAssetSource() => new FakeAssetSource();
        public UniTask InitializeAsync(IPopupContext context, CancellationToken ct) => UniTask.CompletedTask;
        public UniTask OnOpeningAsync(CancellationToken ct) => throw new InvalidOperationException("opening failed");
        public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
        public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
        public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
        public void Dispose() { }
    }

    internal sealed class ThrowOnClosingFake : IPopupController, IPopupAssetProvider
    {
        public IPopupAssetSource GetAssetSource() => new FakeAssetSource();
        public UniTask InitializeAsync(IPopupContext context, CancellationToken ct) => UniTask.CompletedTask;
        public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
        public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
        public UniTask OnClosingAsync(CancellationToken ct)
            => throw new InvalidOperationException("closing threw");
        public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
        public void Dispose() { }
    }

    /// <summary>Typed-result controller. Self-captures via <see cref="LastInstance"/>.</summary>
    internal sealed class ResultProducingFake : IPopupController<int, string>, IPopupAssetProvider
    {
        public static ResultProducingFake LastInstance;
        private readonly UniTaskCompletionSource<string> _result = new UniTaskCompletionSource<string>();

        public IPopupContext Context;
        public int BoundPayload = -1;

        public UniTask<string> ResultAsync => _result.Task;

        public ResultProducingFake() { LastInstance = this; }
        public static void Reset() { LastInstance = null; }

        public IPopupAssetSource GetAssetSource() => new FakeAssetSource();

        public void Bind(int param) { BoundPayload = param; }

        public UniTask InitializeAsync(IPopupContext context, CancellationToken ct)
        {
            Context = context;
            return UniTask.CompletedTask;
        }
        public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
        public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
        public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
        public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
        public void Dispose() { }

        public void ProduceResultAndClose(string value)
        {
            _result.TrySetResult(value);
            Context.Handle.RequestClose();
        }
    }
}
