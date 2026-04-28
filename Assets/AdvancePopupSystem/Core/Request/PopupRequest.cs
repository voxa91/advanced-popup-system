using System;

namespace Popups
{
    /// <summary>
    /// Concrete request the engine consumes. Construct via the fluent builder
    /// (<see cref="For{TController}"/> / overloads) or via object initializer.
    /// </summary>
    public class PopupRequest : IPopupRequest
    {
        // ── Identity ───────────────────────────────────────────────
        public Type ControllerType { get; init; }
        public object Payload { get; init; }

        // ── Queue ordering (IPopupRequest) ─────────────────────────
        public int Priority { get; init; } = 0;
        public PopupDisplayMode DisplayMode { get; init; } = PopupDisplayMode.Regular;

        // ── Sourcing ───────────────────────────────────────────────
        /// <summary>Per-request override. <c>null</c> = resolve via
        /// <see cref="IPopupAssetProvider"/> on the controller, then registry, then throw.</summary>
        public IPopupAssetSource AssetSource { get; init; }

        /// <summary><c>null</c> = no remote content binding step.</summary>
        public IPopupContentBinder ContentBinder { get; init; }

        // ── Visuals ────────────────────────────────────────────────
        /// <summary><c>null</c> = use prefab Canvas's authored sorting; non-null overrides both
        /// sorting layer and sorting order together.</summary>
        public PopupSortingData Sorting { get; init; }

        /// <summary><c>null</c> = no backdrop, no input block.</summary>
        public IPopupBackdropSpec Backdrop { get; init; }

        // ── Robustness ─────────────────────────────────────────────
        public LoadPolicy LoadPolicy { get; init; } = LoadPolicy.Default;

        // ── Static fluent-builder entry points ─────────────────────

        /// <summary>Builder for a payload-less popup.</summary>
        public static PopupRequestBuilder For<TController>()
            where TController : class, IPopupController
            => new PopupRequestBuilder(typeof(TController), payload: null);

        /// <summary>Builder for a popup with a typed payload (no result).</summary>
        public static PopupRequestBuilder For<TController, TParam>(TParam payload)
            where TController : class, IPopupController<TParam>
            => new PopupRequestBuilder(typeof(TController), payload);

        /// <summary>Builder for a popup with a typed payload AND a typed result.</summary>
        public static PopupRequestBuilder<TResult> For<TController, TParam, TResult>(TParam payload)
            where TController : class, IPopupController<TParam, TResult>
            => new PopupRequestBuilder<TResult>(typeof(TController), payload);
    }

    /// <summary>
    /// Typed variant — used when calling <see cref="IPopupService.Show{TResult}"/>.
    /// </summary>
    public class PopupRequest<TResult> : PopupRequest, IPopupRequest<TResult> { }
}
