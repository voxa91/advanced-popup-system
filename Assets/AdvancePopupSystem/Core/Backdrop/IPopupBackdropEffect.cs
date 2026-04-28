using UnityEngine;

namespace Popups
{
    /// <summary>
    /// Optional plug-in for adding effects (blur, vignette, scanlines) to the engine-spawned
    /// backdrop GameObject. Engine calls <see cref="Apply"/> after the default backdrop is
    /// instantiated and parented.
    /// </summary>
    public interface IPopupBackdropEffect
    {
        void Apply(GameObject backdropRoot);
    }
}
