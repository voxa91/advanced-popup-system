using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Popups.Tests.Fakes;
using Popups.Unity;
using UnityEngine;
using UnityEngine.TestTools;

namespace Popups.Tests
{
    public sealed class PopupLoadingIndicatorTests
    {
        // ── Helpers ────────────────────────────────────────────────

        /// <summary>Construct a programmatic indicator with short timing for fast tests.</summary>
        private static (GameObject go, PopupLoadingIndicator ind) BuildIndicator(
            float showAfter = 0.05f,
            float minVisible = 0.05f,
            float fadeIn = 0.0f,
            float fadeOut = 0.0f)
        {
            var go = new GameObject("LoadingIndicator");
            go.AddComponent<Canvas>();
            go.AddComponent<CanvasGroup>();
            var ind = go.AddComponent<PopupLoadingIndicator>();
            ind.ShowAfterSeconds = showAfter;
            ind.MinVisibleSeconds = minVisible;
            ind.FadeInDuration = fadeIn;
            ind.FadeOutDuration = fadeOut;
            ind.SpinnerRpm = 0f;   // disable rotation in tests
            return (go, ind);
        }

        // ── Bind / Unbind ──────────────────────────────────────────

        [Test]
        public void Bind_NullService_Throws()
        {
            var (go, ind) = BuildIndicator();
            try
            {
                Assert.Throws<ArgumentNullException>(() => ind.Bind(null));
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [UnityTest]
        public IEnumerator Bind_ThenLoadingEvent_IndicatorReacts() => UniTask.ToCoroutine(async () =>
        {
            var (go, ind) = BuildIndicator(showAfter: 0f, minVisible: 0f);
            try
            {
                var svc = new StubPopupService();
                ind.Bind(svc);

                Assert.AreEqual(0, ind.ActiveLoadCount);
                svc.RaiseLoadingStarted(new StubPopupHandle(1));
                Assert.AreEqual(1, ind.ActiveLoadCount);

                // Show is async (UniTask.Delay even with 0); yield once for the show flow to advance.
                await UniTask.Yield(); await UniTask.Yield();
                Assert.IsTrue(ind.IsVisible, "Indicator should be visible after debounced show.");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        });

        [UnityTest]
        public IEnumerator Unbind_NoLongerReactsToEvents() => UniTask.ToCoroutine(async () =>
        {
            var (go, ind) = BuildIndicator(showAfter: 0f, minVisible: 0f);
            try
            {
                var svc = new StubPopupService();
                ind.Bind(svc);
                ind.Unbind();

                svc.RaiseLoadingStarted(new StubPopupHandle(1));
                await UniTask.Yield(); await UniTask.Yield();

                Assert.AreEqual(0, ind.ActiveLoadCount, "Unbound indicator should ignore events.");
                Assert.IsFalse(ind.IsVisible);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        });

        // ── Debounce: quick load doesn't show ──────────────────────

        [UnityTest]
        public IEnumerator QuickLoad_BelowDebounce_DoesNotShow() => UniTask.ToCoroutine(async () =>
        {
            var (go, ind) = BuildIndicator(showAfter: 0.2f, minVisible: 0f);
            try
            {
                var svc = new StubPopupService();
                ind.Bind(svc);

                var h = new StubPopupHandle(1);
                svc.RaiseLoadingStarted(h);
                // Complete BEFORE the debounce elapses.
                await UniTask.Delay(TimeSpan.FromMilliseconds(50), DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update);
                svc.RaiseLoadingCompleted(h);

                // Wait past the debounce window to confirm it stays hidden.
                await UniTask.Delay(TimeSpan.FromMilliseconds(300), DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update);

                Assert.IsFalse(ind.IsVisible, "Quick load (below debounce) should not show indicator.");
                Assert.AreEqual(0, ind.ActiveLoadCount);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        });

        // ── Slow load shows ────────────────────────────────────────

        [UnityTest]
        public IEnumerator SlowLoad_PastDebounce_ShowsIndicator() => UniTask.ToCoroutine(async () =>
        {
            var (go, ind) = BuildIndicator(showAfter: 0.05f, minVisible: 0f);
            try
            {
                var svc = new StubPopupService();
                ind.Bind(svc);

                var h = new StubPopupHandle(1);
                svc.RaiseLoadingStarted(h);

                // Wait past the debounce.
                await UniTask.WaitUntil(() => ind.IsVisible).Timeout(TimeSpan.FromSeconds(1));

                Assert.IsTrue(ind.IsVisible);
                Assert.AreEqual(1, ind.ActiveLoadCount);

                svc.RaiseLoadingCompleted(h);
                await UniTask.WaitUntil(() => !ind.IsVisible).Timeout(TimeSpan.FromSeconds(1));
                Assert.IsFalse(ind.IsVisible);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        });

        // ── Ref-counting ───────────────────────────────────────────

        [UnityTest]
        public IEnumerator TwoConcurrentLoads_HidesAfterBothComplete() => UniTask.ToCoroutine(async () =>
        {
            var (go, ind) = BuildIndicator(showAfter: 0f, minVisible: 0f);
            try
            {
                var svc = new StubPopupService();
                ind.Bind(svc);

                var h1 = new StubPopupHandle(1);
                var h2 = new StubPopupHandle(2);

                svc.RaiseLoadingStarted(h1);
                svc.RaiseLoadingStarted(h2);
                Assert.AreEqual(2, ind.ActiveLoadCount);

                await UniTask.WaitUntil(() => ind.IsVisible).Timeout(TimeSpan.FromSeconds(1));

                svc.RaiseLoadingCompleted(h1);
                Assert.AreEqual(1, ind.ActiveLoadCount);
                Assert.IsTrue(ind.IsVisible, "Indicator should remain visible while one load is still in flight.");

                svc.RaiseLoadingCompleted(h2);
                Assert.AreEqual(0, ind.ActiveLoadCount);

                await UniTask.WaitUntil(() => !ind.IsVisible).Timeout(TimeSpan.FromSeconds(1));
                Assert.IsFalse(ind.IsVisible);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        });

        // ── Min-visible enforced ───────────────────────────────────

        [UnityTest]
        public IEnumerator MinVisible_HoldsIndicatorAfterEarlyCompletion() => UniTask.ToCoroutine(async () =>
        {
            var (go, ind) = BuildIndicator(showAfter: 0f, minVisible: 0.3f);
            try
            {
                var svc = new StubPopupService();
                ind.Bind(svc);

                var h = new StubPopupHandle(1);
                svc.RaiseLoadingStarted(h);
                await UniTask.WaitUntil(() => ind.IsVisible).Timeout(TimeSpan.FromSeconds(1));

                // Complete immediately. Indicator should hold for ~MinVisibleSeconds.
                svc.RaiseLoadingCompleted(h);
                await UniTask.Delay(TimeSpan.FromMilliseconds(100),
                    DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update);

                Assert.IsTrue(ind.IsVisible,
                    "Indicator should stay visible during the MinVisibleSeconds anti-flicker window.");

                await UniTask.WaitUntil(() => !ind.IsVisible).Timeout(TimeSpan.FromSeconds(1));
                Assert.IsFalse(ind.IsVisible);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        });

        // ── New load during pending hide cancels the hide ──────────

        [UnityTest]
        public IEnumerator NewLoad_DuringPendingHide_KeepsIndicatorVisible() => UniTask.ToCoroutine(async () =>
        {
            var (go, ind) = BuildIndicator(showAfter: 0f, minVisible: 0.5f);
            try
            {
                var svc = new StubPopupService();
                ind.Bind(svc);

                var h1 = new StubPopupHandle(1);
                svc.RaiseLoadingStarted(h1);
                await UniTask.WaitUntil(() => ind.IsVisible).Timeout(TimeSpan.FromSeconds(1));

                // h1 completes immediately; min-visible kicks in (500ms).
                svc.RaiseLoadingCompleted(h1);

                // During the wait, a new load starts. Should cancel the pending hide.
                await UniTask.Delay(TimeSpan.FromMilliseconds(50),
                    DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update);
                var h2 = new StubPopupHandle(2);
                svc.RaiseLoadingStarted(h2);
                Assert.AreEqual(1, ind.ActiveLoadCount);

                // Wait past the original min-visible deadline.
                await UniTask.Delay(TimeSpan.FromMilliseconds(600),
                    DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update);
                Assert.IsTrue(ind.IsVisible,
                    "Indicator should still be visible because h2 started.");

                svc.RaiseLoadingCompleted(h2);
                await UniTask.WaitUntil(() => !ind.IsVisible).Timeout(TimeSpan.FromSeconds(1));
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        });

        // ── ForceHide ──────────────────────────────────────────────

        [UnityTest]
        public IEnumerator ForceHide_ResetsState() => UniTask.ToCoroutine(async () =>
        {
            var (go, ind) = BuildIndicator(showAfter: 0f, minVisible: 0f);
            try
            {
                var svc = new StubPopupService();
                ind.Bind(svc);

                svc.RaiseLoadingStarted(new StubPopupHandle(1));
                svc.RaiseLoadingStarted(new StubPopupHandle(2));
                await UniTask.WaitUntil(() => ind.IsVisible).Timeout(TimeSpan.FromSeconds(1));

                ind.ForceHide();
                Assert.IsFalse(ind.IsVisible);
                Assert.AreEqual(0, ind.ActiveLoadCount);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        });

        // ── PopupLoadingCompleted on final failure is honored ──────

        [UnityTest]
        public IEnumerator IndicatorHidesAfter_LoadingCompletedFiresFromFinalFailure() => UniTask.ToCoroutine(async () =>
        {
            // Verifies that even if the engine reports failure (PopupLoadingCompleted
            // fires on success OR failure), the indicator's count drops and it hides.
            var (go, ind) = BuildIndicator(showAfter: 0f, minVisible: 0f);
            try
            {
                var svc = new StubPopupService();
                ind.Bind(svc);

                var h = new StubPopupHandle(1);
                svc.RaiseLoadingStarted(h);
                await UniTask.WaitUntil(() => ind.IsVisible).Timeout(TimeSpan.FromSeconds(1));

                // Simulate engine firing Completed on final failure.
                svc.RaiseLoadingCompleted(h);

                await UniTask.WaitUntil(() => !ind.IsVisible).Timeout(TimeSpan.FromSeconds(1));
                Assert.IsFalse(ind.IsVisible);
                Assert.AreEqual(0, ind.ActiveLoadCount);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        });
    }
}
