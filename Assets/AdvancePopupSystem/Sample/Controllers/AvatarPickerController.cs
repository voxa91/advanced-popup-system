using System.Threading;
using Cysharp.Threading.Tasks;
using Popups.Unity;
using UnityEngine;

namespace Popups.Sample.Controllers
{
    public sealed class AvatarParams
    {
        public string Current { get; }
        public AvatarParams(string current) => Current = current;
    }

    public enum AvatarChoice { Knight, Wizard, Rogue }

    /// <summary>
    /// Modal child popup that returns a typed <see cref="AvatarChoice"/>. Used by the
    /// "Show Nested" scenario to demonstrate composition (parent awaits child's result;
    /// closing parent cancels child via linked CT).
    /// </summary>
    public sealed class AvatarPickerController : PopupControllerBase<AvatarParams, AvatarChoice>
    {
        public static GameObject SharedPrefab;
        // public IPopupAssetSource GetAssetSource() => PopupSource.FromPrefab(SharedPrefab);

        private readonly UniTaskCompletionSource<AvatarChoice> _result = new UniTaskCompletionSource<AvatarChoice>();
        public override UniTask<AvatarChoice> ResultAsync => _result.Task;

        private AvatarParams _params;
        private AvatarPickerView _view;
        private IPopupContext _ctx;

        public override void Bind(AvatarParams param) => _params = param;

        public override UniTask InitializeAsync(IPopupContext context, CancellationToken ct)
        {
            _ctx = context;
            _view = (AvatarPickerView)context.View;
            _view.Title.text = $"Pick an avatar (current: {_params.Current})";
            _view.KnightButton.onClick.AddListener(() => Pick(AvatarChoice.Knight));
            _view.WizardButton.onClick.AddListener(() => Pick(AvatarChoice.Wizard));
            _view.RogueButton.onClick.AddListener(() => Pick(AvatarChoice.Rogue));
            return UniTask.CompletedTask;
        }

        private void Pick(AvatarChoice c)
        {
            _result.TrySetResult(c);
            _ctx.Handle.RequestClose();
        }
    }
}
