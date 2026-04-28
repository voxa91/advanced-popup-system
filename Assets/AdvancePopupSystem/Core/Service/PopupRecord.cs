using System.Threading;

namespace Popups
{
    /// <summary>
    /// Engine-side bookkeeping for one popup. Holds everything the engine needs to drive
    /// the lifecycle, separate from the public <see cref="IPopupHandle"/> caller-facing
    /// surface and the <see cref="IPopupController"/> brain.
    /// </summary>
    internal sealed class PopupRecord
    {
        public PopupId Id { get; }
        public PopupRequest Request { get; }
        public IPopupController Controller { get; }
        public PopupHandle Handle { get; }
        public CancellationTokenSource Cts { get; }
        public CancellationToken CallerCt { get; }

        public PopupState State { get; set; } = PopupState.Created;

        /// <summary>Becomes true the moment the popup advances to <see cref="PopupState.Opening"/>.
        /// Used by the engine to populate <see cref="PopupResult.WasOpened"/> on cancellation.</summary>
        public bool WasOpened { get; set; }

        // ── Filled in by later steps (asset, view, backdrop) ───────
        public IPopupAssetHandle AssetHandle { get; set; }
        public IPopupView View { get; set; }
        public IPopupContext Context { get; set; }
        public IPopupBackdropView Backdrop { get; set; }

        public PopupRecord(
            PopupId id,
            PopupRequest request,
            IPopupController controller,
            PopupHandle handle,
            CancellationTokenSource cts,
            CancellationToken callerCt)
        {
            Id = id;
            Request = request;
            Controller = controller;
            Handle = handle;
            Cts = cts;
            CallerCt = callerCt;
        }

        /// <summary>Single chokepoint for state changes — keeps the engine record, the
        /// <see cref="WasOpened"/> latch, and the handle's state in lockstep.</summary>
        public void TransitionTo(PopupState newState)
        {
            if (State == newState) return;
            State = newState;
            if (newState == PopupState.Opening) WasOpened = true;
            ((IPopupHandleInternal)Handle).SetState(newState);
        }
    }
}
