using System;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Popups
{
    /// <summary>
    /// Runs multiple <see cref="IPopupContentBinder"/>s in parallel via
    /// <see cref="UniTask.WhenAll(UniTask[])"/>. Parallel is the default;
    /// callers needing sequential order write a custom wrapper.
    /// </summary>
    public sealed class CompositeContentBinder : IPopupContentBinder
    {
        private readonly IPopupContentBinder[] _children;

        public CompositeContentBinder(params IPopupContentBinder[] children)
        {
            _children = children ?? throw new ArgumentNullException(nameof(children));
        }

        public UniTask BindAsync(IPopupView view, CancellationToken ct)
            => UniTask.WhenAll(_children.Select(b => b.BindAsync(view, ct)));
    }
}
