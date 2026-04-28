using System.Threading;
using Cysharp.Threading.Tasks;

namespace Popups
{
    /// <summary>
    /// No-op transition. Returned by the engine as fallback when a popup view has
    /// <see cref="IPopupView.Transition"/> == null. Singleton — allocation-free.
    /// </summary>
    public sealed class ImmediatePopupTransition : IPopupTransition
    {
        public static readonly ImmediatePopupTransition Instance = new ImmediatePopupTransition();

        private ImmediatePopupTransition() { }

        public UniTask PlayInAsync(CancellationToken ct) => UniTask.CompletedTask;
        public UniTask PlayOutAsync(CancellationToken ct) => UniTask.CompletedTask;
    }
}
