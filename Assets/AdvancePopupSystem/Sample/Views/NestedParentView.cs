using Popups.Sample.UI;
using Popups.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Popups.Sample.Controllers
{
    public sealed class NestedParentView : MonoBehaviour, IPopupView
    {
        public Canvas CanvasComp;
        public TextMeshProUGUI Body;
        public Button PickButton;
        public Button CloseButton;
        public FadePopupTransition TransitionComp;

        public GameObject GameObject => gameObject;
        public Transform Root => transform;
        public Canvas Canvas => CanvasComp;
        public IPopupTransition Transition => TransitionComp;

        public static GameObject BuildPrefab()
        {
            var go = SampleUIFactory.MakePopupRoot("NestedParentView", sortingOrder: 180,
                size: new Vector2(380, 200), bg: new Color(0.16f, 0.20f, 0.16f, 1f));
            var view = go.AddComponent<NestedParentView>();
            view.CanvasComp = go.GetComponent<Canvas>();
            view.TransitionComp = go.AddComponent<FadePopupTransition>();

            var title = SampleUIFactory.MakeText(go.transform, "Profile", fontSize: 32,
                align: TextAlignmentOptions.Center);
            ((RectTransform)title.transform).anchorMin = new Vector2(0, 0.7f);
            ((RectTransform)title.transform).anchorMax = new Vector2(1, 0.95f);

            view.Body = SampleUIFactory.MakeText(go.transform, "", fontSize: 24,
                align: TextAlignmentOptions.Center);
            ((RectTransform)view.Body.transform).anchorMin = new Vector2(0, 0.40f);
            ((RectTransform)view.Body.transform).anchorMax = new Vector2(1, 0.70f);

            view.PickButton = SampleUIFactory.MakeButton(go.transform, "Pick Avatar");
            ((RectTransform)view.PickButton.transform).anchorMin = new Vector2(0.05f, 0.05f);
            ((RectTransform)view.PickButton.transform).anchorMax = new Vector2(0.55f, 0.30f);
            ((RectTransform)view.PickButton.transform).offsetMin = Vector2.zero;
            ((RectTransform)view.PickButton.transform).offsetMax = Vector2.zero;

            view.CloseButton = SampleUIFactory.MakeButton(go.transform, "Close");
            ((RectTransform)view.CloseButton.transform).anchorMin = new Vector2(0.60f, 0.05f);
            ((RectTransform)view.CloseButton.transform).anchorMax = new Vector2(0.95f, 0.30f);
            ((RectTransform)view.CloseButton.transform).offsetMin = Vector2.zero;
            ((RectTransform)view.CloseButton.transform).offsetMax = Vector2.zero;
            return go;
        }
    }
}
