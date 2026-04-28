using System;
using UnityEngine;

namespace Popups
{
    /// <summary>
    /// Engine-spawned backdrop instance. Created by an <see cref="IPopupBackdropFactory"/>
    /// when a popup request supplies a non-null <see cref="IPopupBackdropSpec"/>.
    /// </summary>
    public interface IPopupBackdropView
    {
        /// <summary>The backdrop's root GameObject. Engine destroys this on close.</summary>
        GameObject GameObject { get; }

        /// <summary>Backdrop's Canvas. Engine pins <c>sortingOrder = view.Canvas.sortingOrder - 1</c>
        /// after popup view's order is known.</summary>
        Canvas Canvas { get; }

        /// <summary>Backdrop's transition. Plays in parallel with the popup's transition.
        /// May be <c>null</c> for an instant backdrop.</summary>
        IPopupTransition Transition { get; }

        /// <summary>Raised when the user clicks the backdrop (only if the spec specifies
        /// <see cref="IPopupBackdropSpec.CloseOnClick"/> = true and <see cref="IPopupBackdropSpec.BlocksInput"/> = true).</summary>
        event Action Clicked;
    }
}
