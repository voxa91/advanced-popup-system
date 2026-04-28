using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Popups.Tests.Fakes
{
    /// <summary>
    /// Stub <see cref="IPopupService"/> for tests that just need to fire loading events
    /// (e.g., <see cref="Popups.Unity.PopupLoadingIndicator"/> tests). Doesn't run the popup
    /// engine — tests call <see cref="RaiseLoadingStarted"/> / <see cref="RaiseLoadingCompleted"/>
    /// directly with a stub handle.
    /// </summary>
    public sealed class StubPopupService : IPopupService
    {
        public event Action<IPopupHandle> PopupOpened;
        public event Action<IPopupHandle> PopupClosed;
        public event Action<IPopupHandle> PopupLoadingStarted;
        public event Action<IPopupHandle> PopupLoadingCompleted;
        public event Action AllPopupsClosed;

        public IReadOnlyList<IPopupHandle> ActivePopups => Array.Empty<IPopupHandle>();
        public IPopupHandle TopActivePopup => null;
        public bool IsAnyPopupActive => false;
        public bool IsAnyPopupLoading => false;

        public void RaiseLoadingStarted(IPopupHandle h) => PopupLoadingStarted?.Invoke(h);
        public void RaiseLoadingCompleted(IPopupHandle h) => PopupLoadingCompleted?.Invoke(h);

        // Unused IPopupService members — throw if a test accidentally uses them.
        public IPopupHandle Show(IPopupRequest request, CancellationToken ct = default)
            => throw new NotSupportedException();
        public IPopupHandle<TResult> Show<TResult>(IPopupRequest<TResult> request, CancellationToken ct = default)
            => throw new NotSupportedException();
        public bool CloseTop() => false;
        public UniTask CloseAllAsync(CancellationToken ct = default) => UniTask.CompletedTask;
        public UniTask WaitUntilAllClosedAsync(CancellationToken ct = default) => UniTask.CompletedTask;
        public void Dispose() { }

        // Suppressed unused-event warnings (we declare them to satisfy the interface).
        internal void _SuppressUnused()
        {
            PopupOpened?.Invoke(null);
            PopupClosed?.Invoke(null);
            AllPopupsClosed?.Invoke();
        }
    }

    /// <summary>Trivial <see cref="IPopupHandle"/> stub for use as event payload.</summary>
    public sealed class StubPopupHandle : IPopupHandle
    {
        public PopupId Id { get; }
        public PopupState State { get; set; } = PopupState.Loading;
        public UniTask<PopupResult> Completion => UniTask.FromResult(new PopupResult(Id, false, null, null));
        public event Action<PopupResult> Completed;
        public event Action<PopupState> StateChanged;
        public void RequestClose() { }

        public StubPopupHandle(int id) => Id = new PopupId(id);

        internal void _SuppressUnused()
        {
            Completed?.Invoke(default);
            StateChanged?.Invoke(default);
        }
    }
}
