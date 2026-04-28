using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Popups
{
    public interface IPopupService : IDisposable
    {
        // ── Open ───────────────────────────────────────────────────
        IPopupHandle Show(IPopupRequest request, CancellationToken ct = default);
        IPopupHandle<TResult> Show<TResult>(IPopupRequest<TResult> request, CancellationToken ct = default);

        // ── Close ──────────────────────────────────────────────────
        bool CloseTop();
        UniTask CloseAllAsync(CancellationToken ct = default);
        UniTask WaitUntilAllClosedAsync(CancellationToken ct = default);

        // ── Query ──────────────────────────────────────────────────
        IReadOnlyList<IPopupHandle> ActivePopups { get; }
        IPopupHandle TopActivePopup { get; }
        bool IsAnyPopupActive { get; }
        bool IsAnyPopupLoading { get; }

        // ── Events ─────────────────────────────────────────────────
        event Action<IPopupHandle> PopupOpened;
        event Action<IPopupHandle> PopupClosed;
        event Action<IPopupHandle> PopupLoadingStarted;
        event Action<IPopupHandle> PopupLoadingCompleted;
        event Action AllPopupsClosed;
    }
}
