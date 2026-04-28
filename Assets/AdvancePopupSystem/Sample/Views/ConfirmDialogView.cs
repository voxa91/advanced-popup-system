using Popups.Sample.UI;
using Popups.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Popups.Sample.Controllers
{
    public sealed class ConfirmDialogView : MonoBehaviour, IPopupView
    {
        public Canvas CanvasComp;
        public TextMeshProUGUI Title;
        public TextMeshProUGUI Body;
        public Button YesButton;
        public TextMeshProUGUI YesLabel;
        public Button NoButton;
        public TextMeshProUGUI NoLabel;
        public ScalePopupTransition TransitionComp;

        public GameObject GameObject => gameObject;
        public Transform Root => transform;
        public Canvas Canvas => CanvasComp;
        public IPopupTransition Transition => TransitionComp;

        public static GameObject BuildPrefab()
        {
            var go = SampleUIFactory.MakePopupRoot("ConfirmDialogView", sortingOrder: 200,
                size: new Vector2(380, 200), bg: new Color(0.15f, 0.15f, 0.20f, 1f));
            var view = go.AddComponent<ConfirmDialogView>();
            view.CanvasComp = go.GetComponent<Canvas>();
            view.TransitionComp = go.AddComponent<ScalePopupTransition>();

            var titleGo = SampleUIFactory.MakePanel(go.transform, "Title",
                new Color(0, 0, 0, 0), new Vector2(0, 0.7f), Vector2.one,
                new Vector2(8, 0), new Vector2(-8, -8));
            view.Title = SampleUIFactory.MakeText(titleGo.transform, "Title", fontSize: 32,
                align: TextAlignmentOptions.Center);

            var bodyGo = SampleUIFactory.MakePanel(go.transform, "Body",
                new Color(0, 0, 0, 0), new Vector2(0, 0.3f), new Vector2(1, 0.7f),
                new Vector2(16, 0), new Vector2(-16, 0));
            view.Body = SampleUIFactory.MakeText(bodyGo.transform, "Body...", fontSize: 26,
                align: TextAlignmentOptions.Center);

            var noBtn = SampleUIFactory.MakeButton(go.transform, "No");
            ((RectTransform)noBtn.transform).anchorMin = new Vector2(0.05f, 0.05f);
            ((RectTransform)noBtn.transform).anchorMax = new Vector2(0.45f, 0.25f);
            ((RectTransform)noBtn.transform).offsetMin = Vector2.zero;
            ((RectTransform)noBtn.transform).offsetMax = Vector2.zero;
            view.NoButton = noBtn;
            view.NoLabel = noBtn.GetComponentInChildren<TextMeshProUGUI>();

            var yesBtn = SampleUIFactory.MakeButton(go.transform, "Yes");
            ((RectTransform)yesBtn.transform).anchorMin = new Vector2(0.55f, 0.05f);
            ((RectTransform)yesBtn.transform).anchorMax = new Vector2(0.95f, 0.25f);
            ((RectTransform)yesBtn.transform).offsetMin = Vector2.zero;
            ((RectTransform)yesBtn.transform).offsetMax = Vector2.zero;
            view.YesButton = yesBtn;
            view.YesLabel = yesBtn.GetComponentInChildren<TextMeshProUGUI>();

            return go;
        }
    }
}
