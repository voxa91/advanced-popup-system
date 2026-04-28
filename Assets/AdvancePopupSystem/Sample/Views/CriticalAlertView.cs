using Popups.Sample.UI;
using Popups.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Popups.Sample.Controllers
{
    public sealed class CriticalAlertView : MonoBehaviour, IPopupView
    {
        public Canvas CanvasComp;
        public Button AcknowledgeButton;
        public FadePopupTransition TransitionComp;

        public GameObject GameObject => gameObject;
        public Transform Root => transform;
        public Canvas Canvas => CanvasComp;
        public IPopupTransition Transition => TransitionComp;

        public static GameObject BuildPrefab()
        {
            var go = SampleUIFactory.MakePopupRoot("CriticalAlertView", sortingOrder: 1000,
                size: new Vector2(420, 220), bg: new Color(0.45f, 0.10f, 0.10f, 1f));
            var view = go.AddComponent<CriticalAlertView>();
            view.CanvasComp = go.GetComponent<Canvas>();
            view.TransitionComp = go.AddComponent<FadePopupTransition>();

            var title = SampleUIFactory.MakeText(go.transform, "⚠ CRITICAL ALERT", fontSize: 36,
                align: TextAlignmentOptions.Center);
            ((RectTransform)title.transform).anchorMin = new Vector2(0, 0.55f);
            ((RectTransform)title.transform).anchorMax = new Vector2(1, 0.95f);

            var body = SampleUIFactory.MakeText(go.transform,
                "All other popups are suspended.\nClose this to restore them.",
                fontSize: 24, align: TextAlignmentOptions.Center);
            ((RectTransform)body.transform).anchorMin = new Vector2(0, 0.30f);
            ((RectTransform)body.transform).anchorMax = new Vector2(1, 0.55f);

            var btn = SampleUIFactory.MakeButton(go.transform, "Acknowledge");
            ((RectTransform)btn.transform).anchorMin = new Vector2(0.25f, 0.05f);
            ((RectTransform)btn.transform).anchorMax = new Vector2(0.75f, 0.25f);
            ((RectTransform)btn.transform).offsetMin = Vector2.zero;
            ((RectTransform)btn.transform).offsetMax = Vector2.zero;
            view.AcknowledgeButton = btn;
            return go;
        }
    }
}
