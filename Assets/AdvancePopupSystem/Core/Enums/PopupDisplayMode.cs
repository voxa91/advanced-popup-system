namespace Popups
{
    /// <summary>
    /// Determines a popup's relationship to currently-visible peers when it opens.
    /// Display mode is absolute; priority orders within the queue only.
    /// </summary>
    public enum PopupDisplayMode
    {
        /// <summary>Default — opens only when no other Regular popup is currently open.
        /// Multiple Regular popups serialize through the queue.</summary>
        Regular = 0,

        /// <summary>Opens immediately on top of currently-visible peers.
        /// Peers stay visible (z-stacking).</summary>
        OnTopShowPrevious = 1,

        /// <summary>Opens immediately on top of currently-visible peers and hides them
        /// (<c>SetActive(false)</c>) until this popup closes.</summary>
        OnTopHidePrevious = 2,
    }
}
