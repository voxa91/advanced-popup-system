using System.Threading;

namespace Popups
{
    /// <summary>
    /// Default <see cref="IPopupContext"/> implementation. Engine constructs one per popup
    /// when the popup transitions to <see cref="PopupState.Loaded"/>.
    /// </summary>
    internal sealed class PopupContext : IPopupContext
    {
        public IPopupHandle Handle { get; }
        public IPopupView View { get; }
        public IPopupService Service { get; }
        public CancellationToken CancellationToken { get; }

        public PopupContext(IPopupHandle handle, IPopupView view, IPopupService service, CancellationToken ct)
        {
            Handle = handle;
            View = view;
            Service = service;
            CancellationToken = ct;
        }
    }
}
