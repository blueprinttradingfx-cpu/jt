using System;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Presentation;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Shared runtime composition for secondary destinations. These screens are
    /// presentation scaffolds; no daily-run, leaderboard, inventory, or settings
    /// persistence service is implied by the visible UI.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SecondaryScreenLayout : MonoBehaviour
    {
        public enum ScreenKind { Daily, Ranks, Shop, Settings }

        private const float DesignWidth = 390f;
        private const float DesignHeight = 844f;

        [SerializeField] private ScreenKind screenKind;
        [SerializeField] private Font displayFont;

        public event Action BackPressed;
        public event Action RemoveAdsPressed;

        private bool _built;
        private RectTransform _content;
        private Vector2Int _lastScreenSize;
        private Vector2 _lastHostSize;

        private static readonly Color Navy = Hex("0B0F3A");
        private static readonly Color Indigo = Hex("2C3A9E");
        private static readonly Color Card = Hex("232C6E");
        private static readonly Color Muted = Hex("C8D0FF");
        private static readonly Color Gold = Hex("FFD43B");

        public void Configure(ScreenKind kind)
        {
            if (_built) return;
            screenKind = kind;
        }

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
                displayFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            Image background = MakeImage("Background", host, screenKind == ScreenKind.Settings ? new Color(0.02f, 0.03f, 0.12f, 0.76f) : Navy, screenKind == ScreenKind.Settings);
            Stretch(background.rectTransform);
            Image glow = MakeImage("TopGlow", host, screenKind == ScreenKind.Settings ? new Color(0.16f, 0.22f, 0.62f, 0f) : new Color(0.16f, 0.22f, 0.62f, 0.85f), false);
            glow.rectTransform.anchorMin = new Vector2(0f, 0.55f);
            glow.rectTransform.anchorMax = Vector2.one;
            glow.rectTransform.offsetMin = Vector2.zero;
            glow.rectTransform.offsetMax = Vector2.zero;

            _content = CreateRect("Content", host);
            _content.anchorMin = _content.anchorMax = _content.pivot = new Vector2(0.5f, 0.5f);
            _content.sizeDelta = new Vector2(DesignWidth, DesignHeight);
            FitContent();

            BuildHeader(_content);
            switch (screenKind)
            {
                case ScreenKind.Daily: BuildDaily(_content); break;
                case ScreenKind.Ranks: BuildRanks(_content); break;
                case ScreenKind.Shop: BuildShop(_content); break;
                case ScreenKind.Settings: BuildSettings(_content); break;
            }
        }

        private void BuildHeader(RectTransform root)
        {
            RectTransform back = Panel("BackButton", root, 20f, 27f, 50f, 50f,
                Hex("2E3A93"), Hex("1A2260"));
            Label("Glyph", back, "‹", 0f, 0f, 50f, 50f, 34, Color.white,
                FontStyle.Bold, TextAnchor.MiddleCenter);
            Button button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back.GetComponent<Image>();
            button.onClick.AddListener(() => BackPressed?.Invoke());

            string title = screenKind == ScreenKind.Daily ? "Daily challenge" :
                screenKind == ScreenKind.Ranks ? "Ranks" :
                screenKind == ScreenKind.Shop ? "Shop" : "Settings";
            Label("Title", root, title, 84f, 27f, 270f, 50f, 29,
                Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);

            RectTransform currency = Panel("CurrencyChip", root, 248f, 90f, 122f, 38f,
                Hex("1A2259"), Hex("10163F"));
            Label("Coin", currency, "●", 8f, 0f, 28f, 38f, 15, Gold,
                FontStyle.Bold, TextAnchor.MiddleCenter);
            Label("Amount", currency, "—", 38f, 0f, 74f, 38f, 17, Color.white,
                FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private void BuildDaily(RectTransform root)
        {
            Label("Month", root, DateTime.Now.ToString("MMMM"), 20f, 145f, 350f, 38f,
                26, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);

            string[] weekdays = { "S", "M", "T", "W", "T", "F", "S" };
            for (int i = 0; i < weekdays.Length; i++)
                Label("Weekday" + i, root, weekdays[i], 22f + i * 49f, 184f, 44f, 28f,
                    14, Muted, FontStyle.Bold, TextAnchor.MiddleCenter);

            DateTime today = DateTime.Now.Date;
            int days = DateTime.DaysInMonth(today.Year, today.Month);
            int offset = (int)new DateTime(today.Year, today.Month, 1).DayOfWeek;
            for (int day = 1; day <= days; day++)
            {
                int index = offset + day - 1;
                int col = index % 7;
                int row = index / 7;
                Color face = day == today.Day ? Gold : day < today.Day ? Hex("2FC46C") : Card;
                Color ink = day == today.Day || day < today.Day ? Hex("14204A") : Muted;
                RectTransform tile = Panel("Day" + day, root, 22f + col * 49f,
                    216f + row * 47f, 44f, 40f, face, day == today.Day ? Hex("A8780A") : Hex("151D5A"));
                Label("Number", tile, day.ToString(), 0f, 0f, 44f, 40f, 15,
                    ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            }

            Panel("StreakCard", root, 20f, 510f, 350f, 108f, Indigo, Hex("11175A"));
            Label("StreakTitle", root, "Daily streak", 40f, 525f, 310f, 30f, 21,
                Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            Label("StreakMessage", root, "Daily challenges are not active yet.", 40f, 559f,
                310f, 42f, 14, Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
            DisabledAction(root, "DailyUnavailable", "COMING SOON", 45f, 650f, 300f, 56f);
            Label("Footnote", root, "A shared daily puzzle requires a date-based challenge service.", 28f,
                718f, 334f, 44f, 12, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void BuildRanks(RectTransform root)
        {
            RectTransform tabs = Panel("RankTabs", root, 60f, 150f, 270f, 44f,
                Hex("161C5C"), Hex("0B103F"));
            Label("Today", tabs, "TODAY", 0f, 0f, 135f, 44f, 14, Color.white,
                FontStyle.Bold, TextAnchor.MiddleCenter);
            Label("AllTime", tabs, "ALL TIME", 135f, 0f, 135f, 44f, 14, Muted,
                FontStyle.Bold, TextAnchor.MiddleCenter);

            Panel("EmptyState", root, 24f, 220f, 342f, 300f, Card, Hex("151D5A"));
            Label("Trophy", root, "★", 40f, 260f, 310f, 76f, 58, Gold,
                FontStyle.Bold, TextAnchor.MiddleCenter);
            Label("Heading", root, "Leaderboards coming soon", 42f, 346f, 306f, 42f,
                21, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Label("Message", root, "Rankings will appear when online scores and player identities are connected.",
                52f, 395f, 286f, 82f, 14, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            Label("NoFakeScores", root, "No sample or fabricated player scores are shown.", 30f,
                530f, 330f, 44f, 13, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void BuildShop(RectTransform root)
        {
            BuildShopItem(root, "Swap", "Shuffle the tray", "—", 160f, Hex("FF9A4D"), Hex("A94E22"));
            BuildShopItem(root, "Bomb", "Clear a 3 × 3 area", "—", 278f, Hex("6DA9FF"), Hex("2A56B0"));
            BuildShopItem(root, "Hints ×5", "Show a good move", "—", 396f, Hex("6FE9A0"), Hex("1B8C4B"));

            RectTransform remove = Panel("RemoveAdsCard", root, 20f, 540f, 350f, 112f,
                Indigo, Hex("11175A"));
            Label("RemoveAdsTitle", remove, "Remove ads", 18f, 14f, 210f, 34f, 20,
                Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            Label("RemoveAdsSubtitle", remove, "One-time purchase", 18f, 52f, 210f, 30f, 13,
                Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform action = Panel("OpenRemoveAds", remove, 230f, 26f, 100f, 52f,
                Hex("7FB4FF"), Hex("2A56B0"));
            Label("OpenLabel", action, "VIEW", 0f, 0f, 100f, 52f, 16,
                Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Button button = action.gameObject.AddComponent<Button>();
            button.targetGraphic = action.GetComponent<Image>();
            button.onClick.AddListener(() => RemoveAdsPressed?.Invoke());

            Label("ShopNotice", root, "Items are visual placeholders; no inventory or purchase is connected.",
                28f, 680f, 334f, 54f, 12, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void BuildShopItem(RectTransform root, string title, string description,
            string price, float y, Color face, Color shadow)
        {
            RectTransform card = Panel(title.Replace(" ", "") + "Card", root, 20f, y, 350f, 96f,
                Card, Hex("151D5A"));
            RectTransform icon = Panel("Icon", card, 14f, 16f, 62f, 62f, face, shadow);
            Label("Symbol", icon, title == "Swap" ? "↔" : title == "Bomb" ? "✹" : "?", 0f, 0f,
                62f, 62f, 28, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Label("Name", card, title, 90f, 12f, 150f, 34f, 19, Color.white,
                FontStyle.Bold, TextAnchor.MiddleLeft);
            Label("Description", card, description, 90f, 48f, 170f, 26f, 12, Muted,
                FontStyle.Normal, TextAnchor.MiddleLeft);
            Label("Price", card, price, 265f, 25f, 70f, 42f, 16, Gold,
                FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private void BuildSettings(RectTransform root)
        {
            Panel("SettingsCard", root, 20f, 170f, 350f, 340f, Card, Hex("151D5A"));
            Label("Sound", root, "Sound", 48f, 206f, 220f, 44f, 20,
                Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            Label("SoundStatus", root, "Audio service not connected", 48f, 244f, 280f, 28f,
                12, Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
            Label("Music", root, "Music", 48f, 306f, 220f, 44f, 20,
                Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            Label("MusicStatus", root, "Audio service not connected", 48f, 344f, 280f, 28f,
                12, Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
            Label("Vibration", root, "Vibration", 48f, 406f, 220f, 44f, 20,
                Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            Label("VibrationStatus", root, "Haptics service not connected", 48f, 444f, 280f, 28f,
                12, Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
            Label("SettingsNotice", root, "Preferences will become interactive when their runtime services are added.",
                32f, 555f, 326f, 72f, 13, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void DisabledAction(RectTransform root, string name, string caption,
            float x, float y, float width, float height)
        {
            RectTransform action = Panel(name, root, x, y, width, height,
                Hex("38417F"), Hex("20285F"));
            Label("Label", action, caption, 0f, 0f, width, height, 18,
                Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private RectTransform Panel(string name, RectTransform parent, float x, float y,
            float width, float height, Color face, Color shadow)
        {
            RectTransform shadowRect = CreateRect(name + "Shadow", parent);
            Place(shadowRect, x, y + 5f, width, height);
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
            Text label = rect.gameObject.AddComponent<Text>();
            label.font = displayFont;
            label.text = value;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            return label;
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