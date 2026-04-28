using UnityEngine;

namespace Popups.Unity
{
    /// <summary>
    /// Optional base class for popup views, providing the standard plumbing for
    /// <see cref="IPopupView"/>. The view is dumb — exposes serialized
    /// references and forwards UI events upward; logic lives in the controller.
    ///
    /// Implementations subclass this and add their own serialized references
    /// (buttons, text fields, etc.) for the controller to read in <c>InitializeAsync</c>.
    /// </summary>
    [DisallowMultipleComponent]
    public abstract class PopupView : MonoBehaviour, IPopupView
    {
        [SerializeField] protected Canvas _canvas;

        /// <summary>Serialized as <see cref="MonoBehaviour"/> because Unity can't serialize
        /// interface fields directly. Drop a <see cref="MonoBehaviour"/> that implements
        /// <see cref="IPopupTransition"/> here (or leave null for instant).</summary>
        [SerializeField] protected MonoBehaviour _transitionComponent;

        public GameObject GameObject => gameObject;
        public Transform Root => transform;
        public Canvas Canvas => _canvas;
        public IPopupTransition Transition => _transitionComponent as IPopupTransition;

        /// <summary>Auto-wires the Canvas reference when the component is added in the editor.</summary>
        protected virtual void Reset()
        {
            if (_canvas == null) _canvas = GetComponent<Canvas>();
        }
    }
}
