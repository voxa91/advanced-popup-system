using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups
{
    /// <summary>
    /// Runs the popup's in/out transition and (if present) the backdrop's transition in
    /// parallel via <c>UniTask.WhenAll</c>. Each is wrapped with the configured safety
    /// timeout — a hung transition force-advances rather than stalling the lifecycle.
    /// </summary>
    internal static class PopupTransitionOrchestrator
    {
        public static UniTask PlayAsync(PopupRecord record, bool isIn, CancellationToken outerCt)
        {
            var safetyTimeout = record.Request.LoadPolicy.TransitionSafetyTimeout;

            var popupTransition = record.View?.Transition ?? ImmediatePopupTransition.Instance;
            Func<CancellationToken, UniTask> popupPlay = isIn
                ? popupTransition.PlayInAsync
                : popupTransition.PlayOutAsync;

            var popupTask = PlayWithSafetyAsync(
                popupPlay, outerCt, safetyTimeout, popupTransition.GetType().Name);

            var backdropTransition = record.Backdrop?.Transition;
            if (backdropTransition == null) return popupTask;

            Func<CancellationToken, UniTask> backdropPlay = isIn
                ? backdropTransition.PlayInAsync
                : backdropTransition.PlayOutAsync;

            var backdropTask = PlayWithSafetyAsync(
                backdropPlay, outerCt, safetyTimeout, "Backdrop_" + backdropTransition.GetType().Name);

            return UniTask.WhenAll(popupTask, backdropTask);
        }

        private static async UniTask PlayWithSafetyAsync(
            Func<CancellationToken, UniTask> play,
            CancellationToken outerCt,
            TimeSpan safetyTimeout,
            string transitionName)
        {
            using var safetyCts = CancellationTokenSource.CreateLinkedTokenSource(outerCt);
            if (safetyTimeout > TimeSpan.Zero)
            {
                safetyCts.CancelAfter(safetyTimeout);
            }

            try
            {
                await play(safetyCts.Token);
            }
            catch (OperationCanceledException)
            {
                // Distinguish safety timeout (swallow + log) from external cancellation (rethrow).
                if (!outerCt.IsCancellationRequested && safetyCts.IsCancellationRequested)
                {
                    Debug.LogError(
                        $"Popup transition '{transitionName}' exceeded safety timeout " +
                        $"{safetyTimeout}. Force-advanced. Inspect the transition for a missing " +
                        $"completion or a runaway loop.");
                    return;
                }
                throw;
            }
        }
    }
}
