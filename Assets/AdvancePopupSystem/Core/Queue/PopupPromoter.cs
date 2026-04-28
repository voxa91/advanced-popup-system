using System.Collections.Generic;

namespace Popups
{
    /// <summary>
    /// Decides which queued request can run next given the current set of active records.
    /// Promotion policy:
    /// - <see cref="PopupDisplayMode.OnTopHidePrevious"/> always promotes (the loader closes
    ///   any prior OnTopHide).
    /// - <see cref="PopupDisplayMode.OnTopShowPrevious"/> always promotes — it's the
    ///   "appear alongside peers" mode and isn't blocked by anything.
    /// - <see cref="PopupDisplayMode.Regular"/> is blocked while another Regular is in
    ///   flight, or while an OnTopHide is in flight (so queued Regulars don't slip in
    ///   alongside an active OnTopHide).
    /// The queue itself stays a dumb priority-ordered data structure.
    /// </summary>
    internal sealed class PopupPromoter
    {
        private readonly IPopupQueue<PopupRequest> _queue;
        private readonly List<PopupRecord> _activeRecords;

        public PopupPromoter(IPopupQueue<PopupRequest> queue, List<PopupRecord> activeRecords)
        {
            _queue = queue;
            _activeRecords = activeRecords;
        }

        /// <summary>Find the highest-priority promotable request, remove it from the queue,
        /// and return it. Returns false if nothing is promotable right now.</summary>
        public bool TryDequeueNextPromotable(out PopupRequest request)
            => _queue.TryDequeue(CanPromote, out request);

        private bool CanPromote(PopupRequest req)
        {
            switch (req.DisplayMode)
            {
                case PopupDisplayMode.OnTopHidePrevious:
                case PopupDisplayMode.OnTopShowPrevious:
                    return true;

                case PopupDisplayMode.Regular:
                    return !HasActive(PopupDisplayMode.Regular)
                        && !HasActive(PopupDisplayMode.OnTopHidePrevious);

                default:
                    return false;
            }
        }

        /// <summary>Is any active record (non-terminal, non-Queued) currently in the given
        /// display mode?</summary>
        private bool HasActive(PopupDisplayMode mode)
        {
            foreach (var r in _activeRecords)
            {
                if (r.Request.DisplayMode != mode) continue;
                if (r.State.IsTerminal()) continue;
                if (r.State == PopupState.Queued) continue;
                return true;
            }
            return false;
        }
    }
}
