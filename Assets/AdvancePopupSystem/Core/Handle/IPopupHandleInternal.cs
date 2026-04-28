namespace Popups
{
    /// <summary>
    /// Engine-side mutator surface for handles. Internal to <c>Popups.Core</c> so the engine
    /// can drive state and resolution without exposing setters on the public
    /// <see cref="IPopupHandle"/> contract.
    /// </summary>
    internal interface IPopupHandleInternal
    {
        /// <summary>Set the observable <see cref="IPopupHandle.State"/>; raises
        /// <c>StateChanged</c> if changed.</summary>
        void SetState(PopupState newState);

        /// <summary>Resolve the handle's completion task and fire <c>Completed</c> (once).</summary>
        void Resolve(PopupResult result);

        /// <summary>Bind the engine-side request-close callback. Set once, in PopupService.Show.</summary>
        void BindRequestClose(System.Action onRequestClose);
    }

    internal interface IPopupHandleInternal<TResult> : IPopupHandleInternal
    {
        /// <summary>Resolve the typed completion. Engine calls this; the base
        /// <see cref="IPopupHandleInternal.Resolve"/> is also invoked internally to keep the
        /// non-typed event/Completion in sync.</summary>
        void ResolveTyped(PopupResult<TResult> typedResult);
    }
}
