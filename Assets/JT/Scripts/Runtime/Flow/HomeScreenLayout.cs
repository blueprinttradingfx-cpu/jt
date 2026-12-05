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

        private MascotCatView _avatar;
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
            RectTransform chip = Panel("CurrencyChip", root, 250f, 24f, 120f, 40f,
                Color.white, Edge, 20f);
            AddSprite(chip, "PieceIcon", 6f, 5f, 28f, 28f, FaceSprites.Jigsaw(20f, 1, 1, -1, 0, Orange));
            Label("Amount", chip, "—", 40f, 0f, 74f, 40f,
                17, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
        }

        private void BuildLogo(RectTransform root)
        {
            Text brand = Label("Brand", root, "Railey's", 20f, 46f, 350f, 28f, 22,
                Hex("E8731C"), FontStyle.Bold, TextAnchor.MiddleCenter);
            AddShadow(brand, new Color(1f, 1f, 1f, 0.8f), 2f);
            Text title = Label("Title", root, "<color=#4A2A1A>Jiga </color><color=#FF8A3D>Cats</color>",
                12f, 72f, 366f, 58f, 43, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            AddShadow(title, Color.white, 4f);

            // PUZZLE as an orange tab
            RectTransform tab = Panel("PuzzleTab", root, 130f, 133f, 130f, 26f, Orange, Hex("B9500F"), 8f);
            Label("Text", tab, "P U Z Z L E", 0f, 0f, 130f, 26f, 13,
                Hex("3A1A00"), FontStyle.Bold, TextAnchor.MiddleCenter);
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

        // Railey in his puzzle cap, peeking over a freestyle cluster of faced blocks. No grid.
        private void BuildCharacterStage(RectTransform root)
        {
            RectTransform stage = CreateRect("CharacterStage", root);
            Place(stage, 0f, 0f, DesignWidth, DesignHeight);

            AddSprite(stage, "Glow", 45f, 200f, 300f, 300f,
                FaceSprites.Glow(300f, Color.white, 0.75f));

            // Pink rug under the cats, with the mascot peeking over its top-right corner.
            RectTransform rug = CreateRect("Rug", stage);
            Place(rug, 76f, 262f, 238f, 250f);
            AddSprite(rug, "RugShadow", 0f, 8f, 238f, 250f, CozySprites.Slice(26, Hex("C65F82"), Hex("C65F82"), 0)).type = Image.Type.Sliced;
            AddSprite(rug, "RugBody", 0f, 0f, 238f, 250f, CozySprites.Slice(26, Hex("F5A3B8"), Hex("EC86A3"), 4)).type = Image.Type.Sliced;
            AddSprite(rug, "RugTrim", 7f, 7f, 224f, 236f, CozySprites.Slice(20, new Color(1f, 0.93f, 0.95f, 0.28f), new Color(1f, 0.93f, 0.95f, 1f), 3)).type = Image.Type.Sliced;
            CozyProps.Yarn(_content, 17f, 676f, 58f);
            CozyProps.Flower(_content, 302f, 664f);

            RectTransform avatarRt = CreateRect("Railey", stage);
            Place(avatarRt, 226f, 168f, 100f, 100f);
            // The orange cat peeks over the block cluster and runs its mood loop.
            _avatar = avatarRt.gameObject.AddComponent<MascotCatView>();
            _avatar.Build(100f);

            // 4 x 4 cluster: cell 48 at (96, 281). Each piece: origin cell, its cells and the face cell.
            const float cell = 48f, ox = 97f, oy = 275f;
            CreatePal(stage, "OrangePal", ox, oy, cell, CozyPalette.Fur(0).Body, false, new Vector2Int(1, 0),
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1));
            CreatePal(stage, "CyanPal", ox + 2 * cell, oy, cell, CozyPalette.Fur(2).Body, false, new Vector2Int(1, 0),
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1));
            CreatePal(stage, "PurplePal", ox + cell, oy + cell, cell, CozyPalette.Fur(4).Body, false, new Vector2Int(1, 0),
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1));
            CreatePal(stage, "GreenPal", ox, oy + 2 * cell, cell, CozyPalette.Fur(1).Body, false, new Vector2Int(1, 0),
                new Vector2Int(0, 0), new Vector2Int(1, 0));
            CreatePal(stage, "BluePal", ox + 3 * cell, oy + 2 * cell, cell, CozyPalette.Fur(3).Body, false, new Vector2Int(0, 1),
                new Vector2Int(0, 0), new Vector2Int(0, 1));
            CreatePal(stage, "PinkPal", ox + cell, oy + 3 * cell, cell, CozyPalette.Fur(5).Body, true, new Vector2Int(0, 0),
                new Vector2Int(0, 0), new Vector2Int(1, 0));
        }

        // Teal cap with an orange jigsaw badge, drawn over Railey's head (design: JigsawMascot)
        private static void BuildCap(RectTransform parent, float x, float y, float width)
        {
            float h = width * 0.6f;
            RectTransform cap = CreateRect("PuzzleCap", parent);
            Place(cap, x, y, width, h);
            RectTransform clip = CreateRect("Clip", cap);
            Place(clip, 0f, 0f, width, h * 0.8f);
            clip.gameObject.AddComponent<RectMask2D>();
            AddSprite(clip, "Dome", 0f, 0f, width, width * 0.95f,
                FaceSprites.Ellipse(width, width * 0.95f, Hex("98592C")));
            AddSprite(cap, "Band", -width * 0.01f, h * 0.76f, width * 1.02f, h * 0.2f,
                FaceSprites.Box(width * 1.02f, h * 0.2f, h * 0.1f, Hex("4A2A1A")));
            float badge = width * 0.3f;
            AddSprite(cap, "Badge", width * 0.5f - badge * 0.7f, h * 0.1f, badge * 1.4f, badge * 1.4f,
                FaceSprites.Jigsaw(badge, 1, 1, -1, 0, Orange));
        }

        // A block character: rounded cells fused into one piece, one face, two little arms and feet.
        // Decorative only. The face cell and cells are relative to the piece's origin.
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

            // Two passes: a darker underside, then the face colour. Joints between cells of one
            // piece are filled with square connectors so the piece reads as a single block.
            for (int pass = 0; pass < 2; pass++)
            {
                Color fill = pass == 0 ? dark : color;
                float dy = pass == 0 ? 4f : 0f;
                Sprite round = FaceSprites.Box(cell, cell, cell * 0.24f, fill);
                Sprite square = FaceSprites.Box(cell, cell, 0.01f, fill);
                foreach (Vector2Int c in cells)
                    AddSprite(root, "Cell", c.x * cell, c.y * cell + dy, cell, cell, round);
                foreach (Vector2Int a in cells)
                    foreach (Vector2Int b in cells)
                    {
                        if (b.x == a.x + 1 && b.y == a.y)
                            AddSprite(root, "JoinH", a.x * cell + cell / 2f, a.y * cell + dy, cell, cell, square);
                        else if (b.y == a.y + 1 && b.x == a.x)
                            AddSprite(root, "JoinV", a.x * cell, a.y * cell + cell / 2f + dy, cell, cell, square);
                    }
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
            RectTransform card = Panel("DailyCard", root, 20f, 496f, 350f, 92f,
                Color.white, Edge, 24f);
            RectTransform date = Panel("Date", card, 16f, 14f, 58f, 64f,
                Color.white, Hex("F3E3C8"), 12f);
            date.GetComponent<Image>().raycastTarget = false;
            DateTime today = DateTime.UtcNow.Date;
            Label("Month", date, today.ToString("MMM").ToUpperInvariant(),
                0f, 0f, 58f, 22f, 12, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter,
                Hex("FF5C7A"));
            Label("Day", date, today.Day.ToString(), 0f, 22f, 58f, 42f, 27,
                Hex("1B1F3B"), FontStyle.Bold, TextAnchor.MiddleCenter);

            Label("Title", card, "Daily challenge", 88f, 15f, 160f, 30f, 20,
                Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            Label("Description", card, "Same cats for everyone", 88f, 44f,
                190f, 24f, 12, Soft, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform progress = Panel("ProgressPill", card, 270f, 27f, 68f, 34f,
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
            Sprite ambient = CozySprites.Soft(350f, 78f, 28f, 20f, new Color(0.3f, 0.15f, 0.05f, 0.35f), out ambientPad);
            AddSprite(root, "PlayAmbient", 20f - ambientPad, 604f + 14f - ambientPad,
                350f + (2f * ambientPad), 78f + (2f * ambientPad), ambient).raycastTarget = false;
            RectTransform play = Panel("PlayButton", root, 20f, 604f, 350f, 78f,
                Hex("FF8E3A"), Hex("A84A10"), 28f);
            Label("Text", play, "PLAY", 0f, 0f, 350f, 78f, 37,
                Hex("3A1A00"), FontStyle.Bold, TextAnchor.MiddleCenter);
            Button button = play.gameObject.AddComponent<Button>();
            button.targetGraphic = play.GetComponent<Image>();
            button.onClick.AddListener(() => UiEventDispatcher.Raise(PlayPressed, this));
        }

        private void BuildNavigation(RectTransform root)
        {
            BuildNavItem(root, "Ranks", 40f, Hex("FFD43B"), Hex("C58E00"), DrawRanksIcon,
                () => UiEventDispatcher.Raise(RanksPressed, this));
            BuildNavItem(root, "Shop", 163f, Hex("FF9AAE"), Hex("B8506A"), DrawShopIcon,
                () => UiEventDispatcher.Raise(ShopPressed, this));
            BuildNavItem(root, "Settings", 286f, Hex("9AD7D9"), Hex("4FA3AE"), DrawSettingsIcon,
                () => UiEventDispatcher.Raise(SettingsPressed, this));
        }

        // Round, chunky navigation buttons with a darker lip and a brown icon.
        private void BuildNavItem(RectTransform root, string title, float x, Color face, Color shadow,
            Action<RectTransform, Color> drawIcon, Action clicked)
        {
            const float size = 64f, top = 730f;
            float ambientPad;
            Sprite ambient = CozySprites.Soft(size, size, size / 2f, 10f, new Color(0.3f, 0.15f, 0.05f, 0.3f), out ambientPad);
            Image ambientImage = AddSprite(root, title + "Ambient", x - ambientPad, top + 8f - ambientPad,
                size + (2f * ambientPad), size + (2f * ambientPad), ambient);
            ambientImage.raycastTarget = false;
            AddSprite(root, title + "Shadow", x, top + 5f, size, size, CozySprites.Face(size, size, size / 2f, shadow, shadow, 0f, 0f));
            Image tile = AddSprite(root, title + "Tile", x, top, size, size,
                CozySprites.Face(size, size, size / 2f, Color.Lerp(face, Color.white, 0.18f), face, 3f, 0.4f));
            tile.raycastTarget = true;
            RectTransform icon = CreateRect("Icon", tile.rectTransform);
            Place(icon, 12f, 12f, 40f, 40f);
            drawIcon(icon, Hex("4A2A1A"));
            Label(title + "Label", root, title, x - 14f, 798f, 92f, 24f, 14,
                Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            Button button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = tile;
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
            AddSprite(icon, "Hole", 14f, 14f, 12f, 12f, FaceSprites.Ellipse(12f, 12f, Hex("7B6CF6")));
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
