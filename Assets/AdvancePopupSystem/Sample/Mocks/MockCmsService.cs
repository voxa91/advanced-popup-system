using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Popups.Sample.Mocks
{
    /// <summary>
    /// Banner content schema returned by the mock CMS — the kind of payload a real CMS would send.
    /// </summary>
    public sealed class BannerContent
    {
        public string Title { get; set; }
        public string CtaText { get; set; }
        public Color AccentColor { get; set; }

        /// <summary>URL the binder fetches plain-text body copy from.</summary>
        public string BodyUrl { get; set; }

        /// <summary>URL the binder fetches the banner image (PNG/JPG) from.</summary>
        public string ImageUrl { get; set; }
    }

    /// <summary>Mock CMS for the demo's remote-content scenario. Simulates network latency
    /// for the metadata call; the binder follows up with real HTTP fetches for the body
    /// text and image URL the CMS hands back.</summary>
    public sealed class MockCmsService
    {
        public TimeSpan SimulatedLatency { get; set; } = TimeSpan.FromMilliseconds(800);
        public bool ShouldFail { get; set; }

        public async UniTask<BannerContent> FetchBannerAsync(string slot, CancellationToken ct)
        {
            await UniTask.Delay(SimulatedLatency, DelayType.Realtime, PlayerLoopTiming.Update, ct);
            if (ShouldFail)
                throw new InvalidOperationException($"MockCmsService: simulated CMS failure for '{slot}'.");

            return new BannerContent
            {
                Title = "Daily Bonus!",
                CtaText = "Claim Reward",
                AccentColor = new Color(0.95f, 0.7f, 0.2f),
                BodyUrl = "https://api.github.com/zen",                       // returns plain text
                ImageUrl = "https://picsum.photos/seed/popup/400/120",        // 400x120 banner
            };
        }
    }
}
