using UnityEngine;
using UnityEngine.UI;

namespace Popups.Unity
{
    /// <summary>
    /// Default backdrop factory: builds a full-screen <see cref="Image"/> + <see cref="CanvasGroup"/>
    /// + (optional) <see cref="GraphicRaycaster"/> + (optional) <see cref="Button"/> stack on a
    /// new GameObject, with a <see cref="FadePopupTransition"/> for in/out reveal.
    /// <para>
    /// Usage: pass an instance to <c>PopupServiceConfig.BackdropFactory</c>, or rely on the
    /// auto-registration in <see cref="PopupsUnityBootstrap"/>.
    /// </para>
    /// </summary>
    public sealed class DefaultPopupBackdropFactory : IPopupBackdropFactory
    {
        public IPopupBackdropView Create(Transform parent, IPopupBackdropSpec spec, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, worldPositionStays: false);

            // Full-screen RectTransform (anchors stretch to parent edges).
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.localPosition = Vector3.zero;

            // Independent Canvas so engine can pin sortingOrder = popupOrder - 1.
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;

            // CanvasGroup lets the FadePopupTransition tween whole-backdrop alpha.
            var canvasGroup = go.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;   // start invisible; PlayInAsync fades to 1.

            // GraphicRaycaster only when blocking input is requested.
            if (spec.BlocksInput)
            {
                go.AddComponent<GraphicRaycaster>();
            }

            // The visible Image (full color from the spec).
            var image = go.AddComponent<Image>();
            image.color = spec.Color;
            image.raycastTarget = spec.BlocksInput;

            // FadePopupTransition (uses the CanvasGroup we just added).
            var fade = go.AddComponent<FadePopupTransition>();

            // Click-to-close button (only if both BlocksInput and CloseOnClick are set).
            // BlocksInput is required because Button needs the Image's raycast to fire.
            var view = go.AddComponent<PopupBackdropView>();
            view.Bind(canvas, fade);

            if (spec.CloseOnClick && spec.BlocksInput)
            {
                var button = go.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = image;
                button.onClick.AddListener(view.RaiseClicked);
            }
            else if (spec.CloseOnClick && !spec.BlocksInput)
            {
                Debug.LogWarning(
                    $"[Popups] {name}: CloseOnClick=true requires BlocksInput=true; click won't fire " +
                    $"because the backdrop's Image isn't a raycast target.");
            }

            // Custom effect (blur, vignette, etc.) applied last.
            spec.Effect?.Apply(go);

            return view;
        }
    }
}
