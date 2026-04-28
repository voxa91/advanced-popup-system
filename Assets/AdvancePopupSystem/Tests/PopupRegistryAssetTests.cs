using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Popups.Tests.Fakes;
using Popups.Unity;
using UnityEngine;
using UnityEngine.TestTools;

namespace Popups.Tests
{
    public sealed class PopupRegistryAssetTests
    {
        // ── Test fakes ─────────────────────────────────────────────

        internal sealed class RegisteredController : IPopupController
        {
            public UniTask InitializeAsync(IPopupContext ctx, CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public void Dispose() { }
        }

        internal sealed class UnregisteredController : IPopupController
        {
            public UniTask InitializeAsync(IPopupContext ctx, CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public void Dispose() { }
        }

        private static GameObject MakeTestPrefab()
        {
            var go = new GameObject("RegistryTestPrefab");
            go.AddComponent<Canvas>();
            go.AddComponent<FakeView>();
            go.SetActive(false);   // typical prefab-on-disk state
            return go;
        }

        // ── Registry resolves prefab entries ───────────────────────

        [Test]
        public void TryGet_RegisteredPrefab_ReturnsRegistration()
        {
            var registry = ScriptableObject.CreateInstance<PopupRegistryAsset>();
            var prefab = MakeTestPrefab();
            try
            {
                registry.AddPrefabEntry_ForTests<RegisteredController>(prefab);

                Assert.IsTrue(registry.TryGet(typeof(RegisteredController), out var reg));
                Assert.IsNotNull(reg);
                Assert.IsNotNull(reg.AssetSource);
                Assert.IsInstanceOf<PrefabRefAssetSource>(reg.AssetSource);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(prefab);
                UnityEngine.Object.DestroyImmediate(registry);
            }
        }

        [Test]
        public void TryGet_UnregisteredType_ReturnsFalse()
        {
            var registry = ScriptableObject.CreateInstance<PopupRegistryAsset>();
            try
            {
                Assert.IsFalse(registry.TryGet(typeof(UnregisteredController), out var reg));
                Assert.IsNull(reg);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(registry);
            }
        }

        // ── Read-only registration methods throw at runtime ────────

        [Test]
        public void Register_AtRuntime_Throws()
        {
            var registry = ScriptableObject.CreateInstance<PopupRegistryAsset>();
            try
            {
                Assert.Throws<InvalidOperationException>(
                    () => registry.Register<RegisteredController>(new FakeAssetSource()));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(registry);
            }
        }

        // ── Registry ignores empty / null entries ──────────────────

        [Test]
        public void TryGet_NullPrefab_DoesNotCrash()
        {
            var registry = ScriptableObject.CreateInstance<PopupRegistryAsset>();
            try
            {
                registry.AddPrefabEntry_ForTests<RegisteredController>(null);
                Assert.IsFalse(registry.TryGet(typeof(RegisteredController), out _),
                    "Null prefab entry should be skipped during cache build.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(registry);
            }
        }

        [Test]
        public void TryGet_EmptyResourcesPath_DoesNotCrash()
        {
            var registry = ScriptableObject.CreateInstance<PopupRegistryAsset>();
            try
            {
                registry.AddResourceEntry_ForTests<RegisteredController>("");
                Assert.IsFalse(registry.TryGet(typeof(RegisteredController), out _));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(registry);
            }
        }
    }
}
