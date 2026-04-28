using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Popups
{
    /// <summary>
    /// Convenience base for <see cref="IPopupController"/> with no-op default lifecycle hooks
    /// and <see cref="IDisposable.Dispose"/>. Override only the hooks that matter — typically
    /// just <see cref="InitializeAsync"/>.
    /// </summary>
    public abstract class PopupControllerBase : IPopupController
    {
        public abstract UniTask InitializeAsync(IPopupContext context, CancellationToken ct);
        public virtual UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
        public virtual UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
        public virtual UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
        public virtual UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
        public virtual void Dispose() { }
    }

    /// <summary>
    /// Typed-payload base. Adds <see cref="Bind"/> as abstract; everything else inherited
    /// from <see cref="PopupControllerBase"/>.
    /// </summary>
    public abstract class PopupControllerBase<TParam> : PopupControllerBase, IPopupController<TParam>
    {
        public abstract void Bind(TParam param);
    }

    /// <summary>
    /// Typed-payload + typed-result base. Subclasses still own their own
    /// <c>UniTaskCompletionSource&lt;TResult&gt;</c> backing field for <see cref="ResultAsync"/>.
    /// </summary>
    public abstract class PopupControllerBase<TParam, TResult> : PopupControllerBase<TParam>, IPopupController<TParam, TResult>
    {
        public abstract UniTask<TResult> ResultAsync { get; }
    }
}
