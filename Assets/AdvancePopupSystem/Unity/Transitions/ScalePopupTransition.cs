using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups.Unity
{
    /// <summary>
    /// Tweens a <see cref="RectTransform"/>'s local scale for in/out transitions.
    /// Common pairing: drop alongside <see cref="FadePopupTransition"/> + a
    /// <see cref="CompositePopupTransition"/> orchestrator on the popup prefab.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ScalePopupTransition : MonoBehaviour, IPopupTransition
    {
        [SerializeField] private RectTransform _target;
        [SerializeField] private Vector3 _fromScale = new Vector3(0.85f, 0.85f, 1f);
        [SerializeField] private Vector3 _toScale = Vector3.one;
        [SerializeField, Min(0f)] private float _inDuration = 0.2f;
        [SerializeField, Min(0f)] private float _outDuration = 0.2f;
        [SerializeField] private AnimationCurve _curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private bool _useUnscaledTime = true;

        private void Reset()
        {
            if (_target == null) _target = transform as RectTransform;
        }

        private void Awake()
        {
            if (_target == null) _target = transform as RectTransform;
        }

        public UniTask PlayInAsync(CancellationToken ct)
            => TweenAsync(_fromScale, _toScale, _inDuration, ct);

        public UniTask PlayOutAsync(CancellationToken ct)
            => TweenAsync(_target != null ? _target.localScale : _toScale, _fromScale, _outDuration, ct);

        private async UniTask TweenAsync(Vector3 from, Vector3 to, float duration, CancellationToken ct)
        {
            if (_target == null) return;   // destroyed already

            // EditMode (tests, edit-time previews) has no reliable player loop — snap to target.
            if (duration <= 0f || !Application.isPlaying)
            {
                _target.localScale = to;
                return;
            }

            _target.localScale = from;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                ct.ThrowIfCancellationRequested();

                float dt = _useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);
                float curved = _curve.Evaluate(t);

                if (_target == null) return;
                _target.localScale = Vector3.LerpUnclamped(from, to, curved);

                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            if (_target != null) _target.localScale = to;
        }
    }
}
