using System;

namespace Popups
{
    /// <summary>
    /// One entry in the <see cref="IPopupRegistry"/> — pairs an asset source (mandatory)
    /// with an optional content binder.
    /// </summary>
    public sealed class PopupRegistration
    {
        public IPopupAssetSource AssetSource { get; }
        public IPopupContentBinder ContentBinder { get; }

        public PopupRegistration(IPopupAssetSource assetSource, IPopupContentBinder contentBinder = null)
        {
            AssetSource = assetSource ?? throw new ArgumentNullException(nameof(assetSource));
            ContentBinder = contentBinder;
        }
    }
}
