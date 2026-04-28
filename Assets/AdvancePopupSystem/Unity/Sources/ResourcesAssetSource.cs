using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups.Unity
{
    /// <summary>
    /// Source backed by <see cref="UnityEngine.Resources"/>. Loads the prefab on first use
    /// and caches it for subsequent shows. Cleanup destroys the instance only — the cached
    /// prefab stays in the Resources cache for the app's lifetime.
    /// </summary>
    public sealed class ResourcesAssetSource : IPopupAssetSource
    {
        private readonly string _path;
        private GameObject _cachedPrefab;

        public ResourcesAssetSource(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("Path must be non-empty.", nameof(path));
            }

            _path = path;
        }

        public UniTask<IPopupAssetHandle> LoadAndInstantiateAsync(Transform parent, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            if (_cachedPrefab == null)
            {
                _cachedPrefab = Resources.Load<GameObject>(_path);
                if (_cachedPrefab == null)
                {
                    throw new InvalidOperationException(
                        $"Resources prefab not found at path '{_path}'. Ensure the prefab is in a Resources/ folder.");
                }
            }

            var instance = UnityEngine.Object.Instantiate(_cachedPrefab, parent, worldPositionStays: false);
            IPopupAssetHandle handle = new ResourcesAssetHandle(instance);
            return UniTask.FromResult(handle);
        }

        private sealed class ResourcesAssetHandle : IPopupAssetHandle
        {
            private GameObject _instance;
            public GameObject Instance => _instance;
            public bool IsDisposed => _instance == null;

            public ResourcesAssetHandle(GameObject instance) => _instance = instance;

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
