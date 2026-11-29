using System;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Presentation;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Builds an original Pause overlay consistent with the approved JigaBlox
    /// visual language. The official design package does not include a Pause
    /// screen, so this is an explicitly inferred extension.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class PauseScreenLayout : MonoBehaviour
    {
        private const float DesignWidth = 390f;
        private const float DesignHeight = 844f;

        [SerializeField] private Font displayFont;

        public event Action ResumePressed;
        public event Action RestartPressed;
        public event Action HomePressed;

        private bool _built;
        private RectTransform _content;
        private Vector2Int _lastScreenSize;
        private Vector2 _lastHostSize;

        private static readonly Color Navy = Hex("0B0F30");
        private static readonly Color PanelFace = Hex("26338F");
        private static readonly Color PanelShadow = Hex("151D5A");
        private static readonly Color Gold = Hex("FFE45E");
        private static readonly Color GoldShadow = Hex("C58E00");
        private static readonly Color Blue = Hex("4F7BFF");
        private static readonly Color BlueShadow = Hex("2A45B0");
        private static readonly Color Muted = Hex("C8D0FF");

        private void Awake()
        {
            Build();
        }

        private void Start()
        {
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
                displayFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            Image dimmer = MakeImage("Dimmer", host, new Color(0.025f, 0.035f, 0.12f, 0.78f), false);
            Stretch(dimmer.rectTransform);
            dimmer.raycastTarget = true;

            _content = CreateRect("Content", host);
            _content.anchorMin = _content.anchorMax = _content.pivot = new Vector2(0.5f, 0.5f);
            _content.sizeDelta = new Vector2(DesignWidth, DesignHeight);
            FitContent();

            Panel("PausePanel", _content, 28f, 230f, 334f, 440f,
                PanelFace, PanelShadow, 30f);

            Label("Eyebrow", _content, "RAILEY'S JIGSAW BLOCKS", 35f, 276f, 320f, 26f,
                13, Hex("8ED4FF"), FontStyle.Bold, TextAnchor.MiddleCenter);
            Label("Title", _content, "PAUSED", 35f, 309f, 320f, 62f,
                40, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Label("Message", _content, "Your puzzle is saved right where you left it.", 52f, 380f, 286f, 44f,
                15, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);

            BuildAction("ResumeButton", "RESUME", 64f, 450f, 262f, 66f,
                Gold, GoldShadow, Hex("2A2200"), () => ResumePressed?.Invoke());
            BuildAction("RestartButton", "RESTART LEVEL", 64f, 532f, 262f, 58f,
                Blue, BlueShadow, Color.white, () => RestartPressed?.Invoke());
            BuildAction("HomeButton", "HOME", 64f, 606f, 262f, 54f,
                Hex("38417F"), Hex("20285F"), Color.white, () => HomePressed?.Invoke());

            Label("Footer", _content, "Progress is kept when you return home.", 35f, 684f, 320f, 28f,
                12, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void BuildAction(string name, string caption, float x, float y,
            float width, float height, Color face, Color shadow, Color textColor, Action clicked)
        {
            RectTransform buttonRect = Panel(name, _content, x, y, width, height, face, shadow, 22f);
            Label("Label", buttonRect, caption, 0f, 0f, width, height,
                21, textColor, FontStyle.Bold, TextAnchor.MiddleCenter);
            Button button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonRect.GetComponent<Image>();
            button.onClick.AddListener(() => clicked?.Invoke());
        }

        private RectTransform Panel(string name, RectTransform parent, float x, float y,
            float width, float height, Color face, Color shadow, float radius)
        {
            RectTransform shadowRect = CreateRect(name + "Shadow", parent);
            Place(shadowRect, x, y + 6f, width, height);
            Image shadowImage = shadowRect.gameObject.AddComponent<Image>();
            shadowImage.sprite = RoundedCellSpriteFactory.GetSprite();
            shadowImage.type = Image.Type.Sliced;
            shadowImage.color = shadow;
            shadowImage.raycastTarget = false;

            RectTransform rect = CreateRect(name, parent);
            Place(rect, x, y, width, height);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = RoundedCellSpriteFactory.GetSprite();
            image.type = Image.Type.Sliced;
            image.color = face;
            return rect;
        }

        private Text Label(string name, RectTransform parent, string value, float x, float y,
            float width, float height, int size, Color color, FontStyle style, TextAnchor alignment)
        {
            RectTransform rect = CreateRect(name, parent);
            Place(rect, x, y, width, height);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = displayFont;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static Image MakeImage(string name, RectTransform parent, Color color, bool raycast)
        {
            RectTransform rect = CreateRect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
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