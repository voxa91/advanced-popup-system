namespace Popups
{
    /// <summary>
    /// Internal type-erased bind contract. Implemented automatically via default interface method
    /// on <see cref="IPopupController{TParam}"/>.
    /// Engine calls <c>BindObject</c>; implementation casts to the typed <c>TParam</c>.
    /// </summary>
    public interface IPopupControllerBindable
    {
        void BindObject(object payload);
    }
}
