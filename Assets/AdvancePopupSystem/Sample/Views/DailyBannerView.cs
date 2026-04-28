using Popups.Sample.UI;
using Popups.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Popups.Sample.Controllers
{
    public sealed class DailyBannerView : MonoBehaviour, IPopupView
    {
        public Canvas CanvasComp;
        public Image Background;
        public Image BannerImage;
        public TextMeshProUGUI Title;
        public TextMeshProUGUI Body;
        public Button CtaButton;
        public TextMeshProUGUI CtaLabel;
        public Button CloseButton;
        public FadePopupTransition TransitionComp;

        public GameObject GameObject => gameObject;
        public Transform Root => transform;
        public Canvas Canvas => CanvasComp;
        public IPopupTransition Transition => TransitionComp;

        public static GameObject BuildPrefab()
        {
            var go = SampleUIFactory.MakePopupRoot("DailyBannerView", sortingOrder: 250,
                size: new Vector2(440, 320), bg: new Color(0.18f, 0.18f, 0.22f, 1f));
            var view = go.AddComponent<DailyBannerView>();
            view.CanvasComp = go.GetComponent<Canvas>();
            view.TransitionComp = go.AddComponent<FadePopupTransition>();
            view.Background = go.transform.GetChild(0).GetComponent<Image>();   // BG panel from MakePopupRoot

            view.Title = SampleUIFactory.MakeText(go.transform, "(loading…)", fontSize: 32,
                align: TextAlignmentOptions.Center);
            ((RectTransform)view.Title.transform).anchorMin = new Vector2(0, 0.80f);
            ((RectTransform)view.Title.transform).anchorMax = new Vector2(1, 0.97f);

            // Banner image — invisible until the binder swaps in a sprite from URL.
            var imgGo = new GameObject("BannerImage");
            imgGo.transform.SetParent(go.transform, false);
            var imgRect = imgGo.AddComponent<RectTransform>();
            imgRect.anchorMin = new Vector2(0.05f, 0.45f);
            imgRect.anchorMax = new Vector2(0.95f, 0.78f);
            imgRect.offsetMin = Vector2.zero;
            imgRect.offsetMax = Vector2.zero;
            var bannerImg = imgGo.AddComponent<Image>();
            bannerImg.color = new Color(0, 0, 0, 0);
            bannerImg.preserveAspect = true;
            view.BannerImage = bannerImg;

            view.Body = SampleUIFactory.MakeText(go.transform, "(fetching…)", fontSize: 23,
                align: TextAlignmentOptions.Center);
            ((RectTransform)view.Body.transform).anchorMin = new Vector2(0, 0.30f);
            ((RectTransform)view.Body.transform).anchorMax = new Vector2(1, 0.45f);

            var ctaBtn = SampleUIFactory.MakeButton(go.transform, "CTA");
            ((RectTransform)ctaBtn.transform).anchorMin = new Vector2(0.05f, 0.05f);
            ((RectTransform)ctaBtn.transform).anchorMax = new Vector2(0.55f, 0.27f);
            ((RectTransform)ctaBtn.transform).offsetMin = Vector2.zero;
            ((RectTransform)ctaBtn.transform).offsetMax = Vector2.zero;
            view.CtaButton = ctaBtn;
            view.CtaLabel = ctaBtn.GetComponentInChildren<TextMeshProUGUI>();

            var closeBtn = SampleUIFactory.MakeButton(go.transform, "Dismiss");
            ((RectTransform)closeBtn.transform).anchorMin = new Vector2(0.60f, 0.05f);
            ((RectTransform)closeBtn.transform).anchorMax = new Vector2(0.95f, 0.27f);
            ((RectTransform)closeBtn.transform).offsetMin = Vector2.zero;
            ((RectTransform)closeBtn.transform).offsetMax = Vector2.zero;
            view.CloseButton = closeBtn;

            return go;
        }
    }
}
