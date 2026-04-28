using System.Threading;
using Cysharp.Threading.Tasks;
using Popups.Unity;
using UnityEngine;

namespace Popups.Sample.Controllers
{
    /// <summary>
    /// Critical alert popup. Used with <c>OnTopHidePrevious</c> to demonstrate peer
    /// suspension — open during another popup, all other popups become inactive until
    /// this one closes.
    /// </summary>
    public sealed class CriticalAlertController : PopupControllerBase
    {
        public static GameObject SharedPrefab;
        // public IPopupAssetSource GetAssetSource() => PopupSource.FromPrefab(SharedPrefab);

        private CriticalAlertView _view;
        private IPopupContext _ctx;

        public override UniTask InitializeAsync(IPopupContext context, CancellationToken ct)
        {
            _ctx = context;
            _view = (CriticalAlertView)context.View;
            _view.AcknowledgeButton.onClick.AddListener(OnAcknowledge);
            return UniTask.CompletedTask;
        }

        public override void Dispose()
        {
            if (_view != null) _view.AcknowledgeButton.onClick.RemoveListener(OnAcknowledge);
        }

        private void OnAcknowledge() => _ctx.Handle.RequestClose();
    }
}
