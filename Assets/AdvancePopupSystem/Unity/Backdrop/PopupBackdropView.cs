using System;
using UnityEngine;

namespace Popups.Unity
{
    /// <summary>
    /// MonoBehaviour implementation of <see cref="IPopupBackdropView"/>. Engine-spawned by
    /// <see cref="DefaultPopupBackdropFactory"/>; not manually authored.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PopupBackdropView : MonoBehaviour, IPopupBackdropView
    {
        private Canvas _canvas;
        private IPopupTransition _transition;

        public GameObject GameObject => gameObject;
        public Canvas Canvas => _canvas;
        public IPopupTransition Transition => _transition;

        public event Action Clicked;

        /// <summary>Wired by the factory after it sets up the GameObject hierarchy.</summary>
        internal void Bind(Canvas canvas, IPopupTransition transition)
        {
            _canvas = canvas;
            _transition = transition;
        }

        /// <summary>Called by the click handler the factory wires up.</summary>
        internal void RaiseClicked() => Clicked?.Invoke();
    }
}
