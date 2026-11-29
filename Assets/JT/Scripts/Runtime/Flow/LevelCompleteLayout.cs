using System;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Presentation;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Builds the official Level Complete modal composition. The +25 display is
    /// visual-only until a reward/economy system is explicitly implemented.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class LevelCompleteLayout : MonoBehaviour
    {
        [SerializeField] private Font displayFont;
        public event Action NextLevelPressed;

        private bool _built;

        private void Awake()
        {
            Build();
        }

        public void Build()
        {
            if (_built) return;
            _built = true;

            RectTransform host = (RectTransform)transform;
            if (displayFont == null)
                displayFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            Image dim = ImageObject("Dim", host, new Color(5f / 255f, 8f / 255f, 30f / 255f, 0.72f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            RectTransform panelShadow = RectObject("ResultPanelShadow", host);
            Place(panelShadow, 30f, 238f, 330f, 380f);
            Image shadow = panelShadow.gameObject.AddComponent<Image>();
            shadow.sprite = RoundedCellSpriteFactory.GetSprite();
            shadow.type = Image.Type.Sliced;
            shadow.color = Hex("11175A");
            shadow.raycastTarget = false;

            RectTransform panel = RectObject("ResultPanel", host);
            Place(panel, 30f, 230f, 330f, 380f);
            Image panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = RoundedCellSpriteFactory.GetSprite();
            panelImage.type = Image.Type.Sliced;
            panelImage.color = Hex("2F3CAA");

            // Placeholder mascot silhouette; replace with the approved Mascot sprite.
            RectTransform mascot = RectObject("MascotPlaceholder", panel);
            Place(mascot, 105f, -66f, 120f, 120f);
            Image mascotBody = mascot.gameObject.AddComponent<Image>();
            mascotBody.sprite = RoundedCellSpriteFactory.GetSprite();
            mascotBody.color = Hex("FFD43B");
            mascotBody.raycastTarget = false;
            Label("EyeLeft", mascot, "●", 30f, 34f, 22f, 26f, 18, Hex("20254D"), TextAnchor.MiddleCenter);
            Label("EyeRight", mascot, "●", 68f, 34f, 22f, 26f, 18, Hex("20254D"), TextAnchor.MiddleCenter);
            Label("Smile", mascot, "⌣", 40f, 60f, 42f, 28f, 25, Hex("20254D"), TextAnchor.MiddleCenter);

            Label("Title", panel, "LEVEL COMPLETE!", 12f, 74f, 306f, 42f,
                28, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);

            Label("Stars", panel, "★   ★   ★", 30f, 118f, 270f, 60f,
                48, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);

            Label("Reward", panel, "●   +25", 80f, 178f, 170f, 42f,
                25, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);

            RectTransform next = RectObject("NextLevelButton", panel);
            Place(next, 55f, 258f, 220f, 54f);
            Image nextImage = next.gameObject.AddComponent<Image>();
            nextImage.sprite = RoundedCellSpriteFactory.GetSprite();
            nextImage.type = Image.Type.Sliced;
            nextImage.color = Hex("FFE477");
            Button button = next.gameObject.AddComponent<Button>();
            button.targetGraphic = nextImage;
            button.onClick.AddListener(() => NextLevelPressed?.Invoke());
            Label("NextLevelText", next, "Next level", 0f, 0f, 220f, 54f,
                20, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private Text Label(string name, RectTransform parent, string value, float x, float y,
            float width, float height, int size, Color color, TextAnchor anchor,
            FontStyle style = FontStyle.Bold)
        {
            RectTransform rt = RectObject(name, parent);
            Place(rt, x, y, width, height);
            Text text = rt.gameObject.AddComponent<Text>();
            text.font = displayFont;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = anchor;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static Image ImageObject(string name, RectTransform parent, Color color)
        {
            RectTransform rt = RectObject(name, parent);
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform RectObject(string name, RectTransform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Place(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }

        private static readonly Color Gold = new Color(1f, 0.847f, 0.29f, 1f);
    }
}
