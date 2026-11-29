using System;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Presentation;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Builds the Game Over modal from ai/design/level-mode-screens/GameOver.dc.html: a dimmed screen,
    /// a panel with a sad Railey on its top edge, a message, and Play again / Home.
    /// The design's score and best-score lines are left out because no score system exists.
    /// The current untimed packing mode never reaches this modal (see screen-flow-architecture.md);
    /// it is ready for a future mode with a real failure condition.
    /// View only: it raises events and holds no game rules. Not verified in Unity.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class GameOverLayout : MonoBehaviour
    {
        private const float DesignWidth = 390f;
        private const float DesignHeight = 844f;

        [SerializeField] private Font displayFont;

        public event Action RetryPressed;
        public event Action HomePressed;

        private bool _built;
        private RectTransform _content;
        private Text _message;
        private Vector2Int _lastScreenSize;
        private Vector2 _lastHostSize;

        private static readonly Color Panel = Hex("2F3CAA");
        private static readonly Color PanelShadow = Hex("11175A");
        private static readonly Color Muted = Hex("CFD8FF");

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
            if (displayFont == null) displayFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            Image dim = MakeImage("Dimmer", host, new Color(5f / 255f, 8f / 255f, 30f / 255f, 0.72f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            _content = CreateRect("Content", host);
            _content.anchorMin = _content.anchorMax = _content.pivot = new Vector2(0.5f, 0.5f);
            _content.sizeDelta = new Vector2(DesignWidth, DesignHeight);
            FitContent();

            RectTransform panel = RoundedBox("GameOverPanel", _content, 30f, 250f, 330f, 330f, Panel, PanelShadow);

            // Sad Railey on the panel's top edge; his lower body is cut 20 px inside it
            RectTransform railey = CreateRect("Railey", panel);
            Place(railey, 100f, -104f, 130f, 130f);
            railey.gameObject.AddComponent<RaileyAvatarView>().Build(130f, RaileyMood.Sad);

            Label("Title", panel, "GAME OVER", 0f, 54f, 330f, 50f, 32, Color.white, FontStyle.Bold);
            _message = Label("Message", panel, "No moves left.", 20f, 110f, 290f, 56f, 16, Muted, FontStyle.Normal);

            AddButton(panel, "RetryButton", "PLAY AGAIN", 40f, 190f, 250f, 56f,
                Hex("6FE9A0"), Hex("1C7A42"), Hex("0D4A27"), () => RetryPressed?.Invoke());
            AddButton(panel, "HomeButton", "HOME", 40f, 262f, 250f, 50f,
                Hex("3B49B8"), Hex("11175A"), Color.white, () => HomePressed?.Invoke());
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
            text.text = value;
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
