using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups.Tests.Fakes
{
    /// <summary>
    /// In-memory <see cref="IPopupAssetSource"/> for tests. Constructs a fresh
    /// <see cref="GameObject"/> with a configurable <see cref="IPopupView"/> component
    /// after an optional delay; tracks load and dispose counts for assertions; can be
    /// configured to throw to test failure paths.
    /// </summary>
    public sealed class FakeAssetSource : IPopupAssetSource
    {
        private readonly Func<GameObject> _viewFactory;
        private readonly TimeSpan _delay;
        private readonly Exception _failWith;

        public int LoadCount { get; private set; }
        public int DisposeCount { get; private set; }

        public FakeAssetSource(
            Func<GameObject> viewFactory = null,
            TimeSpan delay = default,
            Exception failWith = null)
        {
            _viewFactory = viewFactory ?? CreateDefaultView;
            _delay = delay;
            _failWith = failWith;
        }

        /// <summary>Convenience: source that always fails with the given exception.</summary>
        public static FakeAssetSource Failing(string message = "fake load failure")
            => new FakeAssetSource(failWith: new InvalidOperationException(message));

        /// <summary>Convenience: source that takes the given amount of time before succeeding.</summary>
        public static FakeAssetSource Slow(TimeSpan delay) => new FakeAssetSource(delay: delay);

        public async UniTask<IPopupAssetHandle> LoadAndInstantiateAsync(Transform parent, CancellationToken ct)
        {
            LoadCount++;
            ct.ThrowIfCancellationRequested();

            if (_delay > TimeSpan.Zero)
            {
                await UniTask.Delay(_delay, DelayType.Realtime, PlayerLoopTiming.Update, ct);
            }

            ct.ThrowIfCancellationRequested();

            if (_failWith != null) throw _failWith;

            var go = _viewFactory();
            go.transform.SetParent(parent, worldPositionStays: false);
            return new FakeAssetHandle(go, () => DisposeCount++);
        }

        private static GameObject CreateDefaultView()
        {
            var go = new GameObject("FakePopupView");
            go.AddComponent<Canvas>();
            go.AddComponent<FakeView>();
            return go;
        }

        private sealed class FakeAssetHandle : IPopupAssetHandle
        {
            private GameObject _instance;
            private readonly Action _onDispose;

            public GameObject Instance => _instance;
            public bool IsDisposed => _instance == null;

            public FakeAssetHandle(GameObject instance, Action onDispose)
            {
                _instance = instance;
                _onDispose = onDispose;
            }

            public void Dispose()
            {
                if (_instance == null) return;
                _onDispose?.Invoke();
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(_instance);
                else
                    UnityEngine.Object.DestroyImmediate(_instance);
                _instance = null;
            }
        }
    }
}
