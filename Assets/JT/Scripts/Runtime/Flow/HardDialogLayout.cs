using System;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Presentation;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Builds the Hard level dialog from ai/design/level-mode-screens/HardDialog.dc.html: a dimmed screen,
    /// a panel with a cheering Railey on its top edge, a red title, a hint line and a Let's go button.
    /// The Let's go action is routed by ScreenFlowController into the dedicated Hard-mode session.
    /// View only: it raises an event and holds no game rules. Not verified in Unity.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class HardDialogLayout : MonoBehaviour
    {
        private const float DesignWidth = 390f;
        private const float DesignHeight = 844f;

        [SerializeField] private Font displayFont;

        public event Action ConfirmPressed;

        private bool _built;
        private RectTransform _content;
        private Text _message;
        private Vector2Int _lastScreenSize;
        private Vector2 _lastHostSize;

        private static readonly Color Panel = Hex("FFFFFF");
        private static readonly Color PanelShadow = Hex("A9D4D8");
        private static readonly Color Muted = Hex("5E8590");

        private void Awake() { Build(); }

        private void Start()
        {
            Canvas.ForceUpdateCanvases();
            FitContent();
        }

        private void Update()
        {
            if (_content == null) return;
            Rect hostRect = ((RectTransform)transform).rect;
            Vector2Int size = new Vector2Int(Screen.width, Screen.height);
            if (size != _lastScreenSize || hostRect.size != _lastHostSize) FitContent();
        }

        /// <summary>Sets the line under the title, for example the reason the run ended.</summary>
        public void SetMessage(string message)
        {
            if (_message != null) _message.text = message;
        }

        public void Build()
        {
            if (_built) return;
            _built = true;

            RectTransform host = (RectTransform)transform;
            if (displayFont == null) displayFont = UiFont.Get();

            Image dim = MakeImage("Dimmer", host, new Color(0.07f, 0.25f, 0.31f, 0.5f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            _content = CreateRect("Content", host);
            _content.anchorMin = _content.anchorMax = _content.pivot = new Vector2(0.5f, 0.5f);
            _content.sizeDelta = new Vector2(DesignWidth, DesignHeight);
            FitContent();

            RectTransform panel = RoundedBox("HardPanel", _content, 30f, 250f, 330f, 300f, Panel, PanelShadow);

            // Cheering Railey on the panel's top edge; his lower body is cut 20 px inside it
            RectTransform railey = CreateRect("Railey", panel);
            Place(railey, 105f, -100f, 120f, 120f);
            railey.gameObject.AddComponent<RaileyAvatarView>().Build(120f, RaileyMood.Cheer);

            Label("Title", panel, "HARD LEVEL", 0f, 46f, 330f, 44f, 30, Hex("E5484D"), FontStyle.Bold);
            _message = Label("Message", panel, "This one is tricky! Numbered tiles need more than one hit.",
                30f, 98f, 270f, 70f, 17, Muted, FontStyle.Normal);

            AddButton(panel, "ConfirmButton", "Let's go!", 55f, 200f, 220f, 54f,
                Hex("6FE9A0"), Hex("1C7A42"), Color.white, () => ConfirmPressed?.Invoke());
        }

        private void AddButton(RectTransform parent, string name, string caption, float x, float y,
            float width, float height, Color face, Color shadow, Color textColor, Action clicked)
        {
            RectTransform rect = RoundedBox(name, parent, x, y, width, height, face, shadow);
            Label("Label", rect, caption, 0f, 0f, width, height, 21, textColor, FontStyle.Bold);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.AddListener(() => clicked?.Invoke());
        }

        private static RectTransform RoundedBox(string name, RectTransform parent, float x, float y,
            float width, float height, Color face, Color shadow)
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
            float width, float height, int size, Color color, FontStyle style)
        {
            RectTransform rect = CreateRect(name, parent);
            Place(rect, x, y, width, height);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = displayFont;
            LocalizedUiText.Bind(text, value);
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static Image MakeImage(string name, RectTransform parent, Color color)
        {
            RectTransform rect = CreateRect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform CreateRect(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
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

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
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

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }
    }
}
