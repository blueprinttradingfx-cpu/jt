using System;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Presentation;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Builds the Home screen from the official 390 x 844 design reference.
    /// This is presentation-only: navigation is emitted as events and all
    /// game/session state remains owned by the flow/domain layers.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class HomeScreenLayout : MonoBehaviour
    {
        public const float DesignWidth = 390f;
        public const float DesignHeight = 844f;

        [Header("Typography")]
        [SerializeField] private Font displayFont;
        [SerializeField] private int currency = 12480;
        [SerializeField] private string dailyProgress = "0/40";

        public event Action PlayPressed;
        public event Action DailyPressed;
        public event Action RanksPressed;
        public event Action ShopPressed;
        public event Action SettingsPressed;

        private bool _built;
        private RectTransform _content;
        private Vector2Int _lastScreenSize;
        private Vector2 _lastHostSize;

        private static readonly Color Navy = Hex("0B0F30");
        private static readonly Color Indigo = Hex("26338F");
        private static readonly Color Card = Hex("232C6E");
        private static readonly Color Gold = Hex("FFD43B");
        private static readonly Color Muted = Hex("B9C2F2");

        private void Awake()
        {
            Build();
        }

        private void Update()
        {
            if (_content == null) return;
            Rect hostRect = ((RectTransform)transform).rect;
            Vector2Int size = new Vector2Int(Screen.width, Screen.height);
            if (size != _lastScreenSize || hostRect.size != _lastHostSize)
                FitContent();
        }

        private void Start()
        {
            Canvas.ForceUpdateCanvases();
            FitContent();
        }

        public void SetCurrency(int amount)
        {
            currency = Mathf.Max(0, amount);
            Text label = transform.Find("Content/CurrencyChip/Amount")?.GetComponent<Text>();
            if (label != null) label.text = currency.ToString("N0");
        }

        public void SetDailyProgress(int placed, int total)
        {
            dailyProgress = Mathf.Clamp(placed, 0, Mathf.Max(0, total)) + "/" + Mathf.Max(0, total);
            Text label = transform.Find("Content/DailyCard/Progress")?.GetComponent<Text>();
            if (label != null) label.text = dailyProgress;
        }

        public void Build()
        {
            if (_built) return;
            _built = true;

            RectTransform host = (RectTransform)transform;
            if (displayFont == null) displayFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            Image background = MakeImage("Background", host, Hex("121847"), Vector2.zero,
                new Vector2(DesignWidth, DesignHeight), false);
            Stretch(background.rectTransform);

            // A second translucent panel gives the top the brighter indigo glow from the mockup.
            Image glow = MakeImage("TopGlow", host, new Color(0.15f, 0.20f, 0.58f, 0.65f),
                new Vector2(0f, -90f), new Vector2(DesignWidth, 280f), false);
            glow.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            glow.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            glow.rectTransform.pivot = new Vector2(0.5f, 1f);
            glow.rectTransform.anchoredPosition = new Vector2(0f, -90f);

            _content = CreateRect("Content", host);
            _content.anchorMin = _content.anchorMax = _content.pivot = new Vector2(0.5f, 0.5f);
            _content.sizeDelta = new Vector2(DesignWidth, DesignHeight);
            FitContent();

            BuildCurrency(_content);
            BuildLogo(_content);
            BuildCharacterStage(_content);
            BuildDailyCard(_content);
            BuildPlayButton(_content);
            BuildNavigation(_content);
        }

        private void BuildCurrency(RectTransform root)
        {
            RectTransform chip = Panel("CurrencyChip", root, 250f, 24f, 120f, 40f,
                Hex("1A2259"), Hex("10163F"), 20f);
            Text crown = Label("Crown", chip, "★", 10f, 0f, 26f, 40f, 21,
                Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            Text amount = Label("Amount", chip, currency.ToString("N0"), 40f, 0f, 74f, 40f,
                17, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
        }

        private void BuildLogo(RectTransform root)
        {
            Label("Brand", root, "RAILEY'S", 20f, 46f, 350f, 28f, 22,
                Hex("8ED4FF"), FontStyle.Bold, TextAnchor.MiddleCenter);
            Label("Title", root, "Jigsaw Blocks", 12f, 72f, 366f, 58f, 43,
                Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Label("Subtitle", root, "P U Z Z L E", 20f, 128f, 350f, 22f, 14,
                Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private void BuildCharacterStage(RectTransform root)
        {
            RectTransform stage = CreateRect("CharacterStage", root);
            Place(stage, 20f, 144f, 350f, 330f);

            Image halo = MakeImage("Halo", stage, new Color(0.45f, 0.57f, 1f, 0.14f),
                new Vector2(20f, 18f), new Vector2(310f, 290f), false);
            halo.rectTransform.sizeDelta = new Vector2(310f, 290f);

            // Original temporary block characters. Replace with approved Board/Mascot sprites
            // when the art assets are imported; their placement follows the design package.
            CreateCharacter(stage, "MainMascot", 115f, 64f, 120f, 150f, Hex("FFD43B"), "Railey");
            CreateCharacter(stage, "CyanPal", 36f, 46f, 58f, 62f, Hex("4DC8FF"), "");
            CreateCharacter(stage, "PinkPal", 258f, 46f, 58f, 62f, Hex("FF79B8"), "");
            CreateCharacter(stage, "BluePal", 4f, 142f, 54f, 76f, Hex("4F7BFF"), "");
            CreateCharacter(stage, "RedPal", 22f, 234f, 62f, 64f, Hex("FF5A5F"), "");
            CreateCharacter(stage, "GreenPal", 270f, 212f, 64f, 72f, Hex("37D67A"), "");
            CreateCharacter(stage, "YellowPal", 132f, 240f, 82f, 44f, Hex("FFD43B"), "");

            Panel("Platform", stage, 0f, 260f, 350f, 70f,
                Hex("3A49B0"), Hex("232E86"), 28f);
        }

        private void CreateCharacter(RectTransform parent, string name, float x, float y,
            float width, float height, Color color, string label)
        {
            RectTransform root = CreateRect(name, parent);
            Place(root, x, y, width, height);
            Image body = MakeImage("Body", root, color, Vector2.zero,
                new Vector2(width, height), false);
            body.sprite = RoundedCellSpriteFactory.GetSprite();
            body.type = Image.Type.Sliced;

            float eyeY = height * 0.58f;
            float eyeX = width * 0.32f;
            MakeImage("EyeLeft", root, Hex("20254D"), new Vector2(eyeX, eyeY),
                new Vector2(Mathf.Max(5f, width * 0.10f), Mathf.Max(7f, height * 0.13f)), false);
            MakeImage("EyeRight", root, Hex("20254D"), new Vector2(width - eyeX - 5f, eyeY),
                new Vector2(Mathf.Max(5f, width * 0.10f), Mathf.Max(7f, height * 0.13f)), false);
            if (!string.IsNullOrEmpty(label))
                Label("Name", root, label, 0f, height - 24f, width, 20f, 12,
                    Hex("20254D"), FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private void BuildDailyCard(RectTransform root)
        {
            RectTransform card = Panel("DailyCard", root, 20f, 502f, 350f, 92f,
                Card, Hex("161D56"), 24f);
            RectTransform date = Panel("Date", card, 16f, 14f, 58f, 64f,
                Color.white, Hex("DCE3FF"), 12f);
            date.GetComponent<Image>().raycastTarget = false;
            Label("Month", date, DateTime.Now.ToString("MMM").ToUpperInvariant(),
                0f, 0f, 58f, 22f, 12, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter,
                Hex("FF5A5F"));
            Label("Day", date, DateTime.Now.Day.ToString(), 0f, 22f, 58f, 42f, 27,
                Hex("1B1F3B"), FontStyle.Bold, TextAnchor.MiddleCenter);

            Label("Title", card, "Daily challenge", 88f, 15f, 160f, 30f, 20,
                Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            Label("Description", card, "Same 40 pieces for everyone", 88f, 44f,
                190f, 24f, 12, Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform progress = Panel("ProgressPill", card, 270f, 27f, 68f, 34f,
                Gold, Hex("C58E00"), 18f);
            Label("Progress", progress, dailyProgress, 0f, 0f, 68f, 34f, 14,
                Hex("2A2200"), FontStyle.Bold, TextAnchor.MiddleCenter);

            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card.GetComponent<Image>();
            button.onClick.AddListener(() => DailyPressed?.Invoke());
        }

        private void BuildPlayButton(RectTransform root)
        {
            RectTransform shadow = Panel("PlayShadow", root, 20f, 622f, 350f, 82f,
                Hex("C58E00"), Hex("9A6D00"), 28f);
            RectTransform play = Panel("PlayButton", root, 20f, 614f, 350f, 78f,
                Hex("FFE45E"), Hex("FFC81F"), 28f);
            Label("Text", play, "PLAY", 0f, 0f, 350f, 78f, 37,
                Hex("2A2200"), FontStyle.Bold, TextAnchor.MiddleCenter);
            Button button = play.gameObject.AddComponent<Button>();
            button.targetGraphic = play.GetComponent<Image>();
            button.onClick.AddListener(() => PlayPressed?.Invoke());
        }

        private void BuildNavigation(RectTransform root)
        {
            BuildNavItem(root, "Ranks", 20f, Hex("4F7BFF"), Hex("2A45B0"), "III",
                () => RanksPressed?.Invoke());
            BuildNavItem(root, "Shop", 137f, Hex("37D67A"), Hex("1B8C4B"), "$",
                () => ShopPressed?.Invoke());
            BuildNavItem(root, "Settings", 254f, Hex("A56BFF"), Hex("6A36BD"), "⚙",
                () => SettingsPressed?.Invoke());
        }

        private void BuildNavItem(RectTransform root, string title, float x,
            Color face, Color shadow, string glyph, Action clicked)
        {
            RectTransform tile = Panel(title + "Tile", root, x, 720f, 76f, 76f,
                face, shadow, 24f);
            Label("Icon", tile, glyph, 0f, 0f, 76f, 76f, 30,
                Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Label(title + "Label", root, title, x - 8f, 798f, 92f, 24f, 14,
                Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Button button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = tile.GetComponent<Image>();
            button.onClick.AddListener(clicked);
        }

        private RectTransform Panel(string name, RectTransform parent, float x, float y,
            float width, float height, Color face, Color shadow, float radius)
        {
            RectTransform shadowRt = CreateRect(name + "Shadow", parent);
            Place(shadowRt, x, y + 5f, width, height);
            Image shadowImage = shadowRt.gameObject.AddComponent<Image>();
            shadowImage.sprite = RoundedCellSpriteFactory.GetSprite();
            shadowImage.type = Image.Type.Sliced;
            shadowImage.color = shadow;
            shadowImage.raycastTarget = false;

            RectTransform rt = CreateRect(name, parent);
            Place(rt, x, y, width, height);
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = RoundedCellSpriteFactory.GetSprite();
            image.type = Image.Type.Sliced;
            image.color = face;
            return rt;
        }

        private Text Label(string name, RectTransform parent, string value, float x, float y,
            float width, float height, int size, Color color, FontStyle style, TextAnchor anchor,
            Color? background = null)
        {
            RectTransform rt = CreateRect(name, parent);
            Place(rt, x, y, width, height);
            if (background.HasValue)
            {
                Image bg = rt.gameObject.AddComponent<Image>();
                bg.color = background.Value;
                bg.raycastTarget = false;
            }
            Text text = rt.gameObject.AddComponent<Text>();
            text.font = displayFont;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private Image MakeImage(string name, RectTransform parent, Color color,
            Vector2 position, Vector2 size, bool raycast)
        {
            RectTransform rt = CreateRect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(position.x, -position.y);
            rt.sizeDelta = size;
            Image image = rt.gameObject.AddComponent<Image>();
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

        private static void Place(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
        }

        private void FitContent()
        {
            if (_content == null) return;
            RectTransform host = (RectTransform)transform;
            float hostWidth = host.rect.width > 0f ? host.rect.width : Screen.width;
            float hostHeight = host.rect.height > 0f ? host.rect.height : Screen.height;
            float scale = Mathf.Min(hostWidth / DesignWidth, hostHeight / DesignHeight);
            _content.localScale = Vector3.one * Mathf.Max(0.01f, scale);
            _content.anchoredPosition = Vector2.zero;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            _lastHostSize = host.rect.size;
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
    }
}
