using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups
{
    /// <summary>
    /// Owns the load + open phases of the popup lifecycle: asset instantiation, view
    /// resolution, sorting, backdrop spawning, OnTopHidePrevious peer-close, content
    /// binding, controller initialization, in-transition, and retry / fallback handling.
    /// The close path stays on <see cref="PopupService"/>.
    /// </summary>
    internal sealed class PopupLoader
    {
        private readonly PopupService _service;
        private readonly PopupAssetSourceResolver _assetSourceResolver;

        public PopupLoader(PopupService service, PopupAssetSourceResolver assetSourceResolver)
        {
            _service = service;
            _assetSourceResolver = assetSourceResolver;
        }

        public async UniTaskVoid BeginAsync(PopupRecord record)
        {
            record.TransitionTo(PopupState.Loading);
            _service.RaiseLoadingStarted(record.Handle);

            if (!await RunLoadWithRetriesAsync(record)) return;

            if (record.State.IsTerminal()) return;
            record.TransitionTo(PopupState.Loaded);
            _service.RaiseLoadingCompleted(record.Handle);

            await RunOpenPhaseAsync(record);
        }

        /// <summary>Runs the load pipeline with retries. Returns true when the popup is loaded;
        /// false on cancellation or final failure (cleanup + finish are already done).</summary>
        private async UniTask<bool> RunLoadWithRetriesAsync(PopupRecord record)
        {
            var policy = record.Request.LoadPolicy ?? LoadPolicy.Default;
            int maxAttempts = 1 + Math.Max(0, policy.MaxRetries);
            Exception lastException = null;
            PopupLoadPhase lastPhase = PopupLoadPhase.AssetLoad;

            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    await TryLoadOnceAsync(record);
                    return true;
                }
                catch (OperationCanceledException)
                {
                    CleanupPartialLoad(record);
                    FinishIfStillRunning(record, PopupCancelReason.CancelledByToken);
                    return false;
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    lastPhase = DeterminePhase(record);
                    CleanupPartialLoad(record);

                    if (attempt >= maxAttempts) break;

                    var delay = policy.RetryDelay?.GetDelay(attempt) ?? TimeSpan.Zero;
                    if (delay <= TimeSpan.Zero) continue;

                    try
                    {
                        await UniTask.Delay(delay, ignoreTimeScale: true, cancellationToken: record.Cts.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        FinishIfStillRunning(record, PopupCancelReason.CancelledByToken);
                        return false;
                    }
                }
            }

            RecordLoadFailure(record, policy, lastException, lastPhase, maxAttempts);
            return false;
        }

        /// <summary>Opening → in-transition → Open → OnOpenedAsync, with race-condition guards.</summary>
        private async UniTask RunOpenPhaseAsync(PopupRecord record)
        {
            try
            {
                if (record.State.IsTerminal())
                    return;
                record.TransitionTo(PopupState.Opening);
                await record.Controller.OnOpeningAsync(record.Cts.Token);
                if (record.State != PopupState.Opening)
                    return;

                await PopupTransitionOrchestrator.PlayAsync(record, isIn: true, record.Cts.Token);
                if (record.State != PopupState.Opening)
                    return;

                record.TransitionTo(PopupState.Open);
                _service.RaisePopupOpened(record.Handle);
                await record.Controller.OnOpenedAsync(record.Cts.Token);
            }
            catch (OperationCanceledException)
            {
                FinishIfStillRunning(record, PopupCancelReason.CancelledByToken);
            }
            catch (Exception ex)
            {
                FinishIfStillRunning(record, PopupCancelReason.LoadFailed, ex);
            }
        }

        /// <summary>One load attempt: asset → view → sorting → backdrop → close-peers →
        /// content-bind → context + InitializeAsync. Throws on any failure.</summary>
        private async UniTask TryLoadOnceAsync(PopupRecord record)
        {
            record.Cts.Token.ThrowIfCancellationRequested();

            var assetSource = _assetSourceResolver.Resolve(record.Request, record.Controller);
            var assetHandle = await assetSource.LoadAndInstantiateAsync(_service.PopupRoot, record.Cts.Token);

            if (record.State.IsTerminal())
            {
                assetHandle?.Dispose();
                throw new OperationCanceledException(record.Cts.Token);
            }
            record.AssetHandle = assetHandle;

            var view = assetHandle.Instance.GetComponent<IPopupView>();
            if (view == null)
            {
                throw new InvalidOperationException(
                    $"Prefab for {record.Request.ControllerType.Name} does not have an " +
                    $"IPopupView component on its root.");
            }
            record.View = view;

            // Wake the instance — prefab templates may be authored inactive.
            // The engine guarantees the popup is active before lifecycle hooks and transitions run.
            if (!assetHandle.Instance.activeSelf)
                assetHandle.Instance.SetActive(true);

            // Per-request sorting override.
            if (record.Request.Sorting is { } sorting && view.Canvas != null)
            {
                view.Canvas.overrideSorting = true;
                view.Canvas.sortingLayerName = sorting.SortingLayer;
                view.Canvas.sortingOrder = sorting.SortingOrder;
            }

            if (record.Request.Backdrop is { } backdropSpec)
            {
                var factory = _service.Config.BackdropFactory ?? PopupServiceConfig.DefaultBackdropFactory;
                if (factory == null)
                {
                    throw new InvalidOperationException(
                        $"Popup {record.Request.ControllerType.Name} requires a backdrop, but no " +
                        $"IPopupBackdropFactory is available. Either set " +
                        $"PopupServiceConfig.BackdropFactory or PopupServiceConfig.DefaultBackdropFactory.");
                }

                var backdropName = $"PopupBackdrop_{record.Id}_{record.Request.ControllerType.Name}";
                var backdrop = factory.Create(_service.PopupRoot, backdropSpec, backdropName);

                if (backdrop?.Canvas != null && view.Canvas != null)
                {
                    backdrop.Canvas.overrideSorting = true;
                    backdrop.Canvas.sortingLayerName = view.Canvas.sortingLayerName;
                    backdrop.Canvas.sortingOrder = view.Canvas.sortingOrder - 1;
                }
                backdrop.Clicked += record.Handle.RequestClose;
                record.Backdrop = backdrop;
            }

            // OnTopHidePrevious closes every peer that's already in flight (Loading or
            // beyond) so this one stands alone. Queued peers are left intact — they'll run
            // normally after this popup closes.
            if (record.Request.DisplayMode == PopupDisplayMode.OnTopHidePrevious)
            {
                foreach (var peer in _service.ActiveRecordsSnapshot())
                {
                    if (ReferenceEquals(peer, record)) continue;
                    if (peer.State.IsTerminal()) continue;
                    if (peer.State == PopupState.Queued) continue;
                    peer.Handle.RequestClose();
                }
            }

            // Content binder phase (sequential, post-asset, pre-Initialize).
            if (record.Request.ContentBinder != null)
            {
                await record.Request.ContentBinder.BindAsync(view, record.Cts.Token);
                if (record.State.IsTerminal()) throw new OperationCanceledException(record.Cts.Token);
            }

            var context = new PopupContext(record.Handle, view, _service, record.Cts.Token);
            record.Context = context;
            await record.Controller.InitializeAsync(context, record.Cts.Token);
        }

        /// <summary>Cleanup partial state from a failed load attempt so the next retry starts fresh.
        /// Idempotent.</summary>
        private void CleanupPartialLoad(PopupRecord record)
        {
            if (record.Backdrop != null)
            {
                try { record.Backdrop.Clicked -= record.Handle.RequestClose; } catch { /* swallow */ }
                try
                {
                    var bgo = record.Backdrop.GameObject;
                    if (bgo != null)
                    {
                        if (Application.isPlaying)
                        {
                            UnityEngine.Object.Destroy(bgo);
                        }
                        else
                        {
                            UnityEngine.Object.DestroyImmediate(bgo);
                        }
                    }
                }
                catch { /* swallow */ }
                record.Backdrop = null;
            }

            if (record.AssetHandle != null && !record.AssetHandle.IsDisposed)
            {
                try
                {
                    if (record.View?.Root != null)
                    {
                        record.View.Root.SetParent(null, worldPositionStays: false);
                    }
                    record.AssetHandle.Dispose();
                }
                catch { /* swallow */ }
            }
            record.AssetHandle = null;
            record.View = null;
            record.Context = null;
        }

        /// <summary>Final-failure path: log, fire OnFailure, raise LoadingCompleted, finish the
        /// record as LoadFailed, and enqueue the policy's Fallback popup if configured.</summary>
        private void RecordLoadFailure(
            PopupRecord record,
            LoadPolicy policy,
            Exception lastException,
            PopupLoadPhase lastPhase,
            int attempts)
        {
            var failure = new PopupLoadFailure(
                record.Id, record.Request.ControllerType, lastPhase, lastException, attempts);

            // Surface to the console regardless of whether OnFailure is wired —
            // silent load failures hide real bugs.
            Debug.LogError(
                $"[Popups] Failed to load {record.Request.ControllerType.Name} after " +
                $"{attempts} attempt(s) (phase: {lastPhase}). See exception below.");
            if (lastException != null)
                Debug.LogException(lastException);

            try { policy.OnFailure?.Invoke(failure); }
            catch (Exception cbEx) { Debug.LogException(cbEx); }

            try { _service.RaiseLoadingCompleted(record.Handle); }
            catch (Exception cbEx) { Debug.LogException(cbEx); }

            FinishIfStillRunning(record, PopupCancelReason.LoadFailed, lastException);

            if (policy.Fallback != null && !_service.IsDisposed)
            {
                try { _service.Show(policy.Fallback); }
                catch (Exception fEx) { Debug.LogException(fEx); }
            }
        }

        private void FinishIfStillRunning(PopupRecord record, PopupCancelReason reason, Exception error = null)
        {
            if (record.State.IsTerminal()) return;
            if (record.State == PopupState.Closing) return;
            _service.FinishRecord(record, reason, error);
        }

        /// <summary>Heuristic: a null view means we hadn't gotten past asset+view resolution.</summary>
        private static PopupLoadPhase DeterminePhase(PopupRecord record)
            => record.View == null ? PopupLoadPhase.AssetLoad : PopupLoadPhase.ContentBind;
    }
}
