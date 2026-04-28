using UnityEngine;

namespace Popups
{
    /// <summary>
    /// Construction-time configuration for <c>PopupService</c>.
    /// </summary>
    public sealed class PopupServiceConfig
    {
        /// <summary>Parent transform for spawned popup canvases.
        /// <c>null</c> = engine auto-creates a <c>[Popups]</c> GameObject in DontDestroyOnLoad.</summary>
        public Transform PopupRoot { get; init; }

        /// <summary>Optional secondary asset-source resolution mechanism.
        /// Primary is <see cref="IPopupAssetProvider"/> on the controller.</summary>
        public IPopupRegistry Registry { get; init; }

        /// <summary>How controllers are constructed. <c>null</c> = <c>Activator.CreateInstance</c>
        /// (parameterless ctor required). Plug a DI container's resolver here to construct
        /// controllers with injected dependencies.</summary>
        public IPopupControllerFactory ControllerFactory { get; init; }

        /// <summary>Backdrop factory used when a popup request supplies an
        /// <see cref="IPopupBackdropSpec"/>. <c>null</c> = falls back to
        /// <see cref="DefaultBackdropFactory"/>; if that's also null, requests with a backdrop
        /// throw at <c>Show</c> time.</summary>
        public IPopupBackdropFactory BackdropFactory { get; init; }

        /// <summary>Static fallback applied when a config instance doesn't supply
        /// <see cref="BackdropFactory"/>. <c>Popups.Unity</c> registers a default automatically
        /// at runtime — consumers using just <c>Popups.Core</c> must set this themselves
        /// or pass a factory per-config.</summary>
        public static IPopupBackdropFactory DefaultBackdropFactory { get; set; }
    }
}
