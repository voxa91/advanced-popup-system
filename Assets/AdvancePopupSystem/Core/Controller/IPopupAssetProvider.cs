namespace Popups
{
    /// <summary>
    /// Optional interface a controller can implement to declare its own asset source.
    /// Resolution chain: per-request override → IPopupAssetProvider → registry → throw.
    /// </summary>
    public interface IPopupAssetProvider
    {
        /// <summary>Return the source the engine should use to load this controller's view prefab.
        /// Called once per show, after the controller is instantiated.</summary>
        IPopupAssetSource GetAssetSource();
    }
}
