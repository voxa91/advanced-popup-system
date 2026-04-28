using System;

namespace Popups
{
    /// <summary>
    /// Outcome of a typed popup show operation. <see cref="HasValue"/> distinguishes
    /// "user produced a result" from "user dismissed without producing one".
    /// </summary>
    public readonly struct PopupResult<TResult>
    {
        public PopupId Id { get; }

        /// <summary>True if the popup reached <see cref="PopupState.Open"/> at any point.</summary>
        public bool WasOpened { get; }

        /// <summary>True if the controller produced a result before close.
        /// When false, <see cref="Value"/> is undefined.</summary>
        public bool HasValue { get; }

        public TResult Value { get; }

        public PopupCancelReason? CancelReason { get; }

        public Exception Error { get; }

        public PopupResult(PopupId id, bool wasOpened, bool hasValue, TResult value, PopupCancelReason? cancelReason, Exception error)
        {
            Id = id;
            WasOpened = wasOpened;
            HasValue = hasValue;
            Value = value;
            CancelReason = cancelReason;
            Error = error;
        }

        public static PopupResult<TResult> ClosedWithValue(PopupId id, TResult value)
            => new PopupResult<TResult>(id, true, true, value, null, null);

        public static PopupResult<TResult> ClosedWithoutValue(PopupId id)
            => new PopupResult<TResult>(id, true, false, default, null, null);

        public static PopupResult<TResult> Cancelled(PopupId id, PopupCancelReason reason, Exception error = null, bool wasOpened = false)
            => new PopupResult<TResult>(id, wasOpened, false, default, reason, error);

        /// <summary>Strip the typed value to the non-generic envelope (used when typed handle
        /// fires its non-generic <c>Completed</c> event for downcast subscribers).</summary>
        public PopupResult ToBase() => new PopupResult(Id, WasOpened, CancelReason, Error);

        public override string ToString()
        {
            if (CancelReason.HasValue) return $"Popup #{Id} cancelled ({CancelReason.Value})";
            return HasValue ? $"Popup #{Id} closed with value: {Value}" : $"Popup #{Id} closed without value";
        }
    }
}
