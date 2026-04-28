using UnityEngine;

namespace Popups.Tests.Fakes
{
    /// <summary>
    /// Minimal <see cref="IPopupView"/> for tests. Auto-resolves a Canvas and any
    /// <see cref="IPopupTransition"/> component sitting on the same GameObject — so tests
    /// can opt into transitions by simply adding the transition component before the view.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class FakeView : MonoBehaviour, IPopupView
    {
        private Canvas _canvas;
        private IPopupTransition _transition;
        private bool _transitionResolved;

        public GameObject GameObject => gameObject;
        public Transform Root => transform;

        public Canvas Canvas
        {
            get
            {
                if (_canvas == null) _canvas = GetComponent<Canvas>();
                return _canvas;
            }
        }

        public IPopupTransition Transition
        {
            get
            {
                if (!_transitionResolved)
                {
                    // GetComponent<IPopupTransition>() works since Unity 2019.x.
                    _transition = GetComponent<IPopupTransition>();
                    _transitionResolved = true;
                }
                return _transition;
            }
        }
    }
}
