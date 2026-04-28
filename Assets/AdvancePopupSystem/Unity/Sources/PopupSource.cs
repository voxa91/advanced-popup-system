using UnityEngine;

namespace Popups.Unity
{
    /// <summary>
    /// Fluent factory for asset sources. Sources for Addressables live in
    /// <c>Popups.Addressables</c> so consumers without that package don't pay for the dependency.
    /// </summary>
    public static class PopupSource
    {
        public static IPopupAssetSource FromPrefab(GameObject prefab)
            => new PrefabRefAssetSource(prefab);

        public static IPopupAssetSource FromResources(string path)
            => new ResourcesAssetSource(path);
    }
}
