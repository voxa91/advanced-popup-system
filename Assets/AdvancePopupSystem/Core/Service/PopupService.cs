using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups
{
    public sealed class PopupService : IPopupService
    {
        private readonly PopupServiceConfig _config;
        private readonly PopupIdGenerator _idGen = new PopupIdGenerator();
        private readonly IPopupQueue<PopupRequest> _queue = new PriorityPopupQueue<PopupRequest>();
        private readonly List<PopupRecord> _activeRecords = new List<PopupRecord>();
        private readonly Dictionary<PopupRequest, PopupRecord> _recordByRequest = new Dictionary<PopupRequest, PopupRecord>();
        
        private readonly CancellationTokenSource _shutdownCts = new CancellationTokenSource();

        private readonly PopupPromoter _promoter;
        private readonly PopupLoader _loader;
        private readonly PopupCloser _closer;

        private Transform _popupRoot;
        private bool _popupRootIsAutocreated;
        private bool _disposed;

        public PopupService(PopupServiceConfig config = null)
        {
            _config = config ?? new PopupServiceConfig();
            _popupRoot = ResolvePopupRoot(_config);
            _promoter = new PopupPromoter(_queue, _activeRecords);
            _loader = new PopupLoader(this, new PopupAssetSourceResolver(_config.Registry));
            _closer = new PopupCloser(this);
#if UNITY_EDITOR
            Diagnostics.PopupServiceDebugRegistry.Register(this);
#endif
        }

        // ── Internal surface for PopupLoader / PopupCloser ─────────

        internal PopupServiceConfig Config => _config;
        internal Transform PopupRoot => _popupRoot;
        internal bool IsDisposed => _disposed;
        internal CancellationToken ShutdownToken => _shutdownCts.Token;
        internal PopupRecord[] ActiveRecordsSnapshot() => _activeRecords.ToArray();
        internal void RaiseLoadingStarted(IPopupHandle h) => PopupLoadingStarted?.Invoke(h);
        internal void RaiseLoadingCompleted(IPopupHandle h) => PopupLoadingCompleted?.Invoke(h);
        internal void RaisePopupOpened(IPopupHandle h) => PopupOpened?.Invoke(h);

        // ── IPopupService: public API ──────────────────────────────

        public IPopupHandle Show(IPopupRequest request, CancellationToken ct = default)
        {
            ThrowIfDisposed();
            var pr = PopupRequestValidator.ValidateAndUnwrap(request);

            var id = _idGen.Next();
            var handle = new PopupHandle(id);
            ShowInternal(pr, handle, ct);
            return handle;
        }

        public IPopupHandle<TResult> Show<TResult>(IPopupRequest<TResult> request, CancellationToken ct = default)
        {
            ThrowIfDisposed();
            var pr = PopupRequestValidator.ValidateAndUnwrap(request);
            PopupRequestValidator.ValidateResultType<TResult>(pr.ControllerType);

            var id = _idGen.Next();
            var handle = new PopupHandle<TResult>(id);
            ShowInternal(pr, handle, ct);
            return handle;
        }

        public bool CloseTop()
        {
            ThrowIfDisposed();
            var top = TopActivePopup;
            if (top == null) return false;
            top.RequestClose();
            return true;
        }

        public async UniTask CloseAllAsync(CancellationToken ct = default)
        {
            ThrowIfDisposed();
            if (_activeRecords.Count == 0) return;

            var snapshot = _activeRecords.Select(r => (IPopupHandle)r.Handle).ToArray();
            foreach (var h in snapshot) h.RequestClose();

            await UniTask.WhenAll(snapshot.Select(h => h.Completion))
                .AttachExternalCancellation(ct);
        }

        public async UniTask WaitUntilAllClosedAsync(CancellationToken ct = default)
        {
            ThrowIfDisposed();
            if (!IsAnyPopupActive) return;

            var tcs = new UniTaskCompletionSource();
            void Handler() { AllPopupsClosed -= Handler; tcs.TrySetResult(); }
            AllPopupsClosed += Handler;

            using var reg = ct.Register(() =>
            {
                AllPopupsClosed -= Handler;
                tcs.TrySetCanceled(ct);
            });
            await tcs.Task;
        }

        // ── Query ──────────────────────────────────────────────────

        public IReadOnlyList<IPopupHandle> ActivePopups
            => _activeRecords.Select(r => (IPopupHandle)r.Handle).ToList().AsReadOnly();

        public IPopupHandle TopActivePopup
        {
            get
            {
                if (_activeRecords.Count == 0) return null;
                return _activeRecords[_activeRecords.Count - 1].Handle;
            }
        }

        public bool IsAnyPopupActive => _activeRecords.Count > 0;

        public bool IsAnyPopupLoading => _activeRecords.Any(r => r.State.IsLoading());

        // ── Events ─────────────────────────────────────────────────

        public event Action<IPopupHandle> PopupOpened;
        public event Action<IPopupHandle> PopupClosed;
        public event Action<IPopupHandle> PopupLoadingStarted;
        public event Action<IPopupHandle> PopupLoadingCompleted;
        public event Action AllPopupsClosed;

        // ── Disposal ───────────────────────────────────────────────

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

#if UNITY_EDITOR
            Diagnostics.PopupServiceDebugRegistry.Unregister(this);
#endif

            try
            {
                _shutdownCts.Cancel();
                _shutdownCts.Dispose();
            }
            catch { /* swallow */ }

            var snapshot = _activeRecords.ToArray();
            foreach (var record in snapshot)
            {
                FinishRecord(record, PopupCancelReason.ServiceDisposed);
            }
            _activeRecords.Clear();
            _recordByRequest.Clear();

            if (_popupRootIsAutocreated && _popupRoot != null)
            {
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(_popupRoot.gameObject);
                else
                    UnityEngine.Object.DestroyImmediate(_popupRoot.gameObject);
                _popupRoot = null;
            }

            PopupOpened = null;
            PopupClosed = null;
            PopupLoadingStarted = null;
            PopupLoadingCompleted = null;
            AllPopupsClosed = null;
        }

        // ── Internal: Show wiring ──────────────────────────────────

        private void ShowInternal(PopupRequest pr, PopupHandle handle, CancellationToken callerCt)
        {
            IPopupController controller;
            try
            {
                controller = (_config.ControllerFactory ?? ActivatorPopupControllerFactory.Instance)
                    .Create(pr.ControllerType);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Failed to construct {pr.ControllerType.Name}: {ex.Message}", ex);
            }

            if (pr.Payload != null && controller is IPopupControllerBindable bindable)
            {
                bindable.BindObject(pr.Payload);
            }

            var cts = callerCt.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(callerCt)
                : new CancellationTokenSource();

            var record = new PopupRecord(handle.Id, pr, controller, handle, cts, callerCt);

            // Wire RequestClose: routes back to engine close path.
            ((IPopupHandleInternal)handle).BindRequestClose(() => _closer.RequestClose(record));

            _activeRecords.Add(record);
            _recordByRequest[pr] = record;
            _queue.Enqueue(pr);

            record.TransitionTo(PopupState.Queued);

            // Register caller-CT cancellation last — record is now in _activeRecords so
            // FinishRecord can find and remove it if cancellation fires immediately.
            if (callerCt.CanBeCanceled)
            {
                callerCt.Register(() => _closer.RequestClose(record));
            }

            TickQueue();
        }

        // ── Internal: queue tick ───────────────────────────────────

        private void TickQueue()
        {
            if (_disposed)
                return;
            while (_promoter.TryDequeueNextPromotable(out var promoted))
            {
                if (!_recordByRequest.TryGetValue(promoted, out var record)) continue;
                if (record.State.IsTerminal()) continue;
                _loader.BeginAsync(record).Forget();
            }
        }

        // ── Internal: terminal cleanup ─────────────────────────────

        /// <summary>Terminal cleanup. Resolves handle, disposes asset/controller, removes from
        /// active list. Used by both cancellation paths and the normal Closed path. Idempotent.</summary>
        internal void FinishRecord(PopupRecord record, PopupCancelReason? cancelReason, Exception error = null)
        {
            if (IsAlreadyFinished(record)) return;

            SetTerminalState(record, cancelReason);
            ResolveHandle(record, cancelReason, error);

            // Cleanup order: backdrop → asset+view → controller → cts.
            DisposeBackdrop(record);
            DisposeAssetAndView(record);
            DisposeController(record);
            DisposeRecordCts(record);

            RemoveFromCollections(record);
            RaiseClosedEvents(record);

            // A finished popup may unblock a queued one.
            TickQueue();
        }

        private bool IsAlreadyFinished(PopupRecord record)
        {
            if (record.State != PopupState.Closed && record.State != PopupState.Cancelled)
                return false;
            return !_activeRecords.Contains(record);
        }

        private void SetTerminalState(PopupRecord record, PopupCancelReason? cancelReason)
        {
            if (cancelReason.HasValue && record.State != PopupState.Cancelled)
            {
                record.TransitionTo(PopupState.Cancelled);
            }
            else if (!cancelReason.HasValue && record.State != PopupState.Closed)
            {
                record.TransitionTo(PopupState.Closed);
            }
        }

        /// <summary>Resolve the caller-facing handle. For typed handles, <c>ResolveAsClosed</c>
        /// reads the controller's <c>ResultAsync</c> via <see cref="IPopupResultSource{T}"/>.</summary>
        private void ResolveHandle(PopupRecord record, PopupCancelReason? cancelReason, Exception error)
        {
            if (cancelReason.HasValue)
            {
                record.Handle.ResolveAsCancelled(cancelReason.Value, error, record.WasOpened);
            }
            else
            {
                record.Handle.ResolveAsClosed(record.Controller);
            }
        }

        private void DisposeBackdrop(PopupRecord record)
        {
            if (record.Backdrop == null) return;

            try { record.Backdrop.Clicked -= record.Handle.RequestClose; } catch { /* swallow */ }
            try
            {
                var bgo = record.Backdrop.GameObject;
                if (bgo != null)
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(bgo);
                    else UnityEngine.Object.DestroyImmediate(bgo);
                }
            }
            catch { /* swallow */ }
            record.Backdrop = null;
        }

        private void DisposeAssetAndView(PopupRecord record)
        {
            try
            {
                if (record.AssetHandle != null && !record.AssetHandle.IsDisposed)
                {
                    // Unparent so destroy doesn't propagate to siblings during teardown.
                    if (record.View?.Root != null)
                    {
                        record.View.Root.SetParent(null, worldPositionStays: false);
                    }
                    record.AssetHandle.Dispose();
                }
            }
            catch { /* swallow */ }
            record.AssetHandle = null;
            record.View = null;
        }

        private void DisposeController(PopupRecord record)
        {
            try
            {
                record.Controller?.Dispose();
            }
            catch { /* swallow */ }
        }

        private void DisposeRecordCts(PopupRecord record)
        {
            try
            {
                if (!record.Cts.IsCancellationRequested) record.Cts.Cancel();
                record.Cts.Dispose();
            }
            catch { /* swallow */ }
        }

        private void RemoveFromCollections(PopupRecord record)
        {
            _activeRecords.Remove(record);
            _recordByRequest.Remove(record.Request);
            _queue.Remove(record.Request);
        }

        private void RaiseClosedEvents(PopupRecord record)
        {
            PopupClosed?.Invoke(record.Handle);
            if (_activeRecords.Count == 0) AllPopupsClosed?.Invoke();
        }

        // ── Helpers ────────────────────────────────────────────────

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(PopupService));
        }

        private Transform ResolvePopupRoot(PopupServiceConfig config)
        {
            if (config.PopupRoot != null)
            {
                _popupRootIsAutocreated = false;
                return config.PopupRoot;
            }
            var go = new GameObject("[Popups]");
            if (Application.isPlaying)
            {
                UnityEngine.Object.DontDestroyOnLoad(go);
            }
            _popupRootIsAutocreated = true;
            return go.transform;
        }

