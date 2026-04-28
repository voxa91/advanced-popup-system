using System;
using Cysharp.Threading.Tasks;

namespace Popups
{
    /// <summary>
    /// Typed handle. The non-generic <see cref="IPopupHandle.Completion"/> and
    /// <see cref="IPopupHandle.Completed"/> are wired to the same source-of-truth
    /// (<see cref="IPopupHandleInternal{TResult}.ResolveTyped"/> resolves both),
    /// so they always agree.
    /// </summary>
    internal sealed class PopupHandle<TResult> : PopupHandle, IPopupHandle<TResult>, IPopupHandleInternal<TResult>
    {
        private readonly UniTaskCompletionSource<PopupResult<TResult>> _typedCompletion =
            new UniTaskCompletionSource<PopupResult<TResult>>();

        private bool _typedResolved;
        private Action<PopupResult<TResult>> _typedCompleted;

        public PopupHandle(PopupId id) : base(id) { }

        // ── IPopupHandle<TResult> ──────────────────────────────────
        UniTask<PopupResult<TResult>> IPopupHandle<TResult>.Completion => _typedCompletion.Task;

        event Action<PopupResult<TResult>> IPopupHandle<TResult>.Completed
        {
            add => _typedCompleted += value;
            remove => _typedCompleted -= value;
        }

        // ── Engine convenience overrides ───────────────────────────
        internal override void ResolveAsCancelled(PopupCancelReason reason, Exception error = null, bool wasOpened = false)
        {
            ((IPopupHandleInternal<TResult>)this).ResolveTyped(
                PopupResult<TResult>.Cancelled(Id, reason, error, wasOpened));
        }

        internal override void ResolveAsClosed(IPopupController controller)
        {
            // If the controller exposes a typed result, try to read it.
            // Pattern-matching against IPopupResultSource<TResult> works without knowing TParam.
            if (controller is IPopupResultSource<TResult> provider)
            {
                var task = provider.ResultAsync;
                if (task.Status == UniTaskStatus.Succeeded)
                {
                    var value = task.GetAwaiter().GetResult();
                    ((IPopupHandleInternal<TResult>)this).ResolveTyped(
                        PopupResult<TResult>.ClosedWithValue(Id, value));
                    return;
                }
            }
            // Either not a typed controller, or never resolved its result — closed without value.
            ((IPopupHandleInternal<TResult>)this).ResolveTyped(
                PopupResult<TResult>.ClosedWithoutValue(Id));
        }

        // ── IPopupHandleInternal<TResult> ──────────────────────────
        void IPopupHandleInternal<TResult>.ResolveTyped(PopupResult<TResult> typedResult)
        {
            if (_typedResolved) return;
            _typedResolved = true;
            _typedCompletion.TrySetResult(typedResult);

            var snapshot = _typedCompleted;
            _typedCompleted = null;
            snapshot?.Invoke(typedResult);

            // Mirror to non-typed event/Completion for downcast subscribers.
            ((IPopupHandleInternal)this).Resolve(typedResult.ToBase());
        }
    }
}
