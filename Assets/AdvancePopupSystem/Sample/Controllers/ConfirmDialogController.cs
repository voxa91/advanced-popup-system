using System.Threading;
using Cysharp.Threading.Tasks;
using Popups.Unity;
using UnityEngine;

namespace Popups.Sample.Controllers
{
    public sealed class ConfirmDialogParams
    {
        public string Title { get; }
        public string Body { get; }
        public string YesText { get; }
        public string NoText { get; }
        public ConfirmDialogParams(string title, string body, string yes = "Yes", string no = "No")
        {
            Title = title; Body = body; YesText = yes; NoText = no;
        }
    }

    public enum ConfirmResult { No, Yes }

    /// <summary>
    /// Modal confirm dialog. Demonstrates: typed payload (Bind), typed result (ResultAsync),
    /// modal backdrop with click-to-close, OK/Cancel buttons.
    /// </summary>
    public sealed class ConfirmDialogController : PopupControllerBase<ConfirmDialogParams, ConfirmResult>
    {
        public static GameObject SharedPrefab;   // wired by Bootstrap once per session

        private readonly UniTaskCompletionSource<ConfirmResult> _result = new UniTaskCompletionSource<ConfirmResult>();
        public override UniTask<ConfirmResult> ResultAsync => _result.Task;

        private ConfirmDialogParams _params;
        private ConfirmDialogView _view;
        private IPopupContext _ctx;

        public override void Bind(ConfirmDialogParams param) => _params = param;

        public override UniTask InitializeAsync(IPopupContext context, CancellationToken ct)
        {
            _ctx = context;
            _view = (ConfirmDialogView)context.View;
            _view.Title.text = _params.Title;
            _view.Body.text = _params.Body;
            _view.YesLabel.text = _params.YesText;
            _view.NoLabel.text = _params.NoText;
            _view.YesButton.onClick.AddListener(OnYes);
            _view.NoButton.onClick.AddListener(OnNo);
            return UniTask.CompletedTask;
        }

        public override void Dispose()
        {
            if (_view != null)
            {
                _view.YesButton.onClick.RemoveListener(OnYes);
                _view.NoButton.onClick.RemoveListener(OnNo);
            }
        }

        private void OnYes() { _result.TrySetResult(ConfirmResult.Yes); _ctx.Handle.RequestClose(); }
        private void OnNo()  { _result.TrySetResult(ConfirmResult.No);  _ctx.Handle.RequestClose(); }
    }
}
