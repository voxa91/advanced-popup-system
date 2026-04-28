using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups.Unity
{
    /// <summary>
    /// Tweens a <see cref="CanvasGroup"/>'s alpha for in/out transitions.
    /// Drop on the popup prefab and reference from <c>PopupView._transitionComponent</c>.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    [DisallowMultipleComponent]
    public sealed class FadePopupTransition : MonoBehaviour, IPopupTransition
    {
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField, Min(0f)] private float _inDuration = 0.2f;
        [SerializeField, Min(0f)] private float _outDuration = 0.2f;
        [SerializeField] private AnimationCurve _curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private bool _useUnscaledTime = true;
        
        private CanvasGroup CanvasGroup
        {
            get
            {
                if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
                return _canvasGroup;
            }
        }

        private void Reset()
        {
            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
        }

        private void Awake()
        {
            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
        }

        public UniTask PlayInAsync(CancellationToken ct)
            => TweenAsync(0f, 1f, _inDuration, ct);

        public UniTask PlayOutAsync(CancellationToken ct)
            => TweenAsync(CanvasGroup.alpha, 0f, _outDuration, ct);

        private async UniTask TweenAsync(float from, float to, float duration, CancellationToken ct)
        {
            if (CanvasGroup == null)
            {
                // View was destroyed mid-tween; nothing to do.
                return;
            }

            // EditMode (tests, edit-time previews) has no reliable player loop — snap to target.
            if (duration <= 0f || !Application.isPlaying)
            {
                CanvasGroup.alpha = to;
                return;
            }

            CanvasGroup.alpha = from;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                ct.ThrowIfCancellationRequested();

                float dt = _useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);
                float curved = _curve.Evaluate(t);

                if (CanvasGroup == null) return;   // destroyed during tween
                CanvasGroup.alpha = Mathf.LerpUnclamped(from, to, curved);

                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            if (CanvasGroup != null) CanvasGroup.alpha = to;
        }
    }
}
