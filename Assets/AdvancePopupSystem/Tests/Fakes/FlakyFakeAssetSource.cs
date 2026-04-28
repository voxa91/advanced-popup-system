using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups.Tests.Fakes
{
    /// <summary>
    /// Fails the first <see cref="FailuresBeforeSuccess"/> calls, then behaves like a normal
    /// <see cref="FakeAssetSource"/>. Used to test the LoadPolicy retry pipeline.
    /// </summary>
    public sealed class FlakyFakeAssetSource : IPopupAssetSource
    {
        public int FailuresBeforeSuccess { get; }
        public int LoadCount { get; private set; }
        public int DisposeCount { get; private set; }

        public FlakyFakeAssetSource(int failuresBeforeSuccess)
        {
            FailuresBeforeSuccess = failuresBeforeSuccess;
        }

        public async UniTask<IPopupAssetHandle> LoadAndInstantiateAsync(Transform parent, CancellationToken ct)
        {
            LoadCount++;
            ct.ThrowIfCancellationRequested();

            if (LoadCount <= FailuresBeforeSuccess)
            {
                // Yield once to feel realistic for an async path.
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
                throw new InvalidOperationException(
                    $"FlakyFakeAssetSource: simulated failure on attempt {LoadCount}.");
            }

            var go = new GameObject("FlakyFakePopupView");
            go.AddComponent<Canvas>();
            go.AddComponent<FakeView>();
            go.transform.SetParent(parent, worldPositionStays: false);
            return new FlakyHandle(go, () => DisposeCount++);
        }

        private sealed class FlakyHandle : IPopupAssetHandle
        {
            private GameObject _instance;
            private readonly Action _onDispose;

            public GameObject Instance => _instance;
            public bool IsDisposed => _instance == null;

            public FlakyHandle(GameObject instance, Action onDispose)
            {
                _instance = instance;
                _onDispose = onDispose;
            }

            public void Dispose()
            {
                if (_instance == null) return;
                _onDispose?.Invoke();
                if (Application.isPlaying) UnityEngine.Object.Destroy(_instance);
                else UnityEngine.Object.DestroyImmediate(_instance);
                _instance = null;
            }
        }
    }
}
