namespace Popups
{
    /// <summary>
    /// Why a popup ended in <see cref="PopupState.Cancelled"/> instead of <see cref="PopupState.Closed"/>.
    /// </summary>
    public enum PopupCancelReason
    {
        /// <summary>The <see cref="System.Threading.CancellationToken"/> passed to <c>Show</c>
        /// was cancelled, or <c>RequestClose()</c> was called before the popup reached Open.</summary>
        CancelledByToken = 0,

        /// <summary>Asset load or content bind failed and all retries in <see cref="LoadPolicy"/>
        /// were exhausted. Inspect <c>PopupResult.Error</c> for details.</summary>
        LoadFailed = 1,

        /// <summary>The popup was preempted by a higher-priority popup with display mode
        /// <c>OnTopHidePrevious</c>. Reserved for future use; not emitted by current display-mode policy.</summary>
        ReplacedByHigherPriority = 2,

        /// <summary><see cref="IPopupService.Dispose"/> was called while the popup was active or queued.</summary>
        ServiceDisposed = 3,
    }
}
