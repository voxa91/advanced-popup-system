using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups.Unity
{
    /// <summary>
    /// Source backed by a direct <see cref="GameObject"/> prefab reference.
    /// Cleanup destroys the instance via <see cref="UnityEngine.Object.Destroy(UnityEngine.Object)"/>;
    /// the prefab itself is not unloaded (it lives in the scene/asset that holds the reference).
    /// </summary>
    public sealed class PrefabRefAssetSource : IPopupAssetSource
    {
        private readonly GameObject _prefab;

        public PrefabRefAssetSource(GameObject prefab)
        {
            _prefab = prefab ?? throw new ArgumentNullException(nameof(prefab));
        }

        public UniTask<IPopupAssetHandle> LoadAndInstantiateAsync(Transform parent, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var instance = UnityEngine.Object.Instantiate(_prefab, parent, worldPositionStays: false);
            IPopupAssetHandle handle = new PrefabRefAssetHandle(instance);
            return UniTask.FromResult(handle);
        }

        private sealed class PrefabRefAssetHandle : IPopupAssetHandle
        {
            private GameObject _instance;
            public GameObject Instance => _instance;
            public bool IsDisposed => _instance == null;

            public PrefabRefAssetHandle(GameObject instance) => _instance = instance;

            public void Dispose()
            {
                if (_instance == null) return;
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(_instance);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(_instance);
                }
                _instance = null;
            }
        }
    }
}
