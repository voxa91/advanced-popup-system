using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups.Tests.Fakes
{
    /// <summary>
    /// Test transition that records call counts, captures CTs, and supports configurable
    /// duration plus a "hang forever" mode for testing the safety timeout.
    /// </summary>
    public sealed class ObservableTransition : MonoBehaviour, IPopupTransition
    {
        public TimeSpan InDuration { get; set; } = TimeSpan.FromMilliseconds(50);
        public TimeSpan OutDuration { get; set; } = TimeSpan.FromMilliseconds(50);

        /// <summary>If true, both PlayInAsync and PlayOutAsync await indefinitely until their
        /// CT cancels — used to verify <c>LoadPolicy.TransitionSafetyTimeout</c> behavior.</summary>
        public bool Hang { get; set; }

        public int PlayInCount { get; private set; }
        public int PlayOutCount { get; private set; }
        public bool InRunning { get; private set; }
        public bool OutRunning { get; private set; }
        public CancellationToken LastInCt { get; private set; }
        public CancellationToken LastOutCt { get; private set; }

        public async UniTask PlayInAsync(CancellationToken ct)
        {
            PlayInCount++;
            InRunning = true;
            LastInCt = ct;
            try
            {
                if (Hang) await HangUntilCancelled(ct);
                else await UniTask.Delay(InDuration, DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, ct);
            }
            finally
            {
                InRunning = false;
            }
        }

        public async UniTask PlayOutAsync(CancellationToken ct)
        {
            PlayOutCount++;
            OutRunning = true;
            LastOutCt = ct;
            try
            {
                if (Hang) await HangUntilCancelled(ct);
                else await UniTask.Delay(OutDuration, DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, ct);
            }
            finally
            {
                OutRunning = false;
            }
        }

        private static async UniTask HangUntilCancelled(CancellationToken ct)
        {
            // Yield until cancelled. UniTask.Yield(timing, ct) throws OCE on cancel,
            // matching the contract the engine's safety-timeout helper expects.
            while (true)
            {
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
        }
    }
}
