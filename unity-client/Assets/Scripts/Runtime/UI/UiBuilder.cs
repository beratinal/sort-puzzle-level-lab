using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SortPuzzle.Runtime
{
    /// <summary>Small factory for uGUI + TextMeshPro elements built entirely from code.</summary>
    public sealed class UiBuilder
    {
        private readonly ProceduralSprites sprites;

        public UiBuilder(ProceduralSprites sprites)
        {
            this.sprites = sprites;
        }

        public Canvas CreateCanvas(Transform parent)
        {
            var go = new GameObject("Canvas", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // never overflows, portrait or landscape
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public Image Panel(string name, Transform parent, Color color, bool rounded)
        {
            var image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            if (rounded) MakeRounded(image, 0.45f);
            return image;
        }

        public void MakeRounded(Image image, float cornerScale)
        {
            image.sprite = sprites.RoundedRect;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = cornerScale; // smaller value = larger corner radius
        }

        public TextMeshProUGUI Label(string name, Transform parent, string text, float size, Color color,
                                     TextAlignmentOptions alignment = TextAlignmentOptions.Center,
                                     FontStyles style = FontStyles.Normal)
        {
            var label = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.fontStyle = style;
            label.raycastTarget = false; // labels must never swallow taps
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        public Button Button(string name, Transform parent, string text, Color color, UnityAction onClick,
                             float fontSize = 44f)
        {
            Image image = Panel(name, parent, color, true);
            var button = image.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.35f);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            if (!string.IsNullOrEmpty(text))
            {
                TextMeshProUGUI label = Label("Label", image.transform, text, fontSize, Palette.Text,
                                              TextAlignmentOptions.Center, FontStyles.Bold);
                Stretch(label.rectTransform);
            }
            return button;
        }

        public Image StarImage(string name, Transform parent, float size)
        {
            var image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprites.Star;
            image.color = Palette.StarOff;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = new Vector2(size, size);
            return image;
        }
    }
}
