using System;

namespace Popups
{
    /// <summary>
    /// Robustness configuration applied to a single popup show.
    /// One struct governs asset + content load uniformly: retries re-run the full pipeline.
    /// </summary>
    public sealed class LoadPolicy
    {
        public TimeSpan LoadTimeout { get; init; } = TimeSpan.FromSeconds(15);

        public int MaxRetries { get; init; } = 0;

        public IRetryDelayStrategy RetryDelay { get; init; } =
            RetryDelayStrategy.Constant(TimeSpan.FromMilliseconds(500));

        /// <summary>Optional fallback popup queued as a new show on final failure.
        /// Original handle still resolves with <see cref="PopupCancelReason.LoadFailed"/>.</summary>
        public IPopupRequest Fallback { get; init; }

        public Action<PopupLoadFailure> OnFailure { get; init; }

        /// <summary>Safety net for buggy <see cref="IPopupTransition"/> implementations.
        /// Force-advances the state machine if a transition takes longer than this.</summary>
        public TimeSpan TransitionSafetyTimeout { get; init; } = TimeSpan.FromSeconds(5);

        // ── Presets ────────────────────────────────────────────────
        public static LoadPolicy Default { get; } = new LoadPolicy();

        public static LoadPolicy NoRetries { get; } = new LoadPolicy { MaxRetries = 0 };

        public static LoadPolicy Resilient { get; } = new LoadPolicy
        {
            MaxRetries = 3,
            RetryDelay = RetryDelayStrategy.Exponential(TimeSpan.FromMilliseconds(500), 2.0),
        };
    }
}
