using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace BugFighter
{
    /// <summary>Code-built uGUI helpers. Everything is laid out with anchors so it scales to any phone.</summary>
    public static class UIFactory
    {
        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            GameObject go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static RectTransform Rect(string name, Transform parent, float minX, float minY, float maxX, float maxY)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(minX, minY);
            rect.anchorMax = new Vector2(maxX, maxY);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static Image Panel(string name, Transform parent, Color color, float minX, float minY, float maxX, float maxY, bool raycastTarget)
        {
            RectTransform rect = Rect(name, parent, minX, minY, maxX, maxY);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }

        public static TextMeshProUGUI Label(string name, Transform parent, string text, float maxFontSize, Color color,
            float minX, float minY, float maxX, float maxY, TextAlignmentOptions alignment)
        {
            RectTransform rect = Rect(name, parent, minX, minY, maxX, maxY);
            TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.color = color;
            label.alignment = alignment;
            label.enableAutoSizing = true;
            label.fontSizeMin = 10f;
            label.fontSizeMax = maxFontSize;
            label.fontStyle = FontStyles.Bold;
            label.raycastTarget = false;
            return label;
        }

        public static PressButton Button(string name, Transform parent, string text, Color color,
            float minX, float minY, float maxX, float maxY, float maxFontSize)
        {
            Image image = Panel(name, parent, color, minX, minY, maxX, maxY, true);
            PressButton button = image.gameObject.AddComponent<PressButton>();
            button.Label = Label("Label", image.transform, text, maxFontSize, Color.white, 0.06f, 0.08f, 0.94f, 0.92f, TextAlignmentOptions.Center);
            return button;
        }

        /// <summary>Round dot centred on its own position; move it with anchoredPosition.</summary>
        public static Image Dot(string name, Transform parent, float diameter, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(diameter, diameter);
            Image image = go.AddComponent<Image>();
            image.sprite = SpriteFactory.Circle;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}
