using System.Threading;
using Cysharp.Threading.Tasks;

namespace Popups
{
    /// <summary>
    /// Async fetch + apply of remote content to a freshly-instantiated view.
    /// Runs sequentially after asset load, before <see cref="IPopupController.InitializeAsync"/>,
    /// so the controller sees a fully-bound view.
    /// </summary>
    public interface IPopupContentBinder
    {
        UniTask BindAsync(IPopupView view, CancellationToken ct);
    }

    /// <summary>
    /// Type-safe variant — caller implements the typed version; the default interface
    /// method bridges from the engine's untyped call.
    /// </summary>
    public interface IPopupContentBinder<TView> : IPopupContentBinder
        where TView : class, IPopupView
    {
        UniTask BindAsync(TView view, CancellationToken ct);

        UniTask IPopupContentBinder.BindAsync(IPopupView view, CancellationToken ct)
            => BindAsync((TView)view, ct);
    }
}
