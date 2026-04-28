using System;
using Cysharp.Threading.Tasks;

namespace Popups
{
    /// <summary>
    /// Caller's reference to a live popup. Returned synchronously from
    /// <see cref="IPopupService.Show(IPopupRequest, System.Threading.CancellationToken)"/>;
    /// resolved (Completion / Completed) when the popup terminates (Closed or Cancelled).
    /// </summary>
    public interface IPopupHandle
    {
        PopupId Id { get; }
        PopupState State { get; }

        /// <summary>Awaitable that completes once at terminal state.</summary>
        UniTask<PopupResult> Completion { get; }

        /// <summary>Fires once at terminal state. Subscribers don't need to unsubscribe.</summary>
        event Action<PopupResult> Completed;

        event Action<PopupState> StateChanged;

        /// <summary>Request graceful close. If the popup hasn't reached Open, results in
        /// <see cref="PopupCancelReason.CancelledByToken"/>; otherwise plays out-transition.</summary>
        void RequestClose();
    }

    /// <summary>
    /// Typed handle returned from <see cref="IPopupService.Show{TResult}"/>.
    /// Hides the non-typed Completion/Completed via <c>new</c>; engine resolves both
    /// from the same source-of-truth so they always agree.
    /// </summary>
    public interface IPopupHandle<TResult> : IPopupHandle
    {
        new UniTask<PopupResult<TResult>> Completion { get; }
        new event Action<PopupResult<TResult>> Completed;
    }
}
