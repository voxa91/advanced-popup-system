using Popups.Sample.UI;
using Popups.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Popups.Sample.Controllers
{
    public sealed class FallbackPopupView : MonoBehaviour, IPopupView
    {
        public Canvas CanvasComp;
        public Button CloseButton;
        public FadePopupTransition TransitionComp;

        public GameObject GameObject => gameObject;
        public Transform Root => transform;
        public Canvas Canvas => CanvasComp;
        public IPopupTransition Transition => TransitionComp;

        public static GameObject BuildPrefab()
        {
            var go = SampleUIFactory.MakePopupRoot("FallbackPopupView", sortingOrder: 220,
                size: new Vector2(380, 180), bg: new Color(0.40f, 0.30f, 0.10f, 1f));
            var view = go.AddComponent<FallbackPopupView>();
            view.CanvasComp = go.GetComponent<Canvas>();
            view.TransitionComp = go.AddComponent<FadePopupTransition>();

            var title = SampleUIFactory.MakeText(go.transform, "Sorry — Couldn't Load",
                fontSize: 30, align: TextAlignmentOptions.Center);
            ((RectTransform)title.transform).anchorMin = new Vector2(0, 0.55f);
            ((RectTransform)title.transform).anchorMax = new Vector2(1, 0.95f);

            var body = SampleUIFactory.MakeText(go.transform,
                "The primary popup failed all retries.\nThis is the fallback (LoadPolicy.Fallback).",
                fontSize: 23, align: TextAlignmentOptions.Center);
            ((RectTransform)body.transform).anchorMin = new Vector2(0, 0.30f);
            ((RectTransform)body.transform).anchorMax = new Vector2(1, 0.55f);

            var btn = SampleUIFactory.MakeButton(go.transform, "OK");
            ((RectTransform)btn.transform).anchorMin = new Vector2(0.30f, 0.05f);
            ((RectTransform)btn.transform).anchorMax = new Vector2(0.70f, 0.25f);
            ((RectTransform)btn.transform).offsetMin = Vector2.zero;
            ((RectTransform)btn.transform).offsetMax = Vector2.zero;
            view.CloseButton = btn;
            return go;
        }
    }
}
