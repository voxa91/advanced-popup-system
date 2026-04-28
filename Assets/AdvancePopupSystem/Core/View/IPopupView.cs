using UnityEngine;

namespace Popups
{
    /// <summary>
    /// View contract for a popup. Implemented by a <see cref="MonoBehaviour"/> on the popup prefab.
    /// Views are dumb — they expose serialized references and forward UI events upward.
    /// All logic lives in the controller.
    /// </summary>
    public interface IPopupView
    {
        /// <summary>The view's root <see cref="GameObject"/>. Engine uses for activate/deactivate.</summary>
        GameObject GameObject { get; }

        /// <summary>The view's root <see cref="Transform"/>. Used for parenting.</summary>
        Transform Root { get; }

        /// <summary>The view's <see cref="Canvas"/>. Engine reads/writes <c>sortingLayerName</c>
        /// and <c>sortingOrder</c> here when <see cref="PopupSortingData"/> is supplied.</summary>
        Canvas Canvas { get; }

        /// <summary>The transition authored on the prefab. <c>null</c> = no transition;
        /// engine falls back to <see cref="ImmediatePopupTransition"/>.</summary>
        IPopupTransition Transition { get; }
    }
}
