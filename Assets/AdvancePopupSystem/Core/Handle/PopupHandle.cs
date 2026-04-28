using System;
using Cysharp.Threading.Tasks;

namespace Popups
{
    /// <summary>
    /// Default <see cref="IPopupHandle"/> implementation. Engine creates one per show,
    /// returns to caller, mutates via <see cref="IPopupHandleInternal"/>.
    /// </summary>
    internal class PopupHandle : IPopupHandle, IPopupHandleInternal
    {
        private readonly UniTaskCompletionSource<PopupResult> _completion = new UniTaskCompletionSource<PopupResult>();

        private PopupState _state;
        private bool _resolved;
        private Action _onRequestClose;

        public PopupId Id { get; }
        public PopupState State => _state;
        public UniTask<PopupResult> Completion => _completion.Task;

        public event Action<PopupResult> Completed;
        public event Action<PopupState> StateChanged;

        public PopupHandle(PopupId id)
        {
            Id = id;
            _state = PopupState.Created;
        }

        public void RequestClose()
        {
            if (_state.IsTerminal()) return;
            _onRequestClose?.Invoke();
        }

        /// <summary>Engine convenience: cancel this handle with the given reason.
        /// Subclasses override to also resolve their typed completion.</summary>
        internal virtual void ResolveAsCancelled(PopupCancelReason reason, Exception error = null, bool wasOpened = false)
        {
            ((IPopupHandleInternal)this).Resolve(PopupResult.Cancelled(Id, reason, error, wasOpened));
        }

        /// <summary>Engine convenience: close normally (popup reached Open and is now done).
        /// The non-typed base ignores the controller; <see cref="PopupHandle{TResult}"/> overrides
        /// to read <see cref="IPopupResultSource{TResult}.ResultAsync"/> and populate the typed value.</summary>
        internal virtual void ResolveAsClosed(IPopupController controller)
        {
            ((IPopupHandleInternal)this).Resolve(PopupResult.ClosedNormally(Id));
        }

        // ── IPopupHandleInternal ───────────────────────────────────
        void IPopupHandleInternal.SetState(PopupState newState)
        {
            if (_state == newState) return;
            _state = newState;
            StateChanged?.Invoke(newState);
        }

        void IPopupHandleInternal.Resolve(PopupResult result)
        {
            if (_resolved) return;
            _resolved = true;
            _completion.TrySetResult(result);
            // Snapshot subscribers, clear, then invoke. Subscribers don't need to unsubscribe.
            var snapshot = Completed;
            Completed = null;
            snapshot?.Invoke(result);
        }

        void IPopupHandleInternal.BindRequestClose(Action onRequestClose)
        {
            _onRequestClose = onRequestClose;
        }
    }
}
