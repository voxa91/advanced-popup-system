using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups
{
    /// <summary>
    /// Strategy for loading and instantiating a popup view.
    /// Source owns instantiation AND destruction — engine just calls
    /// <see cref="LoadAndInstantiateAsync"/> and disposes the returned handle.
    /// </summary>
    public interface IPopupAssetSource
    {
        /// <summary>Load the asset and instantiate it under <paramref name="parent"/>.
        /// Source-specific cleanup (Addressables release, Object.Destroy, etc.) is encapsulated
        /// in the returned handle's <see cref="System.IDisposable.Dispose"/>.</summary>
        UniTask<IPopupAssetHandle> LoadAndInstantiateAsync(Transform parent, CancellationToken ct);
    }
}
