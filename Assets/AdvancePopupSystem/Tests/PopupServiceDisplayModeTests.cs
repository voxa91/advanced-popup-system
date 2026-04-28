using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Popups.Tests.Fakes;
using UnityEngine;
using UnityEngine.TestTools;

namespace Popups.Tests
{
    /// <summary>
    /// Tests for display-mode promotion semantics.
    /// </summary>
    public sealed class PopupServiceDisplayModeTests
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

        private static PopupRequest MakeRequest(
            PopupDisplayMode mode = PopupDisplayMode.Regular,
            int priority = 0,
            IPopupBackdropSpec backdrop = null)
        {
            return new PopupRequest
            {
                ControllerType = typeof(NoOpController),
                AssetSource = new FakeAssetSource(),
                DisplayMode = mode,
                Priority = priority,
                Backdrop = backdrop,
            };
        }

        // ── Regular serializes ─────────────────────────────────────

        [UnityTest]
        public IEnumerator TwoRegular_SecondWaitsForFirstToClose() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var hA = svc.Show(MakeRequest());
            var hB = svc.Show(MakeRequest());

            await UniTask.WaitUntil(() => hA.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));
            Assert.AreEqual(PopupState.Queued, hB.State,
                "Second Regular must stay Queued while the first is still active.");

            hA.RequestClose();
            await hA.Completion.Timeout(TimeSpan.FromSeconds(2));

            await UniTask.WaitUntil(() => hB.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));
            Assert.AreEqual(PopupState.Open, hB.State, "Second Regular promotes once first closes.");
        });

        // ── OnTopShowPrevious opens immediately, peers stay visible ──

        [UnityTest]
        public IEnumerator OnTopShowPrevious_OpensWhileRegularStillOpen() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var hA = svc.Show(MakeRequest(PopupDisplayMode.Regular));
            await UniTask.WaitUntil(() => hA.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            var hB = svc.Show(MakeRequest(PopupDisplayMode.OnTopShowPrevious));
            await UniTask.WaitUntil(() => hB.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            Assert.AreEqual(PopupState.Open, hA.State, "Regular peer should still be Open.");
            Assert.AreEqual(PopupState.Open, hB.State, "OnTopShowPrevious opens immediately.");
        });

        [UnityTest]
        public IEnumerator OnTopShowPrevious_PeerViewStaysActive() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var hA = svc.Show(MakeRequest(PopupDisplayMode.Regular));
            await UniTask.WaitUntil(() => hA.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            // Find peer's view GameObject (via the popup root's children).
            var popupRoot = GameObject.Find("[Popups]");
            Assert.IsNotNull(popupRoot);
            var peerCount = popupRoot.transform.childCount;

            var hB = svc.Show(MakeRequest(PopupDisplayMode.OnTopShowPrevious));
            await UniTask.WaitUntil(() => hB.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            // Peer's GameObject should still be active.
            for (int i = 0; i < peerCount; i++)
            {
                var child = popupRoot.transform.GetChild(i);
                Assert.IsTrue(child.gameObject.activeSelf,
                    $"Peer GameObject '{child.name}' should remain active under OnTopShowPrevious.");
            }
        });

        // ── OnTopHidePrevious closes prior popups ──────────────────

        [UnityTest]
        public IEnumerator OnTopHidePrevious_ClosesActivePeer() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var hA = svc.Show(MakeRequest(PopupDisplayMode.Regular));
            await UniTask.WaitUntil(() => hA.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            var hB = svc.Show(MakeRequest(PopupDisplayMode.OnTopHidePrevious));

            await hA.Completion.Timeout(TimeSpan.FromSeconds(2));
            await UniTask.WaitUntil(() => hB.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            Assert.IsTrue(hA.State == PopupState.Closed || hA.State == PopupState.Cancelled,
                "Peer must be closed (or cancelled) when an OnTopHidePrevious popup opens.");
            Assert.AreEqual(PopupState.Open, hB.State);
            Assert.AreEqual(1, svc.ActivePopups.Count, "Only the OnTopHidePrevious popup should remain.");
        });

        [UnityTest]
        public IEnumerator OnTopHidePrevious_LeavesQueuedPeersIntact() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var hA = svc.Show(MakeRequest(PopupDisplayMode.Regular));
            // hQueued is queued behind hA (Regular blocks Regular).
            var hQueued = svc.Show(MakeRequest(PopupDisplayMode.Regular));
            await UniTask.WaitUntil(() => hA.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));
            Assert.AreEqual(PopupState.Queued, hQueued.State);

            var hB = svc.Show(MakeRequest(PopupDisplayMode.OnTopHidePrevious));
            await UniTask.WaitUntil(() => hB.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            Assert.IsTrue(hA.State.IsTerminal(), "Open peer must be closed by OnTopHidePrevious.");
            Assert.AreEqual(PopupState.Queued, hQueued.State,
                "Queued peer should NOT be cancelled — it stays in the queue and runs after.");

            // Closing the OnTopHide popup unblocks the queued peer.
            hB.RequestClose();
            await UniTask.WaitUntil(() => hQueued.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));
        });

        // ── OnTops bypass blocked Regular in priority order ────────

        [UnityTest]
        public IEnumerator OnTopShowPrevious_BypassesBlockedRegular() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var hA = svc.Show(MakeRequest(PopupDisplayMode.Regular));
            await UniTask.WaitUntil(() => hA.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            // High-priority Regular gets queued (waits for hA).
            var hRegHigh = svc.Show(MakeRequest(PopupDisplayMode.Regular, priority: 100));
            // Low-priority OnTopShow should still promote despite the blocked-Regular ahead.
            var hOnTop = svc.Show(MakeRequest(PopupDisplayMode.OnTopShowPrevious, priority: 0));

            await UniTask.WaitUntil(() => hOnTop.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            Assert.AreEqual(PopupState.Open, hOnTop.State,
                "Lower-priority OnTopShow bypasses the blocked Regular at priority 100.");
            Assert.AreEqual(PopupState.Queued, hRegHigh.State,
                "High-priority Regular is still queued behind hA.");
            Assert.AreEqual(PopupState.Open, hA.State);
        });

        // ── Multiple OnTopShow open in parallel ────────────────────

        [UnityTest]
        public IEnumerator MultipleOnTopShowPrevious_AllOpenInParallel() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();

            var h1 = svc.Show(MakeRequest(PopupDisplayMode.OnTopShowPrevious));
            var h2 = svc.Show(MakeRequest(PopupDisplayMode.OnTopShowPrevious));
            var h3 = svc.Show(MakeRequest(PopupDisplayMode.OnTopShowPrevious));

            await UniTask.WaitUntil(() =>
                h1.State == PopupState.Open &&
                h2.State == PopupState.Open &&
                h3.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(3));

            Assert.AreEqual(PopupState.Open, h1.State);
            Assert.AreEqual(PopupState.Open, h2.State);
            Assert.AreEqual(PopupState.Open, h3.State);
            Assert.AreEqual(3, svc.ActivePopups.Count);
        });

        // ── Each new OnTopHidePrevious closes the prior one ────────

        [UnityTest]
        public IEnumerator OnTopHidePrevious_ClosesPriorOnTopHidePrevious() => UniTask.ToCoroutine(async () =>
        {
            using var svc = new PopupService();
            var hA = svc.Show(MakeRequest(PopupDisplayMode.OnTopHidePrevious));
            await UniTask.WaitUntil(() => hA.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            var hB = svc.Show(MakeRequest(PopupDisplayMode.OnTopHidePrevious));

            await hA.Completion.Timeout(TimeSpan.FromSeconds(2));
            await UniTask.WaitUntil(() => hB.State == PopupState.Open).Timeout(TimeSpan.FromSeconds(2));

            Assert.IsTrue(hA.State.IsTerminal(),
                "Prior OnTopHidePrevious popup must be terminal once a new one opens.");
            Assert.AreEqual(PopupState.Open, hB.State);
            Assert.AreEqual(1, svc.ActivePopups.Count);
        });
    }
}
