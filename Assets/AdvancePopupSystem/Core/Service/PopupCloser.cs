using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups
{
    /// <summary>
    /// Owns the close phases of the popup lifecycle: pre-Open cancellation routing and
    /// post-Open Closing → Closed pipeline (controller hooks + out-transition with safety
    /// timeout). Mirrors <see cref="PopupLoader"/> on the close side.
    /// </summary>
    internal sealed class PopupCloser
    {
        private readonly PopupService _service;

        public PopupCloser(PopupService service)
        {
            _service = service;
        }

        /// <summary>Engine-side close entry point. Branches on whether the popup ever Opened.</summary>
        public void RequestClose(PopupRecord record)
        {
            if (record.State.IsTerminal()) return;
            if (record.State == PopupState.Closing) return;   // closing already in flight

            if (record.State.IsBeforeOpen())
            {
                try
                {
                    record.Cts.Cancel();
                }
                catch
                {
                     /* swallow */
                }
                _service.FinishRecord(record, PopupCancelReason.CancelledByToken);
                return;
            }

            BeginClosingAsync(record).Forget();
        }

        private async UniTaskVoid BeginClosingAsync(PopupRecord record)
        {
            try
            {
                record.TransitionTo(PopupState.Closing);

                try
                {
                    record.Cts.Cancel();
                }
                catch
                {
                     /* swallow */
                }

                try
                {
                    await record.Controller.OnClosingAsync(record.Cts.Token);
                }
                catch (OperationCanceledException)
                {
                     /* expected from cancelled ct */
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }

                // Out-transition uses the service's shutdown CT — record.Cts is already cancelled,
                // so out-transitions only abort if the whole service is disposing.
                if (record.View != null && !_service.IsDisposed)
                {
                    try
                    {
                        await PopupTransitionOrchestrator.PlayAsync(record, isIn: false, _service.ShutdownToken);
                    }
                    catch (OperationCanceledException)
                    {
                        /* service disposing — proceed */
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                    }
                }

                if (record.State.IsTerminal()) return;
                record.TransitionTo(PopupState.Closed);

                try
                {
                    await record.Controller.OnClosedAsync(record.Cts.Token);
                }
                catch (OperationCanceledException)
                {
                     /* expected */
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }

                _service.FinishRecord(record, cancelReason: null);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                _service.FinishRecord(record, PopupCancelReason.LoadFailed, ex);
            }
        }
    }
}
