using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups.Unity
{
    /// <summary>
    /// Subscribes to <see cref="IPopupService.PopupLoadingStarted"/> /
    /// <see cref="IPopupService.PopupLoadingCompleted"/> and shows an animated overlay during
    /// loading.
    /// <list type="bullet">
    /// <item><b>Debounce show</b> by <see cref="ShowAfterSeconds"/> so quick loads don't flash.</item>
    /// <item><b>Min-visible</b> guard (<see cref="MinVisibleSeconds"/>) prevents flicker once shown.</item>
    /// <item><b>Reference-count</b> concurrent loads — the indicator stays visible while any popup is loading.</item>
    /// <item><b>Fade</b> in/out via <see cref="CanvasGroup"/> alpha.</item>
    /// <item><b>High sort order</b> — author the prefab Canvas with a sortingOrder above all popups.</item>
    /// <item><b>Idempotent <see cref="ForceHide"/></b> for diagnostic recovery.</item>
    /// </list>
    /// Drop the prefab into a scene, call <see cref="Bind"/> from your bootstrap.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PopupLoadingIndicator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CanvasGroup _canvasGroup;

        /// <summary>Optional spinner — rotated each frame at <see cref="SpinnerRpm"/>.</summary>
        [SerializeField] private RectTransform _spinner;

        [Header("Behavior")]
        [Tooltip("Don't show the indicator until loading has been in flight for this long. " +
                 "Prevents flashing on quick loads.")]
        [SerializeField, Min(0f)] private float _showAfterSeconds = 0.2f;

        [Tooltip("Once shown, stay visible for at least this long. Prevents flicker.")]
        [SerializeField, Min(0f)] private float _minVisibleSeconds = 0.3f;

        [SerializeField, Min(0f)] private float _fadeInDuration = 0.15f;
        [SerializeField, Min(0f)] private float _fadeOutDuration = 0.2f;

        [Tooltip("Spinner rotation rate in revolutions per minute. Set 0 to disable.")]
        [SerializeField] private float _spinnerRpm = 120f;

        [Tooltip("If true, the indicator's GameObject is set inactive when fully hidden " +
                 "(saves Update calls). Disable if your prefab has external scripts that need to keep ticking.")]
        [SerializeField] private bool _deactivateWhenHidden = true;

        // ── Public configuration ───────────────────────────────────

        public float ShowAfterSeconds { get => _showAfterSeconds; set => _showAfterSeconds = Mathf.Max(0, value); }
        public float MinVisibleSeconds { get => _minVisibleSeconds; set => _minVisibleSeconds = Mathf.Max(0, value); }
        public float FadeInDuration { get => _fadeInDuration; set => _fadeInDuration = Mathf.Max(0, value); }
        public float FadeOutDuration { get => _fadeOutDuration; set => _fadeOutDuration = Mathf.Max(0, value); }
        public float SpinnerRpm { get => _spinnerRpm; set => _spinnerRpm = value; }

        /// <summary>Number of popups currently in the Loading state, as observed by this indicator.
        /// Useful for tests / diagnostics.</summary>
        public int ActiveLoadCount { get; private set; }

        /// <summary>True when the indicator is currently visible (post-fade-in, pre-fade-out).</summary>
        public bool IsVisible { get; private set; }

        // ── Internals ──────────────────────────────────────────────

        private IPopupService _service;
        private CancellationTokenSource _showCts;   // cancellation for the debounced show + fade-in
        private CancellationTokenSource _hideCts;   // cancellation for the min-visible wait + fade-out
        private float _shownAtRealtime = -1f;       // realtime when the fade-in completed; for min-visible math

        private void Awake()
        {
            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null) _canvasGroup.alpha = 0f;
            if (_deactivateWhenHidden) gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            Unbind();
            CancelTimers();
        }

        private void Update()
        {
            if (IsVisible && _spinner != null && Mathf.Abs(_spinnerRpm) > 0.0001f)
            {
                _spinner.Rotate(0f, 0f, -_spinnerRpm * 6f * Time.unscaledDeltaTime);
            }
        }

        // ── Public API ─────────────────────────────────────────────

        /// <summary>Subscribe to a service's loading events. Call once at bootstrap.</summary>
        public void Bind(IPopupService service)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            Unbind();
            _service = service;
            _service.PopupLoadingStarted += OnLoadingStarted;
            _service.PopupLoadingCompleted += OnLoadingCompleted;
        }

        /// <summary>Unsubscribe — safe to call without a prior Bind.</summary>
        public void Unbind()
        {
            if (_service == null) return;
            _service.PopupLoadingStarted -= OnLoadingStarted;
            _service.PopupLoadingCompleted -= OnLoadingCompleted;
            _service = null;
        }

        /// <summary>Diagnostic recovery: immediately hide and reset state. Use only if the
        /// indicator gets stuck (which shouldn't happen — engine is supposed to fire
        /// PopupLoadingCompleted reliably).</summary>
        public void ForceHide()
        {
            CancelTimers();
            ActiveLoadCount = 0;
            IsVisible = false;
            _shownAtRealtime = -1f;
            if (_canvasGroup != null) _canvasGroup.alpha = 0f;
            if (_deactivateWhenHidden) gameObject.SetActive(false);
        }

        // ── Event handlers ─────────────────────────────────────────

        private void OnLoadingStarted(IPopupHandle _)
        {
            ActiveLoadCount++;

            // Cancel pending hide if any — we're now active again.
            _hideCts?.Cancel();
            _hideCts?.Dispose();
            _hideCts = null;

            if (IsVisible)
            {
                // Already visible — restart the min-visible window so a quick
                // hide/show transition won't fail anti-flicker timing.
                _shownAtRealtime = Time.unscaledTime;
                return;
            }

            // Schedule a debounced show. If a show was already pending, leave it alone.
            if (_showCts == null)
            {
                _showCts = new CancellationTokenSource();
                DelayedShowAsync(_showCts.Token).Forget();
            }
        }

        private void OnLoadingCompleted(IPopupHandle _)
        {
            ActiveLoadCount = Mathf.Max(0, ActiveLoadCount - 1);
            if (ActiveLoadCount > 0) return;

            // Last load done. If we never actually showed, just cancel the pending show.
            if (!IsVisible)
            {
                _showCts?.Cancel();
                _showCts?.Dispose();
                _showCts = null;
                return;
            }

            // Schedule fade-out, but respect MinVisibleSeconds.
            float visibleFor = _shownAtRealtime > 0f ? Time.unscaledTime - _shownAtRealtime : 0f;
            float wait = Mathf.Max(0f, _minVisibleSeconds - visibleFor);

            _hideCts?.Cancel();
            _hideCts?.Dispose();
            _hideCts = new CancellationTokenSource();
            DelayedHideAsync(wait, _hideCts.Token).Forget();
        }

        // ── Show / Hide flows ──────────────────────────────────────

        private async UniTaskVoid DelayedShowAsync(CancellationToken ct)
        {
            try
            {
                if (_showAfterSeconds > 0f)
                {
                    await UniTask.Delay(
                        TimeSpan.FromSeconds(_showAfterSeconds),
                        DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, ct);
                }
                if (ct.IsCancellationRequested) return;
                if (ActiveLoadCount == 0) return;   // race: load completed during debounce

                // Become visible.
                if (_deactivateWhenHidden) gameObject.SetActive(true);
                IsVisible = true;

                await FadeAsync(0f, 1f, _fadeInDuration, ct);
                if (ct.IsCancellationRequested) return;

                _shownAtRealtime = Time.unscaledTime;

                // If load already completed during the fade-in, we still respect MinVisibleSeconds —
                // OnLoadingCompleted scheduled a hide; let it run.
            }
            catch (OperationCanceledException) { /* expected */ }
            finally
            {
                if (_showCts != null && _showCts.Token == ct)
                {
                    _showCts.Dispose();
                    _showCts = null;
                }
            }
        }

        private async UniTaskVoid DelayedHideAsync(float waitSeconds, CancellationToken ct)
        {
            try
            {
                if (waitSeconds > 0f)
                {
                    await UniTask.Delay(
                        TimeSpan.FromSeconds(waitSeconds),
                        DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, ct);
                }
                if (ct.IsCancellationRequested) return;
                if (ActiveLoadCount > 0) return;   // race: a new load started during wait

                float currentAlpha = _canvasGroup != null ? _canvasGroup.alpha : 1f;
                await FadeAsync(currentAlpha, 0f, _fadeOutDuration, ct);
                if (ct.IsCancellationRequested) return;

                IsVisible = false;
                _shownAtRealtime = -1f;
                if (_deactivateWhenHidden) gameObject.SetActive(false);
            }
            catch (OperationCanceledException) { /* expected */ }
            finally
            {
                if (_hideCts != null && _hideCts.Token == ct)
                {
                    _hideCts.Dispose();
                    _hideCts = null;
                }
            }
        }

        private async UniTask FadeAsync(float from, float to, float duration, CancellationToken ct)
        {
            if (_canvasGroup == null) return;
            if (duration <= 0f)
            {
                _canvasGroup.alpha = to;
                return;
            }

            _canvasGroup.alpha = from;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (ct.IsCancellationRequested) return;
                if (_canvasGroup == null) return;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _canvasGroup.alpha = Mathf.LerpUnclamped(from, to, t);
                await UniTask.Yield(PlayerLoopTiming.Update);
            }
            if (_canvasGroup != null) _canvasGroup.alpha = to;
        }

        private void CancelTimers()
        {
            try { _showCts?.Cancel(); _showCts?.Dispose(); } catch { /* swallow */ }
            try { _hideCts?.Cancel(); _hideCts?.Dispose(); } catch { /* swallow */ }
            _showCts = null;
            _hideCts = null;
        }
    }
}
