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
    /// Tests covering the API surface that doesn't depend on load timing:
    /// construction, disposal, request validation, and the immediate post-Show contract.
    /// Load-pipeline behaviors (open, close-with-asset-cleanup, load failure, mid-load cancel)
    /// live in <see cref="PopupServiceLoadTests"/>.
    /// </summary>
    public sealed class PopupServiceTests
    {
        // ── Test fakes ─────────────────────────────────────────────

        /// <summary>Parameterless controller. Provides a fast (synchronous) FakeAssetSource so
        /// the load pipeline runs without external configuration.</summary>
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

        internal sealed class TypedController : IPopupController<string>, IPopupAssetProvider
        {
            public static string LastBoundPayload;
            public IPopupAssetSource GetAssetSource() => new FakeAssetSource();
            public void Bind(string param) => LastBoundPayload = param;
            public UniTask InitializeAsync(IPopupContext ctx, CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public void Dispose() { }
        }

        internal sealed class TypedResultController : IPopupController<int, string>, IPopupAssetProvider
        {
            private readonly UniTaskCompletionSource<string> _result = new UniTaskCompletionSource<string>();
            public UniTask<string> ResultAsync => _result.Task;
            public IPopupAssetSource GetAssetSource() => new FakeAssetSource();
            public int LastBoundPayload { get; private set; } = -1;
            public void Bind(int param) => LastBoundPayload = param;
            public UniTask InitializeAsync(IPopupContext ctx, CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public void Dispose() { }
        }

        // ── Construction & Dispose ─────────────────────────────────

        [Test]
        public void Construct_WithNullConfig_AutocreatesPopupRoot()
        {
            using var svc = new PopupService();
            Assert.IsFalse(svc.IsAnyPopupActive);
            Assert.AreEqual(0, svc.ActivePopups.Count);
        }

        [Test]
        public void DoubleDispose_DoesNotThrow()
        {
            var svc = new PopupService();
            svc.Dispose();
            Assert.DoesNotThrow(() => svc.Dispose());
        }

        [Test]
        public void Show_AfterDispose_ThrowsObjectDisposed()
        {
            var svc = new PopupService();
            svc.Dispose();
            var req = new PopupRequest { ControllerType = typeof(NoOpController) };
            Assert.Throws<ObjectDisposedException>(() => svc.Show(req));
        }

        // ── Validation ─────────────────────────────────────────────

        [Test]
        public void Show_NullRequest_Throws()
        {
            using var svc = new PopupService();
            Assert.Throws<ArgumentNullException>(() => svc.Show(null));
        }

        [Test]
        public void Show_NullControllerType_Throws()
        {
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = null };
            Assert.Throws<InvalidOperationException>(() => svc.Show(req));
        }

        [Test]
        public void Show_AbstractControllerType_Throws()
        {
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(IPopupController) };
            Assert.Throws<InvalidOperationException>(() => svc.Show(req));
        }

        [Test]
        public void Show_NonControllerType_Throws()
        {
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(string) };
            Assert.Throws<InvalidOperationException>(() => svc.Show(req));
        }

        [Test]
        public void Show_ParameterlessController_WithPayload_Throws()
        {
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(NoOpController), Payload = "hello" };
            Assert.Throws<InvalidOperationException>(() => svc.Show(req));
        }

        [Test]
        public void Show_TypedController_WrongPayloadType_Throws()
        {
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(TypedController), Payload = 42 };
            Assert.Throws<InvalidOperationException>(() => svc.Show(req));
        }

        [Test]
        public void ShowTyped_ControllerDoesNotMatchResultType_Throws()
        {
            using var svc = new PopupService();
            var req = new PopupRequest<int> { ControllerType = typeof(TypedController), Payload = "hello" };
            Assert.Throws<InvalidOperationException>(() => svc.Show<int>(req));
        }

        // ── Show happy path (synchronous post-Show contract) ───────

        [Test]
        public void Show_ReturnsHandle_WithIncrementingIds()
        {
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(NoOpController) };
            var h1 = svc.Show(req);
            var h2 = svc.Show(req);
            Assert.AreEqual(1, h1.Id.Value);
            Assert.AreEqual(2, h2.Id.Value);
        }

        [Test]
        public void Show_PopupAppearsInActivePopups()
        {
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(NoOpController) };
            var h = svc.Show(req);
            // With a synchronous FakeAssetSource, the popup may already be Open by the time we
            // check. What's invariant is that exactly one record exists and it isn't terminal yet.
            Assert.AreEqual(1, svc.ActivePopups.Count);
            Assert.AreEqual(h.Id, svc.ActivePopups[0].Id);
            Assert.IsTrue(svc.IsAnyPopupActive);
            Assert.IsFalse(h.State.IsTerminal());
        }

        [Test]
        public void Show_TypedController_BindsBeforeReturn()
        {
            TypedController.LastBoundPayload = null;
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(TypedController), Payload = "hello" };
            var h = svc.Show(req);
            Assert.IsNotNull(h);
            Assert.AreEqual("hello", TypedController.LastBoundPayload,
                "Bind should be called synchronously during Show, before returning the handle.");
        }

        [Test]
        public void TypedShow_ReturnsTypedHandle()
        {
            using var svc = new PopupService();
            var req = new PopupRequest<string> { ControllerType = typeof(TypedResultController), Payload = 7 };
            var h = svc.Show<string>(req);
            Assert.IsNotNull(h);
            Assert.IsInstanceOf<IPopupHandle<string>>(h);
        }

        [Test]
        public void CloseTop_NoActivePopups_ReturnsFalse()
        {
            using var svc = new PopupService();
            Assert.IsFalse(svc.CloseTop());
        }

        // ── Pre-cancelled CT (popup never reaches Open) ────────────

        [UnityTest]
        public IEnumerator CallerCt_AlreadyCancelled_PopupResolvesAsCancelled() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest { ControllerType = typeof(NoOpController) };
            var cts = new CancellationTokenSource();
            cts.Cancel();   // cancel before Show

            var h = svc.Show(req, cts.Token);
            var result = await h.Completion.Timeout(TimeSpan.FromSeconds(1));

            Assert.AreEqual(PopupCancelReason.CancelledByToken, result.CancelReason);
            Assert.IsFalse(result.WasOpened);
        });

        // ── Service disposal cancels active popups ─────────────────

        [UnityTest]
        public IEnumerator Dispose_ResolvesAllActivePopupsAsServiceDisposed() => UniTask.ToCoroutine(async () =>
        {
            // Use slow source so the popups are still loading when we dispose.
            var slowReq = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = FakeAssetSource.Slow(TimeSpan.FromSeconds(5)),
            };

            var svc = new PopupService();
            var h1 = svc.Show(slowReq);
            var h2 = svc.Show(slowReq);

            svc.Dispose();

            var r1 = await h1.Completion.Timeout(TimeSpan.FromSeconds(1));
            var r2 = await h2.Completion.Timeout(TimeSpan.FromSeconds(1));

            Assert.AreEqual(PopupCancelReason.ServiceDisposed, r1.CancelReason);
            Assert.AreEqual(PopupCancelReason.ServiceDisposed, r2.CancelReason);
        });
    }
}
