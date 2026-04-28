using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Popups.Sample.UI
{
    /// <summary>
    /// Helper for constructing demo UI programmatically. Skips designer-authored prefabs entirely
    /// so the demo runs from a single bootstrap GameObject.
    /// </summary>
    internal static class SampleUIFactory
    {
        public static GameObject MakeRoot(string name, Transform parent = null, int sortingOrder = 0)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localPosition = Vector3.zero;
            rect.localScale = Vector3.one;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;
            go.AddComponent<GraphicRaycaster>();
            go.AddComponent<CanvasGroup>();
            return go;
        }

        public static GameObject MakePanel(Transform parent, string name, Color bg, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            rect.anchoredPosition = Vector3.zero;
            rect.localScale = Vector3.one;

            var img = go.AddComponent<Image>();
            img.color = bg;
            return go;
        }

        public static TextMeshProUGUI MakeText(Transform parent, string content, int fontSize = 25,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, Color? color = null)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(8, 4);
            rect.offsetMax = new Vector2(-8, -4);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = color ?? Color.white;
            tmp.enableWordWrapping = true;
            return tmp;
        }

        public static Button MakeButton(Transform parent, string label, int fontSize = 22)
        {
            var go = new GameObject($"Btn_{label}");
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(160, 32);
            rect.localScale = Vector3.one;

            var img = go.AddComponent<Image>();
            img.color = new Color(0.20f, 0.40f, 0.65f, 1f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.30f, 0.55f, 0.80f, 1f);
            colors.pressedColor = new Color(0.10f, 0.25f, 0.45f, 1f);
            btn.colors = colors;

            var lblGo = new GameObject("Label");
            lblGo.transform.SetParent(go.transform, false);
            var lblRect = lblGo.AddComponent<RectTransform>();
            lblRect.anchorMin = Vector2.zero;
            lblRect.anchorMax = Vector2.one;
            lblRect.offsetMin = Vector2.zero;
            lblRect.offsetMax = Vector2.zero;
            var tmp = lblGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            return btn;
        }

        public static GameObject MakePopupRoot(string name, int sortingOrder, Vector2 size, Color bg)
        {
            var go = new GameObject(name);
            go.SetActive(false);   // prefab-style

            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.localPosition = Vector3.zero;
            rect.localScale = Vector3.one;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;
            go.AddComponent<GraphicRaycaster>();

            var bgGo = new GameObject("Background");
            bgGo.transform.SetParent(go.transform, false);
            var bgRect = bgGo.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = bg;

            go.AddComponent<CanvasGroup>();
            return go;
        }
    }
}
