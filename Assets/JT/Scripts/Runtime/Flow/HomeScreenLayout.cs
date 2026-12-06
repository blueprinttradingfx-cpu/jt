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

        // Light theme (see ai/design/level-mode-screens/Home.dc.html)
        private static readonly Color Ink = Hex("4A2A1A");
        private static readonly Color Soft = Hex("7A5238");
        private static readonly Color Orange = Hex("FF8A3D");
        private static readonly Color Edge = Hex("D9A877");
        private static readonly Color Gold = Hex("FFD43B");

        private void Awake()
        {
            Build();
        }

        private void Update()
        {
            if (_content != null)
            {
                RectTransform safeArea = _content.parent as RectTransform;
                Rect hostRect = safeArea != null ? safeArea.rect : ((RectTransform)transform).rect;
                Vector2Int size = new Vector2Int(Screen.width, Screen.height);
                if (size != _lastScreenSize || hostRect.size != _lastHostSize)
                    FitContent();
            }
        }

        private void Start()
        {
            Canvas.ForceUpdateCanvases();
            FitContent();
        }

        public void SetCurrency(int amount)
        {
            currency = Mathf.Max(0, amount);
            Text label = transform.Find("SafeAreaRoot/Content/CurrencyChip/Amount")?.GetComponentInChildren<Text>();
            if (label != null) LocalizedUiText.BindFormat(label, "{0:N0}", currency);
        }

        public void SetDailyProgress(DateTime utcDate, int placed, int total)
        {
            DateTime date = DailyCalendarDateUtility.NormalizeUtcDate(utcDate);
            int safePlaced = Mathf.Clamp(placed, 0, Mathf.Max(0, total));
            int safeTotal = Mathf.Max(0, total);
            Text month = transform.Find("SafeAreaRoot/Content/DailyCard/Date/Month")?.GetComponentInChildren<Text>();
            Text day = transform.Find("SafeAreaRoot/Content/DailyCard/Date/Day")?.GetComponentInChildren<Text>();
            if (month != null) LocalizedUiText.Bind(month, date.ToString("MMM").ToUpperInvariant());
            if (day != null) LocalizedUiText.Bind(day, date.Day.ToString());
            dailyProgress = UiTextCatalog.Format("{0}/{1}", safePlaced, safeTotal);
            Text label = transform.Find("SafeAreaRoot/Content/DailyCard/ProgressPill/Progress")?.GetComponentInChildren<Text>();
            if (label != null) LocalizedUiText.BindFormat(label, "{0}/{1}", safePlaced, safeTotal);
        }

        public void Build()
        {
            if (_built) return;
            _built = true;

            RectTransform host = (RectTransform)transform;
            Image background = MakeImage("Background", host, Hex("8A5A36"), Vector2.zero,
                new Vector2(DesignWidth, DesignHeight), false);
            Stretch(background.rectTransform);
            // Warm wood floor, shared with the gameplay screen.
            background.sprite = CozySprites.WoodFloor();
            background.type = Image.Type.Tiled;
            background.color = Color.white;

            // Window light at the top and warm shade at the bottom
            Image glow = MakeImage("TopGlow", host, new Color(1f, 0.96f, 0.88f, 1f), Vector2.zero,
                new Vector2(DesignWidth, DesignHeight), false);
            glow.sprite = FaceSprites.Fade(true, Color.white);
            glow.rectTransform.anchorMin = new Vector2(0f, 0.4f);
            glow.rectTransform.anchorMax = Vector2.one;
            glow.rectTransform.offsetMin = glow.rectTransform.offsetMax = Vector2.zero;
            Image shade = MakeImage("BottomShade", host, Hex("D9A877"), Vector2.zero,
                new Vector2(DesignWidth, DesignHeight), false);
            shade.sprite = FaceSprites.Fade(false, Color.white);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = new Vector2(1f, 0.55f);
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;


            RectTransform safeAreaRoot = CreateRect("SafeAreaRoot", host);
            safeAreaRoot.gameObject.AddComponent<SafeAreaFitter>();
            _content = CreateRect("Content", safeAreaRoot);
            _content.anchorMin = _content.anchorMax = _content.pivot = new Vector2(0.5f, 0.5f);
            _content.sizeDelta = new Vector2(DesignWidth, DesignHeight);
            FitContent();

            // Keep the decorative grid behind every interactive Home element.
            BuildGridOverlay(_content);
            BuildCurrency(_content);
            BuildLogo(_content);
            BuildCharacterStage(_content);
            BuildDailyCard(_content);
            BuildPlayButton(_content);
            BuildNavigation(_content);
        }

        private void BuildGridOverlay(RectTransform parent)
        {
            // Subtle 44 px white grid from Home.dc.html; it stays behind all content.
            RectTransform grid = CreateRect("GridOverlay", parent);
            Stretch(grid);
            Color lineColor = new Color(1f, 1f, 1f, 0.18f);
            Sprite vertical = FaceSprites.Box(1f, DesignHeight, 0.5f, lineColor);
            Sprite horizontal = FaceSprites.Box(DesignWidth, 1f, 0.5f, lineColor);

            for (float x = 0f; x <= DesignWidth; x += 44f)
            {
                RectTransform line = CreateRect("VerticalLine", grid);
                Place(line, x, 0f, 1f, DesignHeight);
                Image image = line.gameObject.AddComponent<Image>();
                image.sprite = vertical;
                image.raycastTarget = false;
            }

            for (float y = 0f; y <= DesignHeight; y += 44f)
            {
                RectTransform line = CreateRect("HorizontalLine", grid);
                Place(line, 0f, y, DesignWidth, 1f);
                Image image = line.gameObject.AddComponent<Image>();
                image.sprite = horizontal;
                image.raycastTarget = false;
            }
        }

        private void BuildCurrency(RectTransform root)
        {
            // Cocoa pill, pushed right to the screen margin (design: right 10px).
            RectTransform chip = Panel("CurrencyChip", root, 262f, 24f, 118f, 40f,
                Hex("5E3A28"), Hex("3F2417"), 20f);
            AddSprite(chip, "CoinRim", 9f, 9f, 22f, 22f, FaceSprites.Ellipse(22f, 22f, Hex("C58E00")));
            AddSprite(chip, "CoinFace", 10.5f, 10.5f, 19f, 19f, FaceSprites.Ellipse(19f, 19f, Gold));
            AddSprite(chip, "CoinInnerRim", 14f, 14f, 12f, 12f, FaceSprites.Ellipse(12f, 12f, Hex("C58E00")));
            AddSprite(chip, "CoinInner", 15.2f, 15.2f, 9.6f, 9.6f, FaceSprites.Ellipse(9.6f, 9.6f, Hex("FFE066")));
            Label("Amount", chip, "—", 40f, 0f, 72f, 40f,
                17, Hex("FFF1DC"), FontStyle.Bold, TextAnchor.MiddleLeft);
        }

        private void BuildLogo(RectTransform root)
        {
            Text brand = Label("Brand", root, "Railey's", 20f, 52f, 350f, 28f, 24,
                Hex("FFF3DE"), FontStyle.Bold, TextAnchor.MiddleCenter);
            AddShadow(brand, Hex("7A3A0C"), 2f);

            // Block Pals style title: chunky letters with a stacked, hard-edged extrusion.
            Text jiga = Label("Title", root, "Jiga", 4f, 76f, 186f, 82f, 66,
                Hex("FFF3DE"), FontStyle.Bold, TextAnchor.MiddleRight);
            AddExtrusion(jiga, Hex("5B2E14"), 8);
            Text cats = Label("TitleCats", root, "Cats", 206f, 76f, 186f, 82f, 66,
                Hex("2FD3BE"), FontStyle.Bold, TextAnchor.MiddleLeft);
            AddExtrusion(cats, Hex("0B6E64"), 8);

            // PUZZLE as a cocoa tab
            RectTransform tab = Panel("PuzzleTab", root, 125f, 164f, 140f, 26f, Hex("5E3A28"), Hex("3F2417"), 8f);
            Label("Text", tab, "P U Z Z L E", 0f, 0f, 140f, 26f, 13,
                Hex("FFE9C9"), FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        // Deepest copy first so nearer copies draw on top of it.
        private static void AddExtrusion(Text text, Color color, int depth)
        {
            AddShadow(text, new Color(0.27f, 0.12f, 0.04f, 0.28f), depth + 5f);
            for (int i = depth; i >= 1; i--) AddShadow(text, color, i);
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

        // Railey in the middle with the mascot cat and four friends peeking over a wooden platform.
        // The cats are separate characters, not puzzle blocks. No grid.
        private void BuildCharacterStage(RectTransform root)
        {
            RectTransform stage = CreateRect("CharacterStage", root);
            Place(stage, 0f, 0f, DesignWidth, DesignHeight);

            // Back to front: cream behind Railey's head, Railey, side cats, then the platform on top.
            AddCat(stage, "CreamCat", 153f, 210f, 84f, 5);
            RectTransform avatarRt = CreateRect("Railey", stage);
            Place(avatarRt, 100f, 266f, 190f, 190f);
            RaileyAvatarView railey = avatarRt.gameObject.AddComponent<RaileyAvatarView>();
            railey.Build(190f);
            AddCat(stage, "BrownCat", 8f, 270f, 94f, 1);
            AddCat(stage, "OrangeCat", 288f, 270f, 94f, 0);
            AddCat(stage, "GrayCat", 12f, 360f, 102f, 2);
            AddCat(stage, "BlackCat", 276f, 360f, 102f, 3);

            // Wooden platform they peek over: brown face with a light top edge and a dark lip.
            AddSprite(stage, "PlatformShadow", 20f, 449f, 350f, 60f,
                CozySprites.Face(350f, 60f, 28f, Hex("5E2F17"), Hex("5E2F17"), 0f, 0f));
            AddSprite(stage, "Platform", 20f, 442f, 350f, 60f,
                CozySprites.Face(350f, 60f, 28f, Hex("B8683A"), Hex("8F4A27"), 4f, 0.28f));

            AddSparkle(stage, "s", 52f, 214f, 18f, Gold);
            AddSparkle(stage, "s", 322f, 206f, 14f, Hex("FFF3DE"));
            AddSparkle(stage, "s", 30f, 286f, 12f, Hex("FFF3DE"));
            AddSparkle(stage, "s", 340f, 288f, 18f, Gold);
        }

        private static void AddCat(RectTransform stage, string name, float x, float y, float size, int furIndex)
        {
            RectTransform rt = CreateRect(name, stage);
            Place(rt, x, y, size, size);
            MascotCatView cat = rt.gameObject.AddComponent<MascotCatView>();
            cat.Build(size, furIndex);
            cat.EnableTouch();
        }

        private static void AddSparkle(RectTransform stage, string unused, float x, float y, float size, Color color)
        {
            AddSprite(stage, "Sparkle", x, y, size, size, FaceSprites.Star(size, color));
        }

        private void BuildDailyCard(RectTransform root)
        {
            // Dark cocoa card with a cream date tile, so it stands out from the wood floor.
            RectTransform card = Panel("DailyCard", root, 20f, 530f, 350f, 86f,
                Hex("5E3A28"), Hex("3F2417"), 24f);
            RectTransform date = Panel("Date", card, 16f, 11f, 58f, 64f,
                Hex("FFF3DE"), Hex("CDB391"), 12f);
            date.GetComponent<Image>().raycastTarget = false;
            DateTime today = DateTime.UtcNow.Date;
            Label("Month", date, today.ToString("MMM").ToUpperInvariant(),
                0f, 0f, 58f, 22f, 12, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter,
                Hex("E8505B"));
            Label("Day", date, today.Day.ToString(), 0f, 22f, 58f, 42f, 27,
                Hex("3F2417"), FontStyle.Bold, TextAnchor.MiddleCenter);

            Label("Title", card, "Daily challenge", 88f, 12f, 170f, 30f, 20,
                Hex("FFF1DC"), FontStyle.Bold, TextAnchor.MiddleLeft);
            Label("Description", card, "Same cats for everyone", 88f, 41f,
                190f, 24f, 12, Hex("E7C7A0"), FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform progress = Panel("ProgressPill", card, 270f, 26f, 68f, 34f,
                Gold, Hex("C58E00"), 18f);
            Label("Progress", progress, dailyProgress, 0f, 0f, 68f, 34f, 14,
                Hex("2A2200"), FontStyle.Bold, TextAnchor.MiddleCenter);

            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card.GetComponent<Image>();
            button.onClick.AddListener(() => UiEventDispatcher.Raise(DailyPressed, this));
        }

        private void BuildPlayButton(RectTransform root)
        {
            float ambientPad;
            Sprite ambient = CozySprites.Soft(350f, 78f, 28f, 20f, new Color(0.03f, 0.2f, 0.18f, 0.35f), out ambientPad);
            AddSprite(root, "PlayAmbient", 20f - ambientPad, 636f + 14f - ambientPad,
                350f + (2f * ambientPad), 78f + (2f * ambientPad), ambient).raycastTarget = false;
            RectTransform play = Panel("PlayButton", root, 20f, 636f, 350f, 78f,
                Hex("1FB8A6"), Hex("0E6F66"), 28f);
            Label("Text", play, "PLAY", 0f, 0f, 350f, 78f, 37,
                Hex("08352F"), FontStyle.Bold, TextAnchor.MiddleCenter);
            Button button = play.gameObject.AddComponent<Button>();
            button.targetGraphic = play.GetComponent<Image>();
            button.onClick.AddListener(() => UiEventDispatcher.Raise(PlayPressed, this));
        }

        private void BuildNavigation(RectTransform root)
        {
            BuildNavItem(root, "Ranks", 40f, Hex("FFD35C"), Hex("FFB81F"), Hex("B97C00"),
                CozyIcons.Trophy(Color.white), () => UiEventDispatcher.Raise(RanksPressed, this));
            BuildNavItem(root, "Shop", 161f, Hex("FF93B4"), Hex("FF6B97"), Hex("B83E6A"),
                CozyIcons.Bag(Color.white, Hex("FF6B97")), () => UiEventDispatcher.Raise(ShopPressed, this));
            BuildNavItem(root, "Settings", 282f, Hex("B3A6FF"), Hex("8B79F0"), Hex("5446B8"),
                CozyIcons.Gear(Color.white, Hex("8B79F0")), () => UiEventDispatcher.Raise(SettingsPressed, this));
        }

        // Rounded-square navigation buttons: gradient face with a top highlight, a darker lip,
        // a soft shadow and a white vector icon.
        private void BuildNavItem(RectTransform root, string title, float x, Color faceTop, Color faceBottom,
            Color lip, Sprite iconSprite, Action clicked)
        {
            const float size = 68f, top = 736f, radius = 24f;
            float ambientPad;
            Sprite ambient = CozySprites.Soft(size, size, radius, 10f, new Color(0.25f, 0.14f, 0.09f, 0.3f), out ambientPad);
            AddSprite(root, title + "Ambient", x - ambientPad, top + 10f - ambientPad,
                size + (2f * ambientPad), size + (2f * ambientPad), ambient);
            AddSprite(root, title + "Shadow", x, top + 6f, size, size,
                CozySprites.Face(size, size, radius, lip, lip, 0f, 0f));
            Image tile = AddSprite(root, title + "Tile", x, top, size, size,
                CozySprites.Face(size, size, radius, faceTop, faceBottom, 3f, 0.45f));
            tile.raycastTarget = true;
            AddSprite(tile.rectTransform, "Icon", 15f, 15f, 38f, 38f, iconSprite);
            Label(title + "Label", root, title, x - 14f, 812f, 96f, 22f, 14,
                Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            Button button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = tile;
            button.onClick.AddListener(() => clicked?.Invoke());
        }

        private RectTransform Panel(string name, RectTransform parent, float x, float y,
            float width, float height, Color face, Color shadow, float radius)
        {
            // Block Pals layering: a flat darker copy 5px below (the lip), then the face with a
            // light band along its top edge. Both are baked at their exact size.
            RectTransform shadowRt = CreateRect(name + "Shadow", parent);
            Place(shadowRt, x, y + 5f, width, height);
            Image shadowImage = shadowRt.gameObject.AddComponent<Image>();
            shadowImage.sprite = CozySprites.Face(width, height, radius, shadow, shadow, 0f, 0f);
            shadowImage.type = Image.Type.Simple;
            shadowImage.raycastTarget = false;

            RectTransform rt = CreateRect(name, parent);
            Place(rt, x, y, width, height);
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = CozySprites.Face(width, height, radius, Color.Lerp(face, Color.white, 0.14f), face, 3f, 0.4f);
            image.type = Image.Type.Simple;
            image.color = Color.white;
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
            UiFont.Apply(text, displayFont, style);
            LocalizedUiText.Bind(text, value);
            text.fontSize = size;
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
            RectTransform host = _content.parent as RectTransform;
            if (host == null) host = (RectTransform)transform;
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
