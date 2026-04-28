using System;

namespace Popups
{
    /// <summary>
    /// Outcome of a popup show operation, returned via <see cref="IPopupHandle.Completion"/>.
    /// </summary>
    public readonly struct PopupResult
    {
        public PopupId Id { get; }

        /// <summary>True if the popup reached <see cref="PopupState.Open"/> at any point.</summary>
        public bool WasOpened { get; }

        /// <summary>Null if the popup completed normally; otherwise indicates why it ended in
        /// <see cref="PopupState.Cancelled"/>.</summary>
        public PopupCancelReason? CancelReason { get; }

        /// <summary>Populated when <see cref="CancelReason"/> is <see cref="PopupCancelReason.LoadFailed"/>.</summary>
        public Exception Error { get; }

        public PopupResult(PopupId id, bool wasOpened, PopupCancelReason? cancelReason, Exception error)
        {
            Id = id;
            WasOpened = wasOpened;
            CancelReason = cancelReason;
            Error = error;
        }

        public static PopupResult ClosedNormally(PopupId id) => new PopupResult(id, true, null, null);

        public static PopupResult Cancelled(PopupId id, PopupCancelReason reason, Exception error = null, bool wasOpened = false)
            => new PopupResult(id, wasOpened, reason, error);

        public override string ToString()
            => CancelReason.HasValue
                ? $"Popup #{Id} cancelled ({CancelReason.Value})"
                : $"Popup #{Id} closed normally";
    }
}
