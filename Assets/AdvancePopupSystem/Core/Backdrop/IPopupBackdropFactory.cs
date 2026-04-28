using UnityEngine;

namespace Popups
{
    /// <summary>
    /// Constructs <see cref="IPopupBackdropView"/> instances. Default implementation lives in
    /// <c>Popups.Unity</c> and registers itself as the static default at runtime.
    /// </summary>
    public interface IPopupBackdropFactory
    {
        /// <summary>Create a configured backdrop instance under <paramref name="parent"/>,
        /// applying the spec's color, input-blocking, click-to-close, and effect.</summary>
        IPopupBackdropView Create(Transform parent, IPopupBackdropSpec spec, string name);
    }
}
