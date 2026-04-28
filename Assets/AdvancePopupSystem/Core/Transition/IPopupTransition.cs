using System.Threading;
using Cysharp.Threading.Tasks;

namespace Popups
{
    /// <summary>
    /// In/out animation contract. Transitions are typically authored on the popup prefab
    /// as a <c>MonoBehaviour</c> implementing this interface; the view exposes its
    /// transition via <see cref="IPopupView.Transition"/>. Implementations must respect the
    /// <see cref="CancellationToken"/> and complete in bounded time
    /// (<see cref="LoadPolicy.TransitionSafetyTimeout"/> is the engine's safety net).
    /// </summary>
    public interface IPopupTransition
    {
        UniTask PlayInAsync(CancellationToken ct);
        UniTask PlayOutAsync(CancellationToken ct);
    }
}
