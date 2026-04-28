using System.Threading;
using Cysharp.Threading.Tasks;
using Popups.Unity;
using UnityEngine;

namespace Popups.Sample.Controllers
{
    public sealed class SimplePopupParams
    {
        public string Label { get; }
        public SimplePopupParams(string label) => Label = label;
    }

    /// <summary>
    /// Simple, single-button popup used by the "Spam Mixed Priority" scenario to demonstrate
    /// queue ordering. Reused for any non-modal informational popup.
    /// </summary>
    public sealed class SimplePopupController : PopupControllerBase<SimplePopupParams>, IPopupAssetProvider
    {
        public static GameObject SharedPrefab;
        public IPopupAssetSource GetAssetSource() => PopupSource.FromPrefab(SharedPrefab);

        private SimplePopupParams _params;
        private SimplePopupView _view;
        private IPopupContext _ctx;

        public override void Bind(SimplePopupParams param) => _params = param;

        public override UniTask InitializeAsync(IPopupContext context, CancellationToken ct)
        {
            _ctx = context;
            _view = (SimplePopupView)context.View;
            _view.Label.text = _params.Label;
            _view.CloseButton.onClick.AddListener(OnClose);
            return UniTask.CompletedTask;
        }

        public override void Dispose()
        {
            if (_view != null) _view.CloseButton.onClick.RemoveListener(OnClose);
        }

        private void OnClose() => _ctx.Handle.RequestClose();
    }
}
