using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Popups.Tests.Fakes;

namespace Popups.Tests
{
    public sealed class PopupRequestBuilderTests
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

        internal sealed class ParamController : IPopupController<string>
        {
            public string Param { get; private set; }
            public void Bind(string p) => Param = p;
            public UniTask InitializeAsync(IPopupContext ctx, CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public void Dispose() { }
        }

        internal sealed class ParamResultController : IPopupController<int, bool>
        {
            private readonly UniTaskCompletionSource<bool> _result = new UniTaskCompletionSource<bool>();
            public UniTask<bool> ResultAsync => _result.Task;
            public int Param { get; private set; }
            public void Bind(int p) => Param = p;
            public UniTask InitializeAsync(IPopupContext ctx, CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public void Dispose() { }
        }

        // ── Three For<...> overloads return the right builder ──────

        [Test]
        public void For_Payloadless_ReturnsNonTypedBuilder()
        {
            PopupRequestBuilder b = PopupRequest.For<NoOpController>();
            Assert.IsNotNull(b);
            Assert.IsNotInstanceOf(typeof(PopupRequestBuilder<>).MakeGenericType(typeof(string)), b,
                "Payloadless overload must return the non-typed builder.");
        }

        [Test]
        public void For_TypedPayload_ReturnsNonTypedBuilder()
        {
            PopupRequestBuilder b = PopupRequest.For<ParamController, string>("hello");
            Assert.IsNotNull(b);
        }

        [Test]
        public void For_TypedPayloadAndResult_ReturnsTypedBuilder()
        {
            PopupRequestBuilder<bool> b = PopupRequest.For<ParamResultController, int, bool>(42);
            Assert.IsNotNull(b);
        }

        // ── Build produces a valid PopupRequest ────────────────────

        [Test]
        public void Build_NonTyped_ReturnsPopupRequestWithDefaults()
        {
            var req = PopupRequest.For<NoOpController>().Build();
            Assert.AreEqual(typeof(NoOpController), req.ControllerType);
            Assert.IsNull(req.Payload);
            Assert.AreEqual(PopupDisplayMode.Regular, req.DisplayMode);
            Assert.AreEqual(0, req.Priority);
            Assert.IsNull(req.AssetSource);
            Assert.IsNull(req.ContentBinder);
            Assert.IsNull(req.Sorting);
            Assert.IsNull(req.Backdrop);
            Assert.AreSame(LoadPolicy.Default, req.LoadPolicy);
        }

        [Test]
        public void Build_TypedPayload_PayloadIsCarried()
        {
            var req = PopupRequest.For<ParamController, string>("hello").Build();
            Assert.AreEqual("hello", req.Payload);
            Assert.AreEqual(typeof(ParamController), req.ControllerType);
        }

        [Test]
        public void Build_TypedResult_ReturnsPopupRequestOfTResult()
        {
            PopupRequest<bool> req = PopupRequest.For<ParamResultController, int, bool>(42).Build();
            Assert.AreEqual(typeof(ParamResultController), req.ControllerType);
            Assert.AreEqual(42, req.Payload);
            Assert.IsInstanceOf<IPopupRequest<bool>>(req);
        }

        // ── With* methods set the right fields ─────────────────────

        [Test]
        public void With_AllPrimitiveSetters_FieldsCarried()
        {
            var src = new FakeAssetSource();
            var binder = new FakeContentBinder();
            var sorting = new PopupSortingData("UI", 250);
            var policy = LoadPolicy.Resilient;

            var req = PopupRequest.For<NoOpController>()
                .WithAssetSource(src)
                .WithContentBinder(binder)
                .WithSorting(sorting)
                .WithBackdrop(PopupBackdrop.Hard)
                .WithLoadPolicy(policy)
                .WithDisplayMode(PopupDisplayMode.OnTopShowPrevious)
                .WithPriority(99)
                .Build();

            Assert.AreSame(src, req.AssetSource);
            Assert.AreSame(binder, req.ContentBinder);
            Assert.AreSame(sorting, req.Sorting);
            Assert.AreEqual(0.7f, req.Backdrop.Color.a, 0.001f);
            Assert.AreSame(policy, req.LoadPolicy);
            Assert.AreEqual(PopupDisplayMode.OnTopShowPrevious, req.DisplayMode);
            Assert.AreEqual(99, req.Priority);
        }

