using System.Threading;

namespace Popups
{
    /// <summary>
    /// The controller's only window onto the engine, supplied via
    /// <see cref="IPopupController.InitializeAsync"/>.
    /// Minimal four-field surface; logger / DI / request access intentionally omitted.
    ///
    /// Lifetime rules:
    /// <list type="bullet">
    ///   <item>Valid from <see cref="IPopupController.InitializeAsync"/> onward.</item>
    ///   <item><see cref="CancellationToken"/> cancels at entry to <see cref="PopupState.Closing"/>.</item>
    ///   <item><see cref="View"/> is destroyed before the controller is disposed —
    ///         do not access it from <see cref="IPopupController.OnClosedAsync"/>.</item>
    /// </list>
    /// </summary>
    public interface IPopupContext
    {
        /// <summary>The handle for this popup. Use <c>Handle.RequestClose()</c> for self-close.</summary>
        IPopupHandle Handle { get; }

        /// <summary>The instantiated view. Cast to your typed view in InitializeAsync.</summary>
        IPopupView View { get; }

        /// <summary>The popup service, for spawning child popups (nested pattern).</summary>
        IPopupService Service { get; }

        /// <summary>Cancels at <see cref="PopupState.Closing"/>. Pass to child <c>Show()</c> calls
        /// to cascade-close children when this popup closes.</summary>
        CancellationToken CancellationToken { get; }
    }
}
