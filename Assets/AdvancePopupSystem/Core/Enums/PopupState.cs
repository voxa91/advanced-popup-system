namespace Popups
{
    /// <summary>
    /// Canonical popup lifecycle states.
    /// Forward-only progression through the happy path:
    /// <c>Created → Queued → Loading → Loaded → Opening → Open → Closing → Closed</c>.
    /// Cancellation reachable from <see cref="Created"/>, <see cref="Queued"/>,
    /// <see cref="Loading"/>, and <see cref="Loaded"/> only — once <see cref="Opening"/>
    /// starts, the close path runs through <see cref="Closing"/> to <see cref="Closed"/>.
    /// </summary>
    public enum PopupState
    {
        /// <summary>Controller instance constructed; not yet enqueued.</summary>
        Created = 0,

        /// <summary>Enqueued, awaiting promotion to load.</summary>
        Queued = 1,

        /// <summary>Asset and content load in flight, controller initializing.</summary>
        Loading = 2,

        /// <summary>Asset loaded, content bound, controller initialized; ready to play in-transition.</summary>
        Loaded = 3,

        /// <summary>In-transition playing.</summary>
        Opening = 4,

        /// <summary>Visible and interactive — the only stable state.</summary>
        Open = 5,

        /// <summary>Out-transition playing.</summary>
        Closing = 6,

        /// <summary>Terminal — popup completed normally.</summary>
        Closed = 7,

        /// <summary>Terminal — popup never reached <see cref="Open"/> (or service was disposed).
        /// Carries a <see cref="PopupCancelReason"/>.</summary>
        Cancelled = 8,
    }

    /// <summary>
    /// Convenience predicates over <see cref="PopupState"/>. Defined as extension methods
    /// so the state itself stays a flat enum.
    /// </summary>
    public static class PopupStateExtensions
    {
        public static bool IsLoading(this PopupState s) => s == PopupState.Loading || s == PopupState.Loaded;
        public static bool IsAnimating(this PopupState s) => s == PopupState.Opening || s == PopupState.Closing;
        public static bool IsTerminal(this PopupState s) => s == PopupState.Closed || s == PopupState.Cancelled;
        public static bool IsBeforeOpen(this PopupState s) => s < PopupState.Opening;
        public static bool IsAfterOpenStarted(this PopupState s) => s >= PopupState.Opening;
    }
}
