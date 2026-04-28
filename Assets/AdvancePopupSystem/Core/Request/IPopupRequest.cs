namespace Popups
{
    /// <summary>
    /// Minimal queue contract — what the queue itself needs to order a request.
    /// Concrete <see cref="PopupRequest"/> implements this with a richer surface that the
    /// engine consumes; custom requests can implement just this for queue-only extensibility.
    /// </summary>
    public interface IPopupRequest
    {
        int Priority { get; }
        PopupDisplayMode DisplayMode { get; }
    }

    /// <summary>
    /// Marker variant constraining the typed <see cref="IPopupService.Show{TResult}"/> overload.
    /// </summary>
    public interface IPopupRequest<TResult> : IPopupRequest { }
}
