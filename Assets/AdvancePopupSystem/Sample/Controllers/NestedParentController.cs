using System.Threading;
using Cysharp.Threading.Tasks;
using Popups.Unity;
using UnityEngine;

namespace Popups.Sample.Controllers
{
    /// <summary>
    /// Demonstrates the pure-composition nested-popup pattern. Parent shows, user clicks
    /// "Pick Avatar" — the parent controller calls <c>_ctx.Service.Show</c> on an
    /// <see cref="AvatarPickerController"/> with the parent's <c>_ctx.CancellationToken</c>,
    /// awaits the typed result. Closing the parent mid-selection cancels the child via the
    /// linked CT.
    /// </summary>
    public sealed class NestedParentController : PopupControllerBase, IPopupAssetProvider
    {
        public static GameObject SharedPrefab;
        public IPopupAssetSource GetAssetSource() => PopupSource.FromPrefab(SharedPrefab);

        private NestedParentView _view;
        private IPopupContext _ctx;
        private string _currentAvatar = "Knight";

        public override UniTask InitializeAsync(IPopupContext context, CancellationToken ct)
        {
            _ctx = context;
            _view = (NestedParentView)context.View;
            RefreshLabel();
            _view.PickButton.onClick.AddListener(() => OnPickClicked().Forget());
            _view.CloseButton.onClick.AddListener(() => _ctx.Handle.RequestClose());
            return UniTask.CompletedTask;
        }

        private async UniTaskVoid OnPickClicked()
        {
            var childReq = PopupRequest
                .For<AvatarPickerController, AvatarParams, AvatarChoice>(new AvatarParams(_currentAvatar))
                .OnTopShowPrevious()
                .AsModal()
                .Build();

            // Pass _ctx.CancellationToken so the child cascade-cancels if parent closes.
            var handle = _ctx.Service.Show(childReq, _ctx.CancellationToken);
            var result = await handle.Completion;

            if (result.WasOpened && result.HasValue)
            {
                _currentAvatar = result.Value.ToString();
                RefreshLabel();
            }
        }

        private void RefreshLabel() => _view.Body.text = $"Current avatar: <b>{_currentAvatar}</b>";
    }
}