        // ── Convenience shortcuts ──────────────────────────────────

        [Test]
        public void AsModal_AppliesDefaultBackdrop()
        {
            var req = PopupRequest.For<NoOpController>().AsModal().Build();
            Assert.IsNotNull(req.Backdrop);
            Assert.IsTrue(req.Backdrop.BlocksInput);
            Assert.IsTrue(req.Backdrop.CloseOnClick);
        }

        [Test]
        public void AsHardModal_AppliesHardBackdrop()
        {
            var req = PopupRequest.For<NoOpController>().AsHardModal().Build();
            Assert.IsNotNull(req.Backdrop);
            Assert.IsTrue(req.Backdrop.BlocksInput);
            Assert.IsFalse(req.Backdrop.CloseOnClick);
        }

        [Test]
        public void AsToast_NullBackdropAndOnTopShow()
        {
            var req = PopupRequest.For<NoOpController>().AsToast().Build();
            Assert.IsNull(req.Backdrop);
            Assert.AreEqual(PopupDisplayMode.OnTopShowPrevious, req.DisplayMode);
        }

        [Test]
        public void OnTopShowPrevious_ShortcutSetsDisplayMode()
        {
            var req = PopupRequest.For<NoOpController>().OnTopShowPrevious().Build();
            Assert.AreEqual(PopupDisplayMode.OnTopShowPrevious, req.DisplayMode);
        }

        [Test]
        public void OnTopHidePrevious_ShortcutSetsDisplayMode()
        {
            var req = PopupRequest.For<NoOpController>().OnTopHidePrevious().Build();
            Assert.AreEqual(PopupDisplayMode.OnTopHidePrevious, req.DisplayMode);
        }

        // ── Typed builder preserves chain ──────────────────────────

        [Test]
        public void TypedBuilder_ChainedWith_ReturnsTypedBuilder()
        {
            // Each With* must return PopupRequestBuilder<TResult> for chained typed calls.
            PopupRequest<bool> req = PopupRequest.For<ParamResultController, int, bool>(7)
                .WithDisplayMode(PopupDisplayMode.OnTopShowPrevious)
                .WithPriority(50)
                .AsModal()
                .Build();   // typed Build()

            Assert.IsInstanceOf<PopupRequest<bool>>(req);
            Assert.AreEqual(7, req.Payload);
            Assert.AreEqual(50, req.Priority);
            Assert.AreEqual(PopupDisplayMode.OnTopShowPrevious, req.DisplayMode);
            Assert.IsNotNull(req.Backdrop);
        }

        // ── Validation ─────────────────────────────────────────────

        [Test]
        public void Build_NullLoadPolicy_Throws()
        {
            // Cannot set null via With* (signature is not nullable), but assignable via initializer
            // for testing. Verify the build-time validation catches it.
            var b = PopupRequest.For<NoOpController>();
            b.WithLoadPolicy(null);
            Assert.Throws<InvalidOperationException>(() => b.Build());
        }

        [Test]
        public void Build_DoesNotRequireAssetSource_ReliesOnEngineResolution()
        {
            // AssetSource may be supplied by IPopupAssetProvider on the controller
            // or by the registry. Build() must NOT reject a missing source.
            Assert.DoesNotThrow(() => PopupRequest.For<NoOpController>().Build());
        }

        // ── Generic constraints work at compile time ───────────────
        // (The mere existence of these compiling tests proves the constraints are honored.
        //  Negative cases — e.g. trying to call For<NonController, int> — would fail to compile,
        //  which is the desired behavior.)

        [Test]
        public void For_GenericConstraintsSatisfied_AllOverloadsCompile()
        {
            _ = PopupRequest.For<NoOpController>();
            _ = PopupRequest.For<ParamController, string>("ok");
            _ = PopupRequest.For<ParamResultController, int, bool>(1);
            // If any of these failed to compile, the test wouldn't build.
            Assert.Pass();
        }
    }
}
