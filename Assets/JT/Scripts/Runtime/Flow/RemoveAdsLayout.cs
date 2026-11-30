using System;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Presentation;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Presentation-only Remove Ads modal. Store purchase and restore actions
    /// remain unavailable until a verified platform billing integration exists.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class RemoveAdsLayout : MonoBehaviour
    {
        private const float DesignWidth = 390f;
        private const float DesignHeight = 844f;

        [SerializeField] private Font displayFont;
        public event Action ClosePressed;

        private bool _built;
        private RectTransform _content;
        private Vector2Int _lastScreenSize;
        private Vector2 _lastHostSize;

        private static readonly Color Indigo = Hex("FFFFFF");
        private static readonly Color Shadow = Hex("A9D4D8");
        private static readonly Color Muted = Hex("5E8590");

        private void Start()
        {
            Build();
            Canvas.ForceUpdateCanvases();
            FitContent();
        }

        private void Update()
        {
            if (_content == null) return;
            Rect hostRect = ((RectTransform)transform).rect;
            Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
            if (screenSize != _lastScreenSize || hostRect.size != _lastHostSize)
                FitContent();
        }

        public void Build()
        {
            if (_built) return;
            _built = true;

            RectTransform host = (RectTransform)transform;
            if (displayFont == null)
                displayFont = UiFont.Get();

            Image dimmer = ImageObject("Dimmer", host, new Color(0.07f, 0.25f, 0.31f, 0.5f));
            Stretch(dimmer.rectTransform);
            dimmer.raycastTarget = true;

            _content = CreateRect("Content", host);
            _content.anchorMin = _content.anchorMax = _content.pivot = new Vector2(0.5f, 0.5f);
            _content.sizeDelta = new Vector2(DesignWidth, DesignHeight);
            FitContent();

            RectTransform panel = Panel("RemoveAdsPanel", _content, 30f, 240f, 330f, 364f);
            Label("Title", panel, "REMOVE ADS", 12f, 22f, 306f, 48f, 28,
                Hex("12404F"), FontStyle.Bold, TextAnchor.MiddleCenter);
            // "No ads" icon: red ring, slash and the word ADS (drawn, no font glyph)
            RectTransform icon = CreateRect("NoAdsIcon", panel);
            Place(icon, 125f, 84f, 80f, 80f);
            Image ring = icon.gameObject.AddComponent<Image>();
            ring.sprite = FaceSprites.Ring(80f, 8f, Hex("FF6B6B"));
            ring.raycastTarget = false;
            Label("AdsText", icon, "ADS", 0f, 0f, 80f, 80f, 22, Hex("12404F"), FontStyle.Bold, TextAnchor.MiddleCenter);
            RectTransform slash = CreateRect("Slash", icon);
            slash.anchorMin = slash.anchorMax = new Vector2(0f, 1f);
            slash.pivot = new Vector2(0.5f, 0.5f);
            slash.sizeDelta = new Vector2(8f, 92f);
            slash.anchoredPosition = new Vector2(40f, -40f);
            slash.localRotation = Quaternion.Euler(0f, 0f, -45f);
            Image slashImage = slash.gameObject.AddComponent<Image>();
            slashImage.sprite = FaceSprites.Box(8f, 92f, 4f, Hex("FF6B6B"));
            slashImage.raycastTarget = false;
            Label("Description", panel, "Play without banners and pop-ups. One-time purchase.",
                24f, 184f, 282f, 62f, 15, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);

            RectTransform purchase = Panel("PurchaseUnavailable", panel, 35f, 260f, 260f, 54f,
                Hex("D5F0F0"), Hex("A9D4D8"));
            Label("PurchaseLabel", purchase, "STORE NOT CONNECTED", 0f, 0f, 260f, 54f, 15,
                Muted, FontStyle.Bold, TextAnchor.MiddleCenter);

            Label("RestoreUnavailable", panel, "Restore purchase (unavailable)", 28f, 320f,
                274f, 28f, 13, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);

            RectTransform close = Panel("CloseButton", _content, 150f, 630f, 90f, 48f);
            Label("CloseLabel", close, "CLOSE", 0f, 0f, 90f, 48f, 16,
                Hex("12404F"), FontStyle.Bold, TextAnchor.MiddleCenter);
            Button closeButton = close.gameObject.AddComponent<Button>();
            closeButton.targetGraphic = close.GetComponent<Image>();
            closeButton.onClick.AddListener(() => ClosePressed?.Invoke());
        }

        private RectTransform Panel(string name, RectTransform parent, float x, float y,
            float width, float height, Color? faceColor = null, Color? shadowColor = null)
        {
            RectTransform shadowRect = CreateRect(name + "Shadow", parent);
            Place(shadowRect, x, y + 6f, width, height);
            Image shadow = shadowRect.gameObject.AddComponent<Image>();
            shadow.sprite = RoundedCellSpriteFactory.GetSprite();
            shadow.type = Image.Type.Sliced;
            shadow.color = shadowColor ?? Shadow;
            shadow.raycastTarget = false;

            RectTransform rect = CreateRect(name, parent);
            Place(rect, x, y, width, height);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = RoundedCellSpriteFactory.GetSprite();
            image.type = Image.Type.Sliced;
            image.color = faceColor ?? Indigo;
            return rect;
        }

        private Text Label(string name, RectTransform parent, string value, float x, float y,
            float width, float height, int size, Color color, FontStyle style, TextAnchor alignment)
        {
            RectTransform rect = CreateRect(name, parent);
            Place(rect, x, y, width, height);
            Text label = rect.gameObject.AddComponent<Text>();
            label.font = displayFont;
            LocalizedUiText.Bind(label, value);
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            return label;
        }

        private static Image ImageObject(string name, RectTransform parent, Color color)
        {
            RectTransform rect = CreateRect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static RectTransform CreateRect(string name, RectTransform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private void FitContent()
        {
            if (_content == null) return;
            RectTransform host = (RectTransform)transform;
            float width = host.rect.width > 0f ? host.rect.width : Screen.width;
            float height = host.rect.height > 0f ? host.rect.height : Screen.height;
            float scale = Mathf.Min(width / DesignWidth, height / DesignHeight);
            _content.localScale = Vector3.one * Mathf.Max(0.01f, scale);
            _content.anchoredPosition = Vector2.zero;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            _lastHostSize = host.rect.size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }
    }
}