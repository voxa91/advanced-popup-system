using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Popups.Tests.Fakes
{
    /// <summary>
    /// Test content binder. Records call count, supports configurable delay, optional
    /// "fail first attempt" / "always fail" modes for retry tests.
    /// </summary>
    public sealed class FakeContentBinder : IPopupContentBinder
    {
        public int BindCount { get; private set; }

        /// <summary>Throws on the first call, succeeds afterward (for retry-success tests).</summary>
        public bool FailOnce { get; set; }

        /// <summary>Throws on every call (for exhausted-retries tests).</summary>
        public bool FailAlways { get; set; }

        public TimeSpan Delay { get; set; } = TimeSpan.Zero;

        /// <summary>Invoked on success (after the optional delay). Use to inspect/modify the view.</summary>
        public Action<IPopupView> OnBind { get; set; }

        public async UniTask BindAsync(IPopupView view, CancellationToken ct)
        {
            BindCount++;

            if (Delay > TimeSpan.Zero)
            {
                await UniTask.Delay(Delay, DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, ct);
            }

            if (FailAlways)
                throw new InvalidOperationException("FakeContentBinder.FailAlways");
            if (FailOnce && BindCount == 1)
                throw new InvalidOperationException("FakeContentBinder.FailOnce");

            OnBind?.Invoke(view);
        }
    }
}
