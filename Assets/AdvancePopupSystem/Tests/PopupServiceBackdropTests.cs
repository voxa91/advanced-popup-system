using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Popups.Tests.Fakes;
using Popups.Unity;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Popups.Tests
{
    public sealed class PopupServiceBackdropTests
    {
        // ── Test fakes ─────────────────────────────────────────────

        internal sealed class NoOpController : IPopupController
        {
            public UniTask InitializeAsync(IPopupContext ctx, CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpeningAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnOpenedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosingAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask OnClosedAsync(CancellationToken ct) => UniTask.CompletedTask;
            public void Dispose() { }
        }

        /// <summary>Builds a popup view prefab with a Canvas at a known sort order, so we can
        /// assert the backdrop's order = view.order - 1.</summary>
        private static FakeAssetSource BuildSource(int viewSortOrder)
        {
            return new FakeAssetSource(viewFactory: () =>
            {
                var go = new GameObject("FakePopup");
                var canvas = go.AddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = viewSortOrder;
                go.AddComponent<FakeView>();
                return go;
            });
        }

        // ── No backdrop spec → no backdrop spawned ─────────────────

        [UnityTest]
        public IEnumerator NoBackdropSpec_NoBackdropSpawned() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FakeAssetSource(),
                // Backdrop = null
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            // No object named "PopupBackdrop_..." should exist.
            var anyBackdrop = GameObject.Find($"PopupBackdrop_{h.Id}_{nameof(NoOpController)}");
            Assert.IsNull(anyBackdrop, "Backdrop should not be created when request.Backdrop is null.");
        });

        // ── Backdrop is spawned and sort-ordered ───────────────────

        [UnityTest]
        public IEnumerator BackdropSpec_BackdropSpawnedWithCorrectSortOrder() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = BuildSource(viewSortOrder: 250),
                Backdrop = PopupBackdrop.Default,
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            var backdropGo = GameObject.Find($"PopupBackdrop_{h.Id}_{nameof(NoOpController)}");
            Assert.IsNotNull(backdropGo, "Backdrop GameObject should exist while popup is open.");

            var backdropCanvas = backdropGo.GetComponent<Canvas>();
            Assert.IsNotNull(backdropCanvas, "Backdrop should have a Canvas.");
            Assert.IsTrue(backdropCanvas.overrideSorting, "Backdrop Canvas must override sorting.");
            Assert.AreEqual(249, backdropCanvas.sortingOrder, "Backdrop sortingOrder = view.sortingOrder - 1.");
        });

        // ── Backdrop color & raycast settings come from spec ───────

        [UnityTest]
        public IEnumerator BackdropSpec_AppliesColorAndBlocksInput() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var spec = new PopupBackdropSpec
            {
                Color = new Color(1f, 0f, 0f, 0.4f),
                BlocksInput = true,
                CloseOnClick = false,
            };
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FakeAssetSource(),
                Backdrop = spec,
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            var backdropGo = GameObject.Find($"PopupBackdrop_{h.Id}_{nameof(NoOpController)}");
            Assert.IsNotNull(backdropGo);

            var image = backdropGo.GetComponent<Image>();
            Assert.IsNotNull(image, "Backdrop should have an Image.");
            Assert.AreEqual(spec.Color, image.color);
            Assert.IsTrue(image.raycastTarget, "BlocksInput=true → raycastTarget=true.");

            var raycaster = backdropGo.GetComponent<GraphicRaycaster>();
            Assert.IsNotNull(raycaster, "BlocksInput=true → GraphicRaycaster present.");

            // CloseOnClick=false → no Button component.
            var button = backdropGo.GetComponent<Button>();
            Assert.IsNull(button, "CloseOnClick=false → no Button.");
        });

        // ── Click-to-close routes to handle.RequestClose ───────────

        [UnityTest]
        public IEnumerator BackdropClick_TriggersRequestClose() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FakeAssetSource(),
                Backdrop = PopupBackdrop.Default,   // CloseOnClick=true, BlocksInput=true
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            var backdropGo = GameObject.Find($"PopupBackdrop_{h.Id}_{nameof(NoOpController)}");
            var button = backdropGo.GetComponent<Button>();
            Assert.IsNotNull(button, "Default backdrop spec (CloseOnClick=true) should have a Button.");

            // Programmatic click — bypass the EventSystem to avoid scene setup.
            button.onClick.Invoke();

            await h.Completion.Timeout(TimeSpan.FromSeconds(2));
            Assert.AreEqual(PopupState.Closed, h.State);
        });

        // ── Hard backdrop (CloseOnClick=false) does NOT close on click ──

        [UnityTest]
        public IEnumerator HardBackdrop_NoCloseOnClick_NoButtonComponent() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FakeAssetSource(),
                Backdrop = PopupBackdrop.Hard,   // CloseOnClick=false
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            var backdropGo = GameObject.Find($"PopupBackdrop_{h.Id}_{nameof(NoOpController)}");
            Assert.IsNull(backdropGo.GetComponent<Button>(),
                "Hard backdrop (CloseOnClick=false) must not have a Button.");

            h.RequestClose();   // close manually
            await h.Completion.Timeout(TimeSpan.FromSeconds(2));
        });

        // ── Backdrop transition plays in parallel with popup transition ──

        [UnityTest]
        public IEnumerator BackdropTransition_PlaysInParallelWithPopup() => UniTask.ToCoroutine(async () =>
        {
            ObservableTransition popupTrans = null;
            var source = new FakeAssetSource(viewFactory: () =>
            {
                var go = new GameObject("FakePopup");
                go.AddComponent<Canvas>();
                popupTrans = go.AddComponent<ObservableTransition>();
                popupTrans.InDuration = TimeSpan.FromMilliseconds(150);
                popupTrans.OutDuration = TimeSpan.FromMilliseconds(150);
                go.AddComponent<FakeView>();
                return go;
            });

            using var svc = new PopupService();
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = source,
                Backdrop = PopupBackdrop.Default,
            };
            var h = svc.Show(req);

            // While popup's in-transition is running, backdrop's CanvasGroup should be tweening too.
            await UniTask.WaitUntil(() => popupTrans != null && popupTrans.InRunning)
                .Timeout(TimeSpan.FromSeconds(2));

            var backdropGo = GameObject.Find($"PopupBackdrop_{h.Id}_{nameof(NoOpController)}");
            Assert.IsNotNull(backdropGo);
            var cg = backdropGo.GetComponent<CanvasGroup>();
            Assert.IsNotNull(cg);
            // CanvasGroup alpha starts at 0 and is being tweened up; should be < 1 mid-transition.
            Assert.Less(cg.alpha, 1f, "Backdrop should be mid-fade-in while popup is still Opening.");

            // Wait for both to settle.
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));
            Assert.AreEqual(1f, cg.alpha, 0.01f, "Backdrop should reach alpha 1 once popup is Open.");

            h.RequestClose();
            await h.Completion.Timeout(TimeSpan.FromSeconds(2));
        });

        // ── Backdrop GameObject destroyed on close ─────────────────

        [UnityTest]
        public IEnumerator BackdropDestroyedOnClose() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FakeAssetSource(),
                Backdrop = PopupBackdrop.Default,
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            var backdropName = $"PopupBackdrop_{h.Id}_{nameof(NoOpController)}";
            Assert.IsNotNull(GameObject.Find(backdropName), "Backdrop should exist while popup is open.");

            h.RequestClose();
            await h.Completion.Timeout(TimeSpan.FromSeconds(2));
            // Wait one frame to let Object.Destroy take effect.
            await UniTask.Yield();
            await UniTask.Yield();

            Assert.IsNull(GameObject.Find(backdropName), "Backdrop should be destroyed after popup closes.");
        });

        // ── No factory configured → throws at Show time ────────────

        [UnityTest]
        public IEnumerator NoBackdropFactory_RequestWithBackdrop_ThrowsLoadFailed() => UniTask.ToCoroutine(async () =>
        {
            // Save and clear the auto-registered default factory for this test.
            var savedDefault = PopupServiceConfig.DefaultBackdropFactory;
            PopupServiceConfig.DefaultBackdropFactory = null;

            try
            {
                using var svc = new PopupService(new PopupServiceConfig
                {
                    BackdropFactory = null,
                });
                var req = new PopupRequest
                {
                    ControllerType = typeof(NoOpController),
                    AssetSource = new FakeAssetSource(),
                    Backdrop = PopupBackdrop.Default,
                };
                var h = svc.Show(req);
                var result = await h.Completion.Timeout(TimeSpan.FromSeconds(2));

                Assert.AreEqual(PopupCancelReason.LoadFailed, result.CancelReason);
                Assert.IsNotNull(result.Error);
                StringAssert.Contains("BackdropFactory", result.Error.Message);
            }
            finally
            {
                PopupServiceConfig.DefaultBackdropFactory = savedDefault;
            }
        });

        // ── Per-config factory takes precedence over static default ──

        [UnityTest]
        public IEnumerator PerConfigBackdropFactory_TakesPrecedenceOverStaticDefault() => UniTask.ToCoroutine(async () =>
        {
            int customCalls = 0;
            var customFactory = new RecordingBackdropFactory(() => customCalls++);

            using var svc = new PopupService(new PopupServiceConfig
            {
                BackdropFactory = customFactory,
            });
            var req = new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FakeAssetSource(),
                Backdrop = PopupBackdrop.Default,
            };
            var h = svc.Show(req);
            await UniTask.WaitUntil(() => h.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            Assert.AreEqual(1, customCalls);

            h.RequestClose();
            await h.Completion.Timeout(TimeSpan.FromSeconds(2));
        });

        /// <summary>Records calls and delegates to the default factory.</summary>
        private sealed class RecordingBackdropFactory : IPopupBackdropFactory
        {
            private readonly Action _onCreate;
            private readonly DefaultPopupBackdropFactory _delegate = new DefaultPopupBackdropFactory();

            public RecordingBackdropFactory(Action onCreate) => _onCreate = onCreate;

            public IPopupBackdropView Create(Transform parent, IPopupBackdropSpec spec, string name)
            {
                _onCreate();
                return _delegate.Create(parent, spec, name);
            }
        }
    }
}
