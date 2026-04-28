using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Popups.Addressables
{
    /// <summary>
    /// Source backed by Addressables. Uses <c>Addressables.InstantiateAsync</c> for
    /// reference-counted instantiation; cleanup via <c>Addressables.ReleaseInstance</c>.
    /// Supports loading by string key or <see cref="AssetReferenceGameObject"/>.
    /// </summary>
    public sealed class AddressablesAssetSource : IPopupAssetSource
    {
        private readonly string _key;
        private readonly AssetReferenceGameObject _reference;

        public AddressablesAssetSource(string key)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("Addressable key must be non-empty.", nameof(key));
            _key = key;
        }

        public AddressablesAssetSource(AssetReferenceGameObject reference)
        {
            _reference = reference ?? throw new ArgumentNullException(nameof(reference));
        }

        public async UniTask<IPopupAssetHandle> LoadAndInstantiateAsync(Transform parent, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            AsyncOperationHandle<GameObject> op = _reference != null
                ? _reference.InstantiateAsync(parent, instantiateInWorldSpace: false)
                : UnityEngine.AddressableAssets.Addressables.InstantiateAsync(_key, parent, instantiateInWorldSpace: false);

            // Manual await loop avoids requiring Cysharp.Threading.Tasks.Addressables package.
            // Switch to op.ToUniTask(cancellationToken: ct) if that package is added.
            while (!op.IsDone)
            {
                if (ct.IsCancellationRequested)
                {
                    if (op.IsValid()) UnityEngine.AddressableAssets.Addressables.Release(op);
                    ct.ThrowIfCancellationRequested();
                }
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            if (op.Status != AsyncOperationStatus.Succeeded || op.Result == null)
            {
                var ex = op.OperationException ?? new InvalidOperationException(
                    $"Addressables load failed for '{(object)_reference ?? _key}'.");
                if (op.IsValid()) UnityEngine.AddressableAssets.Addressables.Release(op);
                throw ex;
            }

            return new AddressablesAssetHandle(op.Result);
        }

        private sealed class AddressablesAssetHandle : IPopupAssetHandle
        {
            private GameObject _instance;
            public GameObject Instance => _instance;
            public bool IsDisposed => _instance == null;

            public AddressablesAssetHandle(GameObject instance) => _instance = instance;

            public void Dispose()
            {
                if (_instance == null) return;
                UnityEngine.AddressableAssets.Addressables.ReleaseInstance(_instance);
                _instance = null;
            }
        }
    }

    /// <summary>Fluent factory for the Addressables source family. Lives in
    /// <c>Popups.Addressables</c> so consumers without the package don't see it.</summary>
    public static class PopupSourceAddressables
    {
        public static IPopupAssetSource FromAddressableKey(string key)
            => new AddressablesAssetSource(key);

        public static IPopupAssetSource FromAddressableRef(AssetReferenceGameObject reference)
            => new AddressablesAssetSource(reference);
    }
}
