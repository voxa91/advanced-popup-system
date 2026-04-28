using System.Threading;
using Cysharp.Threading.Tasks;
using Popups.Unity;
using UnityEngine;

namespace Popups.Sample.Controllers
{
    /// <summary>
    /// The fallback popup for the "Show Failing With Fallback" demo scenario.
    /// Engine constructs this if the primary popup fails all retries.
    /// </summary>
    public sealed class FallbackPopupController : PopupControllerBase, IPopupAssetProvider
    {
        public static GameObject SharedPrefab;
        public IPopupAssetSource GetAssetSource() => PopupSource.FromPrefab(SharedPrefab);

        private FallbackPopupView _view;
        private IPopupContext _ctx;

        public override UniTask InitializeAsync(IPopupContext context, CancellationToken ct)
        {
            _ctx = context;
            _view = (FallbackPopupView)context.View;
            _view.CloseButton.onClick.AddListener(() => _ctx.Handle.RequestClose());
            return UniTask.CompletedTask;
        }
    }
}
