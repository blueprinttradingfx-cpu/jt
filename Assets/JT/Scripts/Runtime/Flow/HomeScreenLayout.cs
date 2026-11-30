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

        private RaileyAvatarView _avatar;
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
            if (displayFont == null) displayFont = UiFont.Get();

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

            // A small crown drawn from rounded boxes (no glyph dependency on the font)
            RectTransform crown = CreateRect("Crown", chip);
            Place(crown, 12f, 11f, 20f, 18f);
            Sprite peak = FaceSprites.Box(5f, 11f, 2.5f, Gold);
            AddSprite(crown, "PeakL", 1f, 2f, 5f, 11f, peak);
            AddSprite(crown, "PeakM", 7.5f, 0f, 5f, 11f, peak);
            AddSprite(crown, "PeakR", 14f, 2f, 5f, 11f, peak);
            AddSprite(crown, "Base", 0f, 7f, 20f, 9f, FaceSprites.Box(20f, 9f, 3f, Gold));

            Label("Amount", chip, currency.ToString("N0"), 40f, 0f, 74f, 40f,
                17, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
        }

        private void BuildLogo(RectTransform root)
        {
            Text brand = Label("Brand", root, "Railey's", 20f, 46f, 350f, 28f, 22,
                Hex("8ED4FF"), FontStyle.Bold, TextAnchor.MiddleCenter);
            AddShadow(brand, new Color(0f, 0f, 0f, 0.35f), 2f);
            Text title = Label("Title", root, "<color=#FFFFFF>Jigsaw </color><color=#FFD43B>Blocks</color>",
                12f, 72f, 366f, 58f, 43, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            AddShadow(title, Hex("2A3A9E"), 4f);
            Text subtitle = Label("Subtitle", root, "P U Z Z L E", 20f, 128f, 350f, 22f, 14,
                Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            AddShadow(subtitle, new Color(0f, 0f, 0f, 0.35f), 2f);
        }

        private static void AddShadow(Text text, Color color, float distance)
        {
            Shadow shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = new Vector2(0f, -distance);
        }

        private static Image AddSprite(RectTransform parent, string name, float x, float y,
            float width, float height, Sprite sprite)
        {
            RectTransform rt = CreateRect(name, parent);
            Place(rt, x, y, width, height);
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private void BuildCharacterStage(RectTransform root)
        {
            RectTransform stage = CreateRect("CharacterStage", root);
            Place(stage, 20f, 144f, 350f, 330f);

            AddSprite(stage, "Glow", 20f, 20f, 310f, 310f,
                FaceSprites.Glow(310f, new Color(120f / 255f, 150f / 255f, 1f), 0.28f));
            AddSprite(stage, "SparkleGold", 150f, 6f, 20f, 20f, FaceSprites.Star(20f, Gold));
            AddSprite(stage, "SparkleWhite", 8f, 60f, 14f, 14f, FaceSprites.Star(14f, Color.white));
            AddSprite(stage, "SparkleBlue", 326f, 40f, 16f, 16f, FaceSprites.Star(16f, Hex("8ED4FF")));

            // Railey stands behind the platform, so its lower edge is cut by the platform front
            RectTransform avatarRt = CreateRect("Railey", stage);
            Place(avatarRt, 75f, 80f, 200f, 200f);
            _avatar = avatarRt.gameObject.AddComponent<RaileyAvatarView>();
            _avatar.Build(200f, RaileyMood.Cheer);

            Panel("Platform", stage, 0f, 260f, 350f, 70f, Hex("3A49B0"), Hex("232E86"), 28f);

            // Block-character pals from the design; positions are stage design px
            CreatePal(stage, "CyanPal", 55f, 62f, 36f, Hex("4DC8FF"), true, new Vector2Int(0, 0));
            CreatePal(stage, "PinkPal", 237f, 62f, 36f, Hex("FF79B8"), false, new Vector2Int(0, 0));
            CreatePal(stage, "BluePal", 2f, 118f, 34f, Hex("4F7BFF"), true, new Vector2Int(0, 0), new Vector2Int(0, 1));
            CreatePal(stage, "RedPal", 20f, 214f, 40f, Hex("FF5A5F"), false, new Vector2Int(0, 0));
            CreatePal(stage, "GreenPal", 262f, 188f, 32f, Hex("37D67A"), false, new Vector2Int(1, 0),
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1));
            CreatePal(stage, "YellowPal", 130f, 224f, 30f, Hex("FFD43B"), false, new Vector2Int(0, 0),
                new Vector2Int(0, 0), new Vector2Int(1, 0));
        }

        // A block character: rounded cells, one face, two little arms and feet. Decorative only.
        private void CreatePal(RectTransform parent, string name, float x, float y, float cell,
            Color color, bool excited, Vector2Int faceCell, params Vector2Int[] cells)
        {
            if (cells == null || cells.Length == 0) cells = new[] { Vector2Int.zero };
            int maxX = 0, maxY = 0;
            foreach (Vector2Int c in cells) { maxX = Mathf.Max(maxX, c.x); maxY = Mathf.Max(maxY, c.y); }

            RectTransform root = CreateRect(name, parent);
            Place(root, x, y, (maxX + 1) * cell, (maxY + 1) * cell);
            Color dark = Color.Lerp(color, Hex("14141C"), 0.28f);

            // Limbs sit behind the body so only their tips show
            float limbW = cell * 0.22f, limbH = cell * 0.34f;
            AddSprite(root, "ArmL", -limbW * 0.6f, faceCell.y * cell + cell * 0.45f, limbW, limbH,
                FaceSprites.Box(limbW, limbH, limbW / 2f, dark));
            AddSprite(root, "ArmR", (maxX + 1) * cell - limbW * 0.4f, faceCell.y * cell + cell * 0.45f, limbW, limbH,
                FaceSprites.Box(limbW, limbH, limbW / 2f, dark));
            float footW = cell * 0.26f, footH = cell * 0.22f;
            AddSprite(root, "FootL", cell * 0.22f, (maxY + 1) * cell - footH * 0.2f, footW, footH,
                FaceSprites.Box(footW, footH, footH / 2f, dark));
            AddSprite(root, "FootR", cell * 0.52f, (maxY + 1) * cell - footH * 0.2f, footW, footH,
                FaceSprites.Box(footW, footH, footH / 2f, dark));

            foreach (Vector2Int c in cells)
            {
                Image body = AddSprite(root, "Cell", c.x * cell, c.y * cell, cell, cell, null);
                body.sprite = RoundedCellSpriteFactory.GetSprite();
                body.type = Image.Type.Sliced;
                body.color = color;
            }

            // Face on one cell: two eyes with a highlight, and a smile (open if excited)
            float fx = faceCell.x * cell, fy = faceCell.y * cell;
            float ew = cell * 0.2f, eh = cell * 0.26f;
            Sprite eye = FaceSprites.Eye(ew, eh, Hex("14141C"));
            AddSprite(root, "EyeL", fx + cell * 0.28f, fy + cell * 0.26f, ew, eh, eye);
            AddSprite(root, "EyeR", fx + cell * 0.52f, fy + cell * 0.26f, ew, eh, eye);
            float mw = cell * (excited ? 0.34f : 0.4f), mh = cell * (excited ? 0.22f : 0.14f);
            Sprite mouth = excited
                ? FaceSprites.Mouth(mw, mh, Hex("7A1F2B"), Hex("14141C"), Hex("FF7A98"), true)
                : FaceSprites.Smile(mw, mh, Mathf.Max(2f, cell * 0.06f), Hex("14141C"));
            AddSprite(root, "Mouth", fx + (cell - mw) / 2f, fy + cell * 0.6f, mw, mh, mouth);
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
            BuildNavItem(root, "Ranks", 20f, Hex("4F7BFF"), Hex("2A45B0"), DrawRanksIcon,
                () => RanksPressed?.Invoke());
            BuildNavItem(root, "Shop", 137f, Hex("37D67A"), Hex("1B8C4B"), DrawShopIcon,
                () => ShopPressed?.Invoke());
            BuildNavItem(root, "Settings", 254f, Hex("A56BFF"), Hex("6A36BD"), DrawSettingsIcon,
                () => SettingsPressed?.Invoke());
        }

        private void BuildNavItem(RectTransform root, string title, float x,
            Color face, Color shadow, Action<RectTransform, Color> drawIcon, Action clicked)
        {
            RectTransform tile = Panel(title + "Tile", root, x, 720f, 76f, 76f,
                face, shadow, 24f);
            RectTransform icon = CreateRect("Icon", tile);
            Place(icon, 18f, 18f, 40f, 40f);
            drawIcon(icon, Color.white);
            Label(title + "Label", root, title, x - 8f, 798f, 92f, 24f, 14,
                Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Button button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = tile.GetComponent<Image>();
            button.onClick.AddListener(() => clicked?.Invoke());
        }

        // Three podium bars, in a 40 x 40 box
        private static void DrawRanksIcon(RectTransform icon, Color color)
        {
            AddSprite(icon, "Bar1", 4f, 18f, 9f, 18f, FaceSprites.Box(9f, 18f, 3f, color));
            AddSprite(icon, "Bar2", 15.5f, 6f, 9f, 30f, FaceSprites.Box(9f, 30f, 3f, color));
            AddSprite(icon, "Bar3", 27f, 24f, 9f, 12f, FaceSprites.Box(9f, 12f, 3f, color));
        }

        // A shopping bag: body with an arched handle
        private static void DrawShopIcon(RectTransform icon, Color color)
        {
            AddSprite(icon, "Handle", 12f, 3f, 16f, 14f, FaceSprites.Arch(16f, 14f, 3.5f, color));
            AddSprite(icon, "Body", 6f, 14f, 28f, 23f, FaceSprites.Box(28f, 23f, 6f, color));
        }

        // A gear: ring of teeth around a disc with a hole
        private static void DrawSettingsIcon(RectTransform icon, Color color)
        {
            Sprite tooth = FaceSprites.Box(8f, 40f, 3f, color);
            for (int i = 0; i < 4; i++)
            {
                Image t = AddSprite(icon, "Tooth" + i, 16f, 0f, 8f, 40f, tooth);
                // Rotate about the icon centre, not the top-left corner Place() uses
                t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                t.rectTransform.anchoredPosition = new Vector2(20f, -20f);
                t.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
            }
            AddSprite(icon, "Disc", 6f, 6f, 28f, 28f, FaceSprites.Ellipse(28f, 28f, color));
            AddSprite(icon, "Hole", 14f, 14f, 12f, 12f, FaceSprites.Ellipse(12f, 12f, Hex("A56BFF")));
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
                RectTransform backgroundRect = CreateRect(name + "Background", rt);
                Stretch(backgroundRect);
                Image bg = backgroundRect.gameObject.AddComponent<Image>();
                bg.color = background.Value;
                bg.raycastTarget = false;
            }

            RectTransform textRect = CreateRect(name + "Text", rt);
            Stretch(textRect);
            Text text = textRect.gameObject.AddComponent<Text>();
            text.font = displayFont;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = true;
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
