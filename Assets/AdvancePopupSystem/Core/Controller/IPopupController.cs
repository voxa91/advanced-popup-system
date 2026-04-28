using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Popups
{
    /// <summary>
    /// Base controller contract — plain C# brain owning lifecycle behavior. The view
    /// is dumb (serialized references); logic, state, and async flow live here.
    /// <para>
    /// The controller is pure behavior: it does <b>not</b> own its <see cref="PopupId"/> or
    /// <see cref="PopupState"/>. The engine tracks both, exposed externally via the
    /// <see cref="IPopupHandle"/>. A controller that needs to read its own state does so via
    /// <c>_ctx.Handle.State</c>.
    /// </para>
    /// </summary>
    public interface IPopupController : IDisposable
    {
        /// <summary>Called once after the asset is loaded, content bound, and context constructed.
        /// Cast <c>context.View</c> to your typed view here and wire UI events.</summary>
        UniTask InitializeAsync(IPopupContext context, CancellationToken ct);

        /// <summary>Hook before the in-transition plays. Default: no-op.</summary>
        UniTask OnOpeningAsync(CancellationToken ct);

        /// <summary>Hook after the in-transition completes. Default: no-op.</summary>
        UniTask OnOpenedAsync(CancellationToken ct);

        /// <summary>Hook before the out-transition plays. Default: no-op.
        /// <para>
        /// <b>Note:</b> the <see cref="IPopupContext.CancellationToken"/>
        /// (which is the same <paramref name="ct"/> passed here) has already been cancelled by
        /// the engine when this method runs. Children spawned via <c>_ctx.Service.Show(...)</c>
        /// see the cancellation and cascade-close. Implementations that need to do their own
        /// cleanup work should pass <see cref="System.Threading.CancellationToken.None"/> to
        /// inner awaits, or catch <see cref="OperationCanceledException"/> and continue.
        /// </para></summary>
        UniTask OnClosingAsync(CancellationToken ct);

        /// <summary>Hook after the out-transition completes; before view destruction.
        /// Do not access <c>context.View</c> here — the view is about to be destroyed.</summary>
        UniTask OnClosedAsync(CancellationToken ct);
    }

    /// <summary>
    /// Controller variant with a typed payload. Engine calls <see cref="Bind"/> on creation,
    /// before the popup is enqueued.
    /// </summary>
    public interface IPopupController<TParam> : IPopupController, IPopupControllerBindable
    {
        void Bind(TParam param);

        // Default interface method bridging untyped object → typed Bind.
        // Engine sees only IPopupControllerBindable.
        void IPopupControllerBindable.BindObject(object payload) => Bind((TParam)payload);
    }

    /// <summary>
    /// Source of a typed result. Inherited by <see cref="IPopupController{TParam, TResult}"/>
    /// so the engine can read <see cref="ResultAsync"/> without knowing TParam at the call site.
    /// </summary>
    public interface IPopupResultSource<TResult>
    {
        /// <summary>Resolves with the controller's chosen value. The controller is responsible
        /// for calling <c>TrySetResult</c> on its backing <c>UniTaskCompletionSource</c> before
        /// or during close. If never resolved, the engine reports
        /// <see cref="PopupResult{TResult}.HasValue"/> = false.</summary>
        UniTask<TResult> ResultAsync { get; }
    }

    /// <summary>
    /// Controller variant that produces a typed result. The controller backs
    /// <see cref="IPopupResultSource{TResult}.ResultAsync"/> with a
    /// <c>UniTaskCompletionSource&lt;TResult&gt;</c> and calls <c>TrySetResult</c> when the
    /// user produces a value.
    /// </summary>
    public interface IPopupController<TParam, TResult> : IPopupController<TParam>, IPopupResultSource<TResult>
    {
    }
}