#if UNITY_EDITOR
        // ── Editor diagnostics ────────────────────────────────────

        /// <summary>Build a snapshot of the engine's current state for the debug panel.
        /// Editor-only — excluded from build via <c>#if UNITY_EDITOR</c>.</summary>
        public IReadOnlyList<Diagnostics.PopupDebugInfo> GetDebugSnapshot()
        {
            var snapshot = new List<Diagnostics.PopupDebugInfo>(_activeRecords.Count);
            foreach (var r in _activeRecords)
            {
                snapshot.Add(new Diagnostics.PopupDebugInfo(
                    id: r.Id,
                    controllerType: r.Request.ControllerType,
                    state: r.State,
                    displayMode: r.Request.DisplayMode,
                    priority: r.Request.Priority,
                    sortingLayer: r.View?.Canvas != null ? r.View.Canvas.sortingLayerName : null,
                    sortingOrder: r.View?.Canvas != null ? r.View.Canvas.sortingOrder : 0,
                    hasContentBinder: r.Request.ContentBinder != null,
                    hasBackdrop: r.Backdrop != null,
                    handle: r.Handle,
                    viewGameObject: r.View?.GameObject,
                    backdropGameObject: r.Backdrop?.GameObject));
            }
            return snapshot;
        }
#endif
    }
}
