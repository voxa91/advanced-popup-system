using Popups.Sample.UI;
using Popups.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Popups.Sample.Controllers
{
    public sealed class AvatarPickerView : MonoBehaviour, IPopupView
    {
        public Canvas CanvasComp;
        public TextMeshProUGUI Title;
        public Button KnightButton;
        public Button WizardButton;
        public Button RogueButton;
        public FadePopupTransition TransitionComp;

        public GameObject GameObject => gameObject;
        public Transform Root => transform;
        public Canvas Canvas => CanvasComp;
        public IPopupTransition Transition => TransitionComp;

        public static GameObject BuildPrefab()
        {
            var go = SampleUIFactory.MakePopupRoot("AvatarPickerView", sortingOrder: 300,
                size: new Vector2(420, 200), bg: new Color(0.20f, 0.18f, 0.30f, 1f));
            var view = go.AddComponent<AvatarPickerView>();
            view.CanvasComp = go.GetComponent<Canvas>();
            view.TransitionComp = go.AddComponent<FadePopupTransition>();

            view.Title = SampleUIFactory.MakeText(go.transform, "Pick an avatar", fontSize: 28,
                align: TextAlignmentOptions.Center);
            ((RectTransform)view.Title.transform).anchorMin = new Vector2(0, 0.6f);
            ((RectTransform)view.Title.transform).anchorMax = new Vector2(1, 0.95f);

            view.KnightButton = MakeChoiceBtn(go.transform, "Knight", new Vector2(0.05f, 0.10f), new Vector2(0.32f, 0.50f));
            view.WizardButton = MakeChoiceBtn(go.transform, "Wizard", new Vector2(0.36f, 0.10f), new Vector2(0.64f, 0.50f));
            view.RogueButton  = MakeChoiceBtn(go.transform, "Rogue",  new Vector2(0.68f, 0.10f), new Vector2(0.95f, 0.50f));
            return go;

            static Button MakeChoiceBtn(Transform parent, string label, Vector2 aMin, Vector2 aMax)
            {
                var b = SampleUIFactory.MakeButton(parent, label);
                ((RectTransform)b.transform).anchorMin = aMin;
                ((RectTransform)b.transform).anchorMax = aMax;
                ((RectTransform)b.transform).offsetMin = Vector2.zero;
                ((RectTransform)b.transform).offsetMax = Vector2.zero;
                return b;
            }
        }
    }
}
