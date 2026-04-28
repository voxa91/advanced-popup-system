using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Popups.Sample.Mocks;
using Popups.Unity;
using UnityEngine;
using UnityEngine.Networking;

namespace Popups.Sample.Controllers
{
    /// <summary>
    /// Demonstrates remote content. Asset is local but the title/body/CTA come from
    /// the mock CMS via <see cref="DailyBannerContentBinder"/>. Loading indicator appears during
    /// the simulated network latency.
    /// </summary>
    public sealed class DailyBannerController : PopupControllerBase, IPopupAssetProvider
    {
        public static GameObject SharedPrefab;
        public IPopupAssetSource GetAssetSource() => PopupSource.FromPrefab(SharedPrefab);

        private DailyBannerView _view;
        private IPopupContext _ctx;

        public override UniTask InitializeAsync(IPopupContext context, CancellationToken ct)
        {
            _ctx = context;
            _view = (DailyBannerView)context.View;
            _view.CtaButton.onClick.AddListener(OnCta);
            _view.CloseButton.onClick.AddListener(OnClose);
            return UniTask.CompletedTask;
        }

        public override void Dispose()
        {
            if (_view != null)
            {
                _view.CtaButton.onClick.RemoveListener(OnCta);
                _view.CloseButton.onClick.RemoveListener(OnClose);
            }
        }

        private void OnCta()   { Debug.Log("[Demo] Daily banner CTA clicked!"); _ctx.Handle.RequestClose(); }
        private void OnClose() => _ctx.Handle.RequestClose();
    }

    public sealed class DailyBannerContentBinder : IPopupContentBinder<DailyBannerView>
    {
        private readonly MockCmsService _cms;
        public DailyBannerContentBinder(MockCmsService cms) => _cms = cms;

        public async UniTask BindAsync(DailyBannerView view, CancellationToken ct)
        {
            var content = await _cms.FetchBannerAsync("daily-banner", ct);

            view.Title.text = content.Title;
            view.CtaLabel.text = content.CtaText;
            view.Background.color = new Color(content.AccentColor.r * 0.4f, content.AccentColor.g * 0.4f,
                                              content.AccentColor.b * 0.4f, 1f);

            // Fetch body text and banner image concurrently. If either throws, the engine
            // treats this as a content-bind failure (LoadPolicy retries / fallback apply).
            var (body, sprite) = await UniTask.WhenAll(
                FetchTextAsync(content.BodyUrl, ct),
                FetchSpriteAsync(content.ImageUrl, ct));

            if (!string.IsNullOrEmpty(body))
                view.Body.text = body.Trim();

            if (sprite != null && view.BannerImage != null)
            {
                view.BannerImage.sprite = sprite;
                view.BannerImage.color = Color.white;
            }
        }

        private static async UniTask<string> FetchTextAsync(string url, CancellationToken ct)
        {
            if (string.IsNullOrEmpty(url)) return null;
            using var req = UnityWebRequest.Get(url);
            await req.SendWebRequest().WithCancellation(ct);
            if (req.result != UnityWebRequest.Result.Success)
                throw new InvalidOperationException($"Text fetch failed for '{url}': {req.error}");
            return req.downloadHandler.text;
        }

        private static async UniTask<Sprite> FetchSpriteAsync(string url, CancellationToken ct)
        {
            if (string.IsNullOrEmpty(url)) return null;
            using var req = UnityWebRequestTexture.GetTexture(url);
            await req.SendWebRequest().WithCancellation(ct);
            if (req.result != UnityWebRequest.Result.Success)
                throw new InvalidOperationException($"Image fetch failed for '{url}': {req.error}");
            var tex = DownloadHandlerTexture.GetContent(req);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }
    }
}
