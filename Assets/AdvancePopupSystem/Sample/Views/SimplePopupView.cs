using Popups.Sample.UI;
using Popups.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Popups.Sample.Controllers
{
    public sealed class SimplePopupView : MonoBehaviour, IPopupView
    {
        public Canvas CanvasComp;
        public TextMeshProUGUI Label;
        public Button CloseButton;
        public FadePopupTransition TransitionComp;

        public GameObject GameObject => gameObject;
        public Transform Root => transform;
        public Canvas Canvas => CanvasComp;
        public IPopupTransition Transition => TransitionComp;

        public static GameObject BuildPrefab()
        {
            var go = SampleUIFactory.MakePopupRoot("SimplePopupView", sortingOrder: 150,
                size: new Vector2(320, 140), bg: new Color(0.20f, 0.30f, 0.20f, 1f));
            var view = go.AddComponent<SimplePopupView>();
            view.CanvasComp = go.GetComponent<Canvas>();
            view.TransitionComp = go.AddComponent<FadePopupTransition>();

            view.Label = SampleUIFactory.MakeText(go.transform, "Simple Popup", fontSize: 28,
                align: TextAlignmentOptions.Center);
            ((RectTransform)view.Label.transform).anchorMin = new Vector2(0, 0.4f);
            ((RectTransform)view.Label.transform).anchorMax = new Vector2(1, 0.95f);
            ((RectTransform)view.Label.transform).offsetMin = new Vector2(8, 0);
            ((RectTransform)view.Label.transform).offsetMax = new Vector2(-8, 0);

            var btn = SampleUIFactory.MakeButton(go.transform, "Close");
            ((RectTransform)btn.transform).anchorMin = new Vector2(0.3f, 0.1f);
            ((RectTransform)btn.transform).anchorMax = new Vector2(0.7f, 0.35f);
            ((RectTransform)btn.transform).offsetMin = Vector2.zero;
            ((RectTransform)btn.transform).offsetMax = Vector2.zero;
            view.CloseButton = btn;
            return go;
        }
    }
}
