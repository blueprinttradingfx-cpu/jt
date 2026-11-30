using System;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Presentation;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Shared runtime composition for secondary destinations. The coin balance is
    /// bound to local progression; daily runs, leaderboards, shop inventory, and
    /// interactive settings are still separate implementation phases.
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
        public event Action HomePressed;
        public event Action DailyPressed;
        public event Action RanksPressed;
        public event Action ShopPressed;
        public event Action<bool, bool, bool> AudioSettingsChanged;

        private bool _built;
        private int _currency = -1;
        private bool _soundEnabled = true;
        private bool _musicEnabled = true;
        private bool _vibrationEnabled = true;
        private RectTransform _content;
        private Vector2Int _lastScreenSize;
        private Vector2 _lastHostSize;

        private static readonly Color Navy = Hex("0B0F3A");
        private static readonly Color Indigo = Hex("2C3A9E");
        private static readonly Color Card = Hex("232C6E");
        private static readonly Color Muted = Hex("C8D0FF");
        private static readonly Color Gold = Hex("FFD43B");

        public void SetCurrency(int amount)
        {
            _currency = Mathf.Max(0, amount);
            Text label = transform.Find("Content/CurrencyChip/Amount")?.GetComponent<Text>();
            if (label != null) label.text = _currency.ToString("N0");
        }

        public void SetAudioSettings(bool sound, bool music, bool vibration)
        {
            _soundEnabled = sound;
            _musicEnabled = music;
            _vibrationEnabled = vibration;
            RefreshSettingToggle("Sound", _soundEnabled);
            RefreshSettingToggle("Music", _musicEnabled);
            RefreshSettingToggle("Vibration", _vibrationEnabled);
        }

        private void ToggleSound()
        {
            _soundEnabled = !_soundEnabled;
            RefreshSettingToggle("Sound", _soundEnabled);
            AudioSettingsChanged?.Invoke(_soundEnabled, _musicEnabled, _vibrationEnabled);
        }

        private void ToggleMusic()
        {
            _musicEnabled = !_musicEnabled;
            RefreshSettingToggle("Music", _musicEnabled);
            AudioSettingsChanged?.Invoke(_soundEnabled, _musicEnabled, _vibrationEnabled);
        }

        private void ToggleVibration()
        {
            _vibrationEnabled = !_vibrationEnabled;
            RefreshSettingToggle("Vibration", _vibrationEnabled);
            AudioSettingsChanged?.Invoke(_soundEnabled, _musicEnabled, _vibrationEnabled);
        }

        private void RefreshSettingToggle(string setting, bool enabled)
        {
            Transform toggle = transform.Find("Content/SettingsCard/" + setting + "Toggle");
            if (toggle == null) return;
            Image track = toggle.GetComponent<Image>();
            if (track != null) track.color = enabled ? Hex("2FC46C") : Hex("50598A");
            RectTransform knob = toggle.Find("Knob") as RectTransform;
            if (knob != null) knob.anchoredPosition = new Vector2(enabled ? 28f : 2f, -2f);
        }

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
                displayFont = UiFont.Get();

            Image background = MakeImage("Background", host, screenKind == ScreenKind.Settings ? new Color(0.02f, 0.03f, 0.12f, 0.76f) : Navy, screenKind == ScreenKind.Settings);
            Stretch(background.rectTransform);
            Image glow = MakeImage("TopGlow", host, screenKind == ScreenKind.Settings ? new Color(0.16f, 0.22f, 0.62f, 0f) : new Color(0.16f, 0.22f, 0.62f, 0.85f), false);
            glow.sprite = VerticalFade();
            glow.rectTransform.anchorMin = new Vector2(0f, 0.25f);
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
            if (screenKind != ScreenKind.Settings) BuildBottomNav(_content);
        }

        private static Sprite _fade;

        // Opaque at the top, transparent at the bottom, so the glow has no hard edge
        private static Sprite VerticalFade()
        {
            if (_fade != null) return _fade;
            var tex = new Texture2D(4, 64, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (int y = 0; y < 64; y++)
            {
                float t = y / 63f;
                var c = new Color(1f, 1f, 1f, t * t);
                for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply(false, true);
            _fade = Sprite.Create(tex, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0.5f), 100f);
            return _fade;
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

            string title = screenKind == ScreenKind.Daily ? "Daily" :
                screenKind == ScreenKind.Ranks ? "Ranks" :
                screenKind == ScreenKind.Shop ? "Shop" : "Settings";
            Label("Title", root, title, 84f, 27f, 270f, 50f, 29,
                Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);

            // Balance chip, top right as in the design; ScreenFlowController supplies the saved coin balance.
            RectTransform currency = Panel("CurrencyChip", root, 248f, 33f, 122f, 38f,
                Hex("1A2259"), Hex("10163F"));
            RectTransform coin = CreateRect("Coin", currency);
            Place(coin, 12f, 10f, 18f, 18f);
            Image ring = coin.gameObject.AddComponent<Image>();
            ring.sprite = FaceSprites.Ellipse(18f, 18f, Gold);
            ring.raycastTarget = false;
            Label("Amount", currency, _currency >= 0 ? _currency.ToString("N0") : "—",
                38f, 0f, 74f, 38f, 17, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        // HOME / DAILY / RANKS / SHOP bar from the design; the current screen is highlighted
        private void BuildBottomNav(RectTransform root)
        {
            Panel("NavBar", root, 0f, 760f, DesignWidth, 84f, Hex("0B0F3A"), Hex("161C5C"));
            string[] names = { "HOME", "DAILY", "RANKS", "SHOP" };
            ScreenKind?[] kinds = { null, ScreenKind.Daily, ScreenKind.Ranks, ScreenKind.Shop };
            Action[] actions =
            {
                () => HomePressed?.Invoke(), () => DailyPressed?.Invoke(),
                () => RanksPressed?.Invoke(), () => ShopPressed?.Invoke(),
            };
            float[] centres = { 56f, 146f, 244f, 334f };
            for (int i = 0; i < names.Length; i++)
            {
                bool active = kinds[i].HasValue && kinds[i].Value == screenKind;
                float w = 74f;
                RectTransform item = Panel("Nav" + names[i], root, centres[i] - w / 2f, 777f, w, 50f,
                    active ? Hex("2E3A93") : new Color(0f, 0f, 0f, 0f),
                    active ? Hex("1A2260") : new Color(0f, 0f, 0f, 0f));
                Label("Text", item, names[i], 0f, 0f, w, 50f, 13,
                    active ? Gold : Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
                Button button = item.gameObject.AddComponent<Button>();
                button.targetGraphic = item.GetComponent<Image>();
                Action click = actions[i];
                button.onClick.AddListener(() => click());
            }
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
                // No daily history exists yet, so earlier days are not shown as completed
                Color face = day == today.Day ? Gold : Card;
                Color ink = day == today.Day ? Hex("14204A") : Muted;
                RectTransform tile = Panel("Day" + day, root, 22f + col * 49f,
                    216f + row * 47f, 44f, 40f, face, day == today.Day ? Hex("A8780A") : Hex("151D5A"));
                Label("Number", tile, day.ToString(), 0f, 0f, 44f, 40f, 15,
                    ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            }

            Panel("StreakCard", root, 20f, 510f, 350f, 108f, Indigo, Hex("11175A"));
            Label("StreakTitle", root, "Daily streak", 40f, 522f, 310f, 30f, 21,
                Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            Label("StreakMessage", root, "Daily challenges are not active yet.", 40f, 552f,
                310f, 24f, 14, Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
            // Decorative pals from the design; they do not represent streak progress
            BlockFaceView.Build(root, "PalOrange", 40f, 582f, 28f, Hex("FF9A4D"), BlockFaceKind.Happy);
            BlockFaceView.Build(root, "PalYellow", 76f, 582f, 28f, Hex("FFD43B"), BlockFaceKind.Cool);
            BlockFaceView.Build(root, "PalGreen", 112f, 582f, 28f, Hex("37D67A"), BlockFaceKind.Happy);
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
            BuildShopCard(root, "Swap", "Shuffle the tray", 20f, 110f, Hex("6DA9FF"), BlockFaceKind.Surprised, null);
            BuildShopCard(root, "Bomb", "Clear a 3 × 3 area", 205f, 110f, Hex("FF9A4D"), BlockFaceKind.Angry, null);
            BuildShopCard(root, "Hints ×5", "Show a good move", 20f, 342f, Hex("FFD43B"), BlockFaceKind.Cool, null);
            BuildShopCard(root, "Remove ads", "One-time purchase", 205f, 342f, Hex("FF79B8"), BlockFaceKind.Happy,
                () => RemoveAdsPressed?.Invoke());

            Label("ShopNotice", root, "Items are visual placeholders; no inventory or purchase is connected.",
                28f, 590f, 334f, 54f, 12, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        // One 165 x 210 card from the design. Only Remove ads is tappable (it opens its own modal);
        // the others show an unavailable pill because no inventory or purchase exists.
        private void BuildShopCard(RectTransform root, string title, string description, float x, float y,
            Color face, BlockFaceKind kind, Action open)
        {
            RectTransform card = Panel(title.Replace(" ", "").Replace("×", "x") + "Card", root, x, y, 165f, 210f,
                Indigo, Hex("11175A"));
            BlockFaceView.Build(card, "Icon", 50f, 22f, 64f, face, kind);
            Label("Name", card, title, 0f, 98f, 165f, 30f, 19, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Label("Description", card, description, 0f, 126f, 165f, 24f, 12, Muted,
                FontStyle.Normal, TextAnchor.MiddleCenter);

            bool tappable = open != null;
            RectTransform pill = Panel("Action", card, 18f, 158f, 129f, 38f,
                tappable ? Gold : Hex("38417F"), tappable ? Hex("A8780A") : Hex("20285F"));
            Label("Text", pill, tappable ? "VIEW" : "—", 0f, 0f, 129f, 38f, 17,
                tappable ? Hex("2A2200") : Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
            if (tappable)
            {
                Button button = pill.gameObject.AddComponent<Button>();
                button.targetGraphic = pill.GetComponent<Image>();
                button.onClick.AddListener(() => open());
            }
        }

        private void BuildSettings(RectTransform root)
        {
            Panel("SettingsCard", root, 20f, 170f, 350f, 370f, Card, Hex("151D5A"));
            Label("SettingsHeading", root, "SETTINGS", 42f, 190f, 306f, 42f, 25,
                Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);

            BuildSettingToggle(root, "Sound", 252f, _soundEnabled, ToggleSound);
            BuildSettingToggle(root, "Music", 324f, _musicEnabled, ToggleMusic);
            BuildSettingToggle(root, "Vibration", 396f, _vibrationEnabled, ToggleVibration);

            Label("SettingsNotice", root,
                "Preferences are saved on this device. AudioSources can opt into Sound or Music; vibration is used on supported devices.",
                38f, 480f, 314f, 54f, 12, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void BuildSettingToggle(RectTransform root, string setting, float y,
            bool enabled, Action onClick)
        {
            Label(setting, root, setting, 48f, y, 210f, 48f, 20,
                Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);

            RectTransform track = Panel(setting + "Toggle", root, 278f, y + 9f, 56f, 30f,
                enabled ? Hex("2FC46C") : Hex("50598A"),
                Hex("151D5A"));
            RectTransform knob = CreateRect("Knob", track);
            Place(knob, enabled ? 28f : 2f, 2f, 26f, 26f);
            Image knobImage = knob.gameObject.AddComponent<Image>();
            knobImage.sprite = FaceSprites.Ellipse(26f, 26f, Color.white);
            knobImage.raycastTarget = false;

            Button button = track.gameObject.AddComponent<Button>();
            button.targetGraphic = track.GetComponent<Image>();
            button.onClick.AddListener(() => onClick());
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