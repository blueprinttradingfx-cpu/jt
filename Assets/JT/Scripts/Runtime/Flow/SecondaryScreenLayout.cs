using System;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Presentation;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Shared runtime composition for secondary destinations. Daily calendar/streak,
    /// currency, Hint inventory, and Settings preferences bind to local progression;
    /// Ranks opens native Google Play Games timeframes; real-money purchases remain provider-gated.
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
        public event Action PlayDailyPressed;
        public event Action RanksPressed;
        public event Action<LeaderboardPeriod> LeaderboardSelected;
        public event Action ShopPressed;
        public event Action<PowerUpKind> ShopPurchasePressed;
        public event Action<PowerUpKind> ShopPurchaseConfirmed;
        public event Action<bool, bool, bool> AudioSettingsChanged;

        private bool _built;
        private int _currency = -1;
        private bool _soundEnabled = true;
        private bool _musicEnabled = true;
        private bool _vibrationEnabled = true;
        private DateTime _dailyUtcDate = DateTime.UtcNow.Date;
        private int _dailyStreak;
        private string[] _completedDailyDates = new string[0];
        private bool _todayDailyCompleted;
        private string _shopStatus = "Select an item to add it to your inventory.";
        private int _shopHints;
        private RectTransform _shopConfirmation;
        private PowerUpKind _pendingShopKind;
        private RectTransform _content;
        private Vector2Int _lastScreenSize;
        private Vector2 _lastHostSize;

        private static readonly Color AquaBackground = Hex("8A5A36");
        private static readonly Color PanelSurface = Hex("FFFBF2");
        private static readonly Color Card = Hex("FFFBF2");
        private static readonly Color Muted = Hex("7A5238");
        private static readonly Color Gold = Hex("FFD43B");
        private static readonly Color Orange = Hex("FF8E3A");
        private static readonly Color Ink = Hex("4A2A1A");
        private static readonly Color Edge = Hex("D9A877");

        public void SetCurrency(int amount)
        {
            _currency = Mathf.Max(0, amount);
            Text label = transform.Find("SafeAreaRoot/Content/CurrencyChip/Amount")?.GetComponent<Text>();
            if (label != null) LocalizedUiText.BindFormat(label, "{0:N0}", _currency);
        }

        public void SetShopState(int hints, string status = null)
        {
            _shopHints = Mathf.Max(0, hints);
            SetShopCount("Hintsx5Card", _shopHints);
            if (status != null) _shopStatus = status;
            Text notice = transform.Find("SafeAreaRoot/Content/ShopNotice")?.GetComponent<Text>();
            if (notice != null) LocalizedUiText.Bind(notice, _shopStatus);
        }

        public void ShowShopConfirmation(PowerUpKind kind, int cost, int quantity)
        {
            if (_content == null) return;
            CloseShopConfirmation();
            _pendingShopKind = kind;

            // Keep the purchase dimmer full-screen while the dialog itself respects
            // the same safe-area scale as the owning Shop screen.
            RectTransform overlay = CreateRect("ShopPurchaseConfirmation", (RectTransform)transform);
            _shopConfirmation = overlay;
            Stretch(overlay);
            Image backdrop = overlay.gameObject.AddComponent<Image>();
            backdrop.color = new Color(0.17f, 0.09f, 0.04f, 0.55f);
            backdrop.raycastTarget = true;

            RectTransform safeAreaRoot = CreateRect("SafeAreaRoot", overlay);
            safeAreaRoot.gameObject.AddComponent<SafeAreaFitter>();
            RectTransform dialogContent = CreateRect("Content", safeAreaRoot);
            dialogContent.anchorMin = dialogContent.anchorMax = dialogContent.pivot = new Vector2(0.5f, 0.5f);
            dialogContent.sizeDelta = new Vector2(DesignWidth, DesignHeight);
            dialogContent.localScale = _content.localScale;

            RectTransform dialog = Panel("Dialog", dialogContent, 35f, 300f, 320f, 220f, PanelSurface, Edge);
            Label("ConfirmTitle", dialog, "CONFIRM PURCHASE", 10f, 18f, 300f, 36f,
                20, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            Text confirmationMessage = Label("ConfirmMessage", dialog,
                "Buy {0} Hints for {1:N0} coins?", 18f, 68f, 284f, 54f,
                17, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            LocalizedUiText.BindFormat(confirmationMessage,
                "Buy {0} Hints for {1:N0} coins?", quantity, cost);

            RectTransform cancel = Panel("Cancel", dialog, 20f, 148f, 125f, 42f,
                Hex("FFEFD6"), Hex("D9A877"));
            Label("Label", cancel, "CANCEL", 0f, 0f, 125f, 42f, 15,
                Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            Button cancelButton = cancel.gameObject.AddComponent<Button>();
            cancelButton.targetGraphic = cancel.GetComponent<Image>();
            cancelButton.onClick.AddListener(CloseShopConfirmation);

            RectTransform confirm = Panel("Confirm", dialog, 175f, 148f, 125f, 42f,
                Orange, Hex("A84A10"));
            Label("Label", confirm, "BUY", 0f, 0f, 125f, 42f, 15,
                Hex("2A2200"), FontStyle.Bold, TextAnchor.MiddleCenter);
            Button confirmButton = confirm.gameObject.AddComponent<Button>();
            confirmButton.targetGraphic = confirm.GetComponent<Image>();
            confirmButton.onClick.AddListener(() =>
            {
                PowerUpKind selected = _pendingShopKind;
                CloseShopConfirmation();
                Raise(ShopPurchaseConfirmed, selected);
            });

            // This confirmation is created after initial screen setup, so install its feedback explicitly.
            UiButtonFeedback.AttachToAllButtons();
        }

        public bool TryCloseShopConfirmation()
        {
            if (_shopConfirmation == null) return false;
            CloseShopConfirmation();
            return true;
        }

        private void CloseShopConfirmation()
        {
            if (_shopConfirmation == null) return;
            if (Application.isPlaying) Destroy(_shopConfirmation.gameObject);
            else DestroyImmediate(_shopConfirmation.gameObject);
            _shopConfirmation = null;
        }

        private void SetShopCount(string cardName, int count)
        {
            Text label = transform.Find("SafeAreaRoot/Content/" + cardName + "/Inventory")?.GetComponent<Text>();
            if (label != null) LocalizedUiText.BindFormat(label, "OWNED: {0}", Mathf.Max(0, count));
        }

        public void SetDailyChallengeState(DateTime utcDate, int streak,
            string[] completedDates, bool todayCompleted)
        {
            DateTime nextDate = DailyCalendarDateUtility.NormalizeUtcDate(utcDate);
            bool monthChanged = nextDate.Year != _dailyUtcDate.Year ||
                nextDate.Month != _dailyUtcDate.Month;
            _dailyUtcDate = nextDate;
            _dailyStreak = Mathf.Max(0, streak);
            _completedDailyDates = completedDates ?? new string[0];
            _todayDailyCompleted = todayCompleted;

            // Apply the incoming date, history, streak, and completion state as one
            // snapshot. The screen controller is the single UTC-rollover authority.
            if (_built && monthChanged && _content != null)
                BuildDailyCalendar(_content);
            RefreshDailyChallengeUi();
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
            Raise(AudioSettingsChanged, _soundEnabled, _musicEnabled, _vibrationEnabled);
        }

        private void ToggleMusic()
        {
            _musicEnabled = !_musicEnabled;
            RefreshSettingToggle("Music", _musicEnabled);
            Raise(AudioSettingsChanged, _soundEnabled, _musicEnabled, _vibrationEnabled);
        }

        private void ToggleVibration()
        {
            _vibrationEnabled = !_vibrationEnabled;
            RefreshSettingToggle("Vibration", _vibrationEnabled);
            Raise(AudioSettingsChanged, _soundEnabled, _musicEnabled, _vibrationEnabled);
        }

        private void RefreshSettingToggle(string setting, bool enabled)
        {
            Transform toggle = transform.Find("SafeAreaRoot/Content/SettingsCard/" + setting + "Toggle");
            if (toggle == null) return;
            Image track = toggle.GetComponent<Image>();
            if (track != null) track.color = enabled ? Hex("2FC46C") : Hex("D9A877");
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
            if (_content != null)
            {
                RectTransform safeArea = _content.parent as RectTransform;
                Rect hostRect = safeArea != null ? safeArea.rect : ((RectTransform)transform).rect;
                Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
                if (screenSize != _lastScreenSize || hostRect.size != _lastHostSize)
                    FitContent();
            }
        }

        public void Build()
        {
            if (_built) return;
            _built = true;

            RectTransform host = (RectTransform)transform;
            Image background = MakeImage("Background", host, screenKind == ScreenKind.Settings ? new Color(0.17f, 0.09f, 0.04f, 0.55f) : AquaBackground, screenKind == ScreenKind.Settings);
            Stretch(background.rectTransform);
            if (screenKind != ScreenKind.Settings)
            {
                background.sprite = CozySprites.WoodFloor();
                background.type = Image.Type.Tiled;
                background.color = Color.white;
            }
            Image glow = MakeImage("TopGlow", host, screenKind == ScreenKind.Settings ? new Color(0.16f, 0.22f, 0.62f, 0f) : new Color(1f, 0.96f, 0.88f, 1f), false);
            glow.sprite = VerticalFade();
            glow.rectTransform.anchorMin = new Vector2(0f, 0.25f);
            glow.rectTransform.anchorMax = Vector2.one;
            glow.rectTransform.offsetMin = Vector2.zero;
            glow.rectTransform.offsetMax = Vector2.zero;

            RectTransform safeAreaRoot = CreateRect("SafeAreaRoot", host);
            safeAreaRoot.gameObject.AddComponent<SafeAreaFitter>();
            _content = CreateRect("Content", safeAreaRoot);
            _content.anchorMin = _content.anchorMax = _content.pivot = new Vector2(0.5f, 0.5f);
            _content.sizeDelta = new Vector2(DesignWidth, DesignHeight);
            FitContent();

            // Settings is a modal over the current screen, not a secondary destination:
            // its mockup intentionally leaves the gameplay HUD visible behind the dimmer.
            if (screenKind != ScreenKind.Settings)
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
                Hex("98592C"), Hex("4A2A1A"));
            Label("Glyph", back, "‹", 0f, 0f, 50f, 50f, 34, Color.white,
                FontStyle.Bold, TextAnchor.MiddleCenter);
            Button button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back.GetComponent<Image>();
            button.onClick.AddListener(() => Raise(BackPressed));

            string title = screenKind == ScreenKind.Daily ? "Daily" :
                screenKind == ScreenKind.Ranks ? "Ranks" :
                screenKind == ScreenKind.Shop ? "Shop" : "Settings";
            bool dailyHeader = screenKind == ScreenKind.Daily;
            Label("Title", root, title, 84f, 27f, dailyHeader ? 170f : 270f, 50f,
                dailyHeader ? 25 : 29, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);

            // Balance chip, top right as in the design; ScreenFlowController supplies the saved coin balance.
            RectTransform currency = Panel("CurrencyChip", root, dailyHeader ? 258f : 248f, 33f,
                dailyHeader ? 112f : 122f, 38f, Hex("FFFBF2"), Hex("D9A877"));
            RectTransform coin = CreateRect("Coin", currency);
            Place(coin, 12f, 10f, 18f, 18f);
            Image ring = coin.gameObject.AddComponent<Image>();
            ring.sprite = FaceSprites.Ellipse(18f, 18f, Gold);
            ring.raycastTarget = false;
            Label("Amount", currency, _currency >= 0 ? _currency.ToString("N0") : "—",
                38f, 0f, 74f, 38f, 17, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        // HOME / DAILY / RANKS / SHOP bar from the design; the current screen is highlighted
        private void BuildBottomNav(RectTransform root)
        {
            Panel("NavBar", root, 0f, 760f, DesignWidth, 84f, Hex("FFFBF2"), Hex("D9A877"));
            string[] names = { "HOME", "DAILY", "RANKS", "SHOP" };
            ScreenKind?[] kinds = { null, ScreenKind.Daily, ScreenKind.Ranks, ScreenKind.Shop };
            Action[] actions =
            {
                () => Raise(HomePressed), () => Raise(DailyPressed),
                () => Raise(RanksPressed), () => Raise(ShopPressed),
            };
            float[] centres = { 56f, 146f, 244f, 334f };
            for (int i = 0; i < names.Length; i++)
            {
                bool active = kinds[i].HasValue && kinds[i].Value == screenKind;
                float w = 74f;
                RectTransform item = Panel("Nav" + names[i], root, centres[i] - w / 2f, 777f, w, 50f,
                    active ? Hex("98592C") : new Color(0f, 0f, 0f, 0f),
                    active ? Hex("4A2A1A") : new Color(0f, 0f, 0f, 0f));
                Label("Text", item, names[i], 0f, 0f, w, 50f, 13,
                    active ? PanelSurface : Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
                Button button = item.gameObject.AddComponent<Button>();
                button.targetGraphic = item.GetComponent<Image>();
                Action click = actions[i];
                button.onClick.AddListener(() => click());
            }
        }

        private void BuildDaily(RectTransform root)
        {
            // Matches Daily.dc.html: month label, a seven-column calendar (no weekday
            // header row), streak card, Play Today, and the shared bottom navigation.
            Label("Month", root, DailyCalendarDateUtility.FormatUtcMonthLabel(_dailyUtcDate), 20f, 96f, 350f, 38f,
                26, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);

            BuildDailyCalendar(root);

            Panel("StreakCard", root, 20f, 440f, 350f, 150f, PanelSurface, Hex("D9A877"));
            Label("StreakTitle", root, "Daily streak · UTC", 40f, 458f, 310f, 30f, 20,
                Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            Label("StreakMessage", root, string.Empty, 40f, 490f, 310f, 40f, 15,
                Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
            // Three cats cheering the streak on (orange, gray, cream).
            int[] coats = { 0, 2, 5 };
            CatMood[] moods = { CatMood.Happy, CatMood.Wink, CatMood.Cheer };
            for (int i = 0; i < coats.Length; i++)
            {
                RectTransform cat = CreateRect("StreakCat" + i, root);
                Place(cat, 40f + (i * 62f), 538f, 52f, 52f);
                cat.gameObject.AddComponent<MascotCatView>().BuildLocked(52f, moods[i], coats[i]);
            }

            RectTransform play = Panel("PlayDailyButton", root, 45f, 640f, 300f, 56f,
                Orange, Hex("A84A10"));
            Label("Label", play, "PLAY TODAY", 0f, 0f, 300f, 56f, 23,
                Hex("3A2A00"), FontStyle.Bold, TextAnchor.MiddleCenter);
            Button playButton = play.gameObject.AddComponent<Button>();
            playButton.targetGraphic = play.GetComponent<Image>();
            playButton.onClick.AddListener(() => PlayRaise(DailyPressed));

            RefreshDailyChallengeUi();
        }

        private void BuildDailyCalendar(RectTransform root)
        {
            int days = DateTime.DaysInMonth(_dailyUtcDate.Year, _dailyUtcDate.Month);
            // Reuse the 31 day objects so a UTC month rollover can update the calendar
            // without rebuilding the entire screen or leaving stale dates visible.
            for (int day = 1; day <= 31; day++)
            {
                Transform existing = root.Find("Day" + day);
                if (day > days)
                {
                    if (existing != null) existing.gameObject.SetActive(false);
                    continue;
                }

                int index = DailyCalendarDateUtility.GetCellIndex(
                    _dailyUtcDate.Year, _dailyUtcDate.Month, day);
                int col = index % 7;
                int row = index / 7;
                RectTransform tile;
                if (existing == null)
                {
                    tile = Panel("Day" + day, root, 23f + col * 50f,
                        146f + row * 46f, 44f, 40f, Card, Hex("D9A877"));
                    Label("Number", tile, day.ToString(), 0f, 0f, 44f, 40f, 16,
                        Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
                }
                else
                {
                    tile = (RectTransform)existing;
                    tile.gameObject.SetActive(true);
                    Place(tile, 23f + col * 50f, 146f + row * 46f, 44f, 40f);
                    Text number = tile.Find("Number")?.GetComponent<Text>();
                    if (number != null) LocalizedUiText.Bind(number, day.ToString());
                }
            }
        }

        private void RefreshDailyChallengeUi()
        {
            if (!_built || screenKind != ScreenKind.Daily || _content == null) return;

            Text month = _content.Find("Month")?.GetComponent<Text>();
            if (month != null) LocalizedUiText.BindFormat(month, "{0:MMMM yyyy} · UTC", _dailyUtcDate);

            int days = DateTime.DaysInMonth(_dailyUtcDate.Year, _dailyUtcDate.Month);
            for (int day = 1; day <= days; day++)
            {
                Transform tile = _content.Find("Day" + day);
                if (tile == null) continue;
                DateTime date = new DateTime(_dailyUtcDate.Year, _dailyUtcDate.Month, day);
                bool completed = IsDailyDateCompleted(date);
                bool isToday = date.Date == _dailyUtcDate.Date;
                Image image = tile.GetComponent<Image>();
                Text number = tile.Find("Number")?.GetComponent<Text>();
                if (image != null)
                {
                    image.color = completed ? Hex("37D67A") :
                        isToday ? Orange : date.Date > _dailyUtcDate.Date ? Hex("FFFBF2") : Card;
                }
                if (number != null)
                    number.color = completed ? Hex("0D4A27") :
                        isToday ? Hex("3A2A00") : Muted;
            }

            Text streak = _content.Find("StreakMessage")?.GetComponent<Text>();
            if (streak != null)
            {
                if (_dailyStreak > 0)
                {
                    if (_dailyStreak == 1)
                        LocalizedUiText.BindFormat(streak,
                            _todayDailyCompleted ? "{0} day in a row — well done!" :
                                "{0} day in a row — play today to keep it going!", _dailyStreak);
                    else
                        LocalizedUiText.BindFormat(streak,
                            _todayDailyCompleted ? "{0} days in a row — well done!" :
                                "{0} days in a row — play today to keep it going!", _dailyStreak);
                }
                else
                    LocalizedUiText.Bind(streak, "Complete today's UTC puzzle to start a streak.");
            }

            Transform play = _content.Find("PlayDailyButton");
            if (play != null)
            {
                Text label = play.Find("Label")?.GetComponent<Text>();
                Image image = play.GetComponent<Image>();
                Button button = play.GetComponent<Button>();
                if (label != null) LocalizedUiText.Bind(label, _todayDailyCompleted ? "COMPLETED" : "PLAY TODAY");
                if (image != null) image.color = _todayDailyCompleted ? Hex("D9A877") : Orange;
                if (button != null) button.interactable = !_todayDailyCompleted;
            }
        }

        private bool IsDailyDateCompleted(DateTime date)
        {
            string key = GameProgression.GetUtcDateKey(date);
            for (int i = 0; i < _completedDailyDates.Length; i++)
                if (string.Equals(_completedDailyDates[i], key, StringComparison.Ordinal))
                    return true;
            return false;
        }

        private void BuildRanks(RectTransform root)
        {
            RectTransform tabs = Panel("RankTabs", root, 60f, 92f, 270f, 44f,
                Hex("FFEFD6"), Hex("D9A877"));

            RectTransform today = Panel("TodayButton", tabs, 4f, 4f, 131f, 36f,
                Hex("98592C"), Hex("D9A877"));
            Label("Label", today, "TODAY", 0f, 0f, 131f, 36f, 14, Color.white,
                FontStyle.Bold, TextAnchor.MiddleCenter);
            Button todayButton = today.gameObject.AddComponent<Button>();
            todayButton.targetGraphic = today.GetComponent<Image>();
            todayButton.onClick.AddListener(() => SelectLeaderboard(LeaderboardPeriod.Today));

            RectTransform allTime = Panel("AllTimeButton", tabs, 135f, 4f, 131f, 36f,
                Hex("FFEFD6"), Hex("D9A877"));
            Label("Label", allTime, "ALL TIME", 0f, 0f, 131f, 36f, 14, Muted,
                FontStyle.Bold, TextAnchor.MiddleCenter);
            Button allTimeButton = allTime.gameObject.AddComponent<Button>();
            allTimeButton.targetGraphic = allTime.GetComponent<Image>();
            allTimeButton.onClick.AddListener(() => SelectLeaderboard(LeaderboardPeriod.AllTime));

            Panel("EmptyState", root, 24f, 160f, 342f, 340f, Card, Hex("D9A877"));
            Label("Trophy", root, "★", 40f, 198f, 310f, 76f, 58, Gold,
                FontStyle.Bold, TextAnchor.MiddleCenter);
            Label("Heading", root, "Global Leaderboards", 42f, 282f, 306f, 42f,
                21, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            Label("Message", root,
                "Ranked by highest normal level completed. Today resets at midnight UTC−7 year-round; All Time keeps your lifetime best.",
                52f, 330f, 286f, 82f, 14, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            Label("NoFakeScores", root,
                "Sign in with Google Play Games to view global rankings.",
                30f, 420f, 330f, 44f, 13, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            Label("LeaderboardStatus", root, string.Empty, 24f, 520f, 342f, 42f,
                12, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void SelectLeaderboard(LeaderboardPeriod period)
        {
            RefreshLeaderboardTab("TodayButton", period == LeaderboardPeriod.Today);
            RefreshLeaderboardTab("AllTimeButton", period == LeaderboardPeriod.AllTime);
            Raise(LeaderboardSelected, period);
        }

        private void RefreshLeaderboardTab(string objectName, bool selected)
        {
            Transform tab = transform.Find("SafeAreaRoot/Content/RankTabs/" + objectName);
            if (tab == null) return;
            Image image = tab.GetComponent<Image>();
            if (image != null)
                image.color = selected ? Hex("98592C") : Hex("FFEFD6");
            Text label = tab.Find("Label")?.GetComponent<Text>();
            if (label != null)
                label.color = selected ? PanelSurface : Muted;
        }

        public void SetLeaderboardStatus(string status)
        {
            Text label = transform.Find("SafeAreaRoot/Content/LeaderboardStatus")?.GetComponent<Text>();
            if (label != null) LocalizedUiText.Bind(label, status ?? string.Empty);
        }

        private void BuildShop(RectTransform root)
        {
            // Swap and Bomb were explicitly removed from the product. Reflow the two
            // retained offers into the first row instead of leaving their old lower-row slots.
            BuildShopCard(root, "Hints ×5", "Show a good move", 20f, 110f, Hex("FFE08A"),
                ShopGlyph.Bulb, GameProgression.HintPackCost.ToString("N0"),
                () => Raise(ShopPurchasePressed, PowerUpKind.Hint));
            BuildShopCard(root, "Remove ads", "One-time purchase", 205f, 110f, Hex("FFB3C6"),
                ShopGlyph.NoAds, "VIEW", () => Raise(RemoveAdsPressed));

            Label("ShopNotice", root, _shopStatus, 28f, 590f, 334f, 54f, 12,
                Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            SetShopState(_shopHints);
        }

        private enum ShopGlyph { Bulb, NoAds }

        // Rounded icon tile with a brown glyph, like the design's Shop cards.
        private void BuildShopIcon(RectTransform card, float x, float y, float size, Color face, ShopGlyph glyph)
        {
            Color brown = Hex("4A2A1A");
            RectTransform tile = CreateRect("Icon", card);
            Place(tile, x, y, size, size + 6f);
            Image lip = MakeShopImage(tile, "Lip", 0f, 6f, size, size,
                CozySprites.Slice(16, Color.Lerp(face, brown, 0.28f), Color.clear, 0));
            Image body = MakeShopImage(tile, "Face", 0f, 0f, size, size, CozySprites.Slice(16, face, Color.clear, 0));
            lip.type = body.type = Image.Type.Sliced;
            if (glyph == ShopGlyph.Bulb)
            {
                MakeShopImage(tile, "Glass", size * 0.31f, size * 0.2f, size * 0.38f, size * 0.38f,
                    FaceSprites.Ellipse(size * 0.38f, size * 0.38f, brown));
                MakeShopImage(tile, "Neck", size * 0.4f, size * 0.5f, size * 0.2f, size * 0.12f,
                    FaceSprites.Box(size * 0.2f, size * 0.12f, 3f, brown));
                MakeShopImage(tile, "Base", size * 0.41f, size * 0.66f, size * 0.18f, size * 0.07f,
                    FaceSprites.Box(size * 0.18f, size * 0.07f, 2f, brown));
            }
            else
            {
                float d = size * 0.56f;
                MakeShopImage(tile, "Ring", (size - d) * 0.5f, (size - d) * 0.5f, d, d, FaceSprites.Ring(d, 3.5f, brown));
                Image slash = MakeShopImage(tile, "Slash", (size - 3.5f) * 0.5f, (size - d) * 0.5f, 3.5f, d,
                    FaceSprites.Box(3.5f, d, 1.75f, brown));
                RectTransform rt = slash.rectTransform;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(size * 0.5f, -size * 0.5f);
                rt.localRotation = Quaternion.Euler(0f, 0f, -45f);
            }
        }

        private static Image MakeShopImage(RectTransform parent, string name, float x, float y, float w, float h, Sprite sprite)
        {
            RectTransform rt = CreateRect(name, parent);
            Place(rt, x, y, w, h);
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private void BuildShopCard(RectTransform root, string title, string description, float x, float y,
            Color face, ShopGlyph glyph, string actionLabel, Action open)
        {
            RectTransform card = Panel(title.Replace(" ", "").Replace("×", "x") + "Card", root, x, y, 165f, 210f,
                PanelSurface, Hex("D9A877"));
            BuildShopIcon(card, 50f, 22f, 64f, face, glyph);
            Label("Name", card, title, 0f, 98f, 165f, 30f, 19, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            Label("Description", card, description, 0f, 126f, 165f, 24f, 12, Muted,
                FontStyle.Normal, TextAnchor.MiddleCenter);

            Label("Inventory", card, "OWNED: 0", 0f, 148f, 165f, 22f, 12,
                Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
            bool tappable = open != null;
            RectTransform pill = Panel("Action", card, 18f, 172f, 129f, 30f,
                tappable ? Orange : Hex("FFEFD6"), tappable ? Hex("A84A10") : Hex("D9A877"));
            Label("Text", pill, actionLabel, 0f, 0f, 129f, 30f, 14,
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
            // Modal composition from Settings.dc.html: dim the owning screen, then
            // present one centered card with the three persisted device preferences.
            RectTransform card = Panel("SettingsCard", root, 30f, 190f, 330f, 440f,
                Card, Hex("D9A877"));
            Label("SettingsHeading", card, "SETTINGS", 0f, 20f, 330f, 42f, 28,
                Ink, FontStyle.Bold, TextAnchor.MiddleCenter);

            BuildSettingToggle(card, "Sound", 82f, _soundEnabled, ToggleSound);
            BuildSettingToggle(card, "Music", 136f, _musicEnabled, ToggleMusic);
            BuildSettingToggle(card, "Vibration", 190f, _vibrationEnabled, ToggleVibration);

            // Language is intentionally display-only until a supported locale set and
            // selection/persistence behavior are approved.
            Label("Language", card, "Language", 24f, 250f, 145f, 54f, 19,
                Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            Label("LanguageValue", card, "English", 170f, 250f, 136f, 54f, 16,
                Muted, FontStyle.Normal, TextAnchor.MiddleRight);

            RectTransform close = Panel("CloseButton", card, 85f, 360f, 160f, 54f,
                Hex("98592C"), Hex("D9A877"));
            Label("CloseLabel", close, "CLOSE", 0f, 0f, 160f, 54f, 20,
                Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
            Button closeButton = close.gameObject.AddComponent<Button>();
            closeButton.targetGraphic = close.GetComponent<Image>();
            closeButton.onClick.AddListener(() => Raise(BackPressed));
        }

        private void BuildSettingToggle(RectTransform root, string setting, float y,
            bool enabled, Action onClick)
        {
            Label(setting, root, setting == "Music" ? "Purrs & music" : setting, 24f, y, 210f, 48f, 19,
                Ink, FontStyle.Bold, TextAnchor.MiddleLeft);

            RectTransform track = Panel(setting + "Toggle", root, 250f, y + 9f, 56f, 30f,
                enabled ? Hex("2FC46C") : Hex("D9A877"),
                Hex("D9A877"));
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
                Hex("FFEFD6"), Hex("D9A877"));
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
            UiFont.Apply(label, displayFont, style);
            LocalizedUiText.Bind(label, value);
            label.fontSize = size;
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
            RectTransform host = _content.parent as RectTransform;
            if (host == null) host = (RectTransform)transform;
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

        private void Raise(Action listeners)
        {
            if (listeners == null) return;
            foreach (Action listener in listeners.GetInvocationList())
            {
                try { listener(); }
                catch (Exception exception) { Debug.LogException(exception, this); }
            }
        }

        private void Raise(Action<LeaderboardPeriod> listeners, LeaderboardPeriod period)
        {
            if (listeners == null) return;
            foreach (Action<LeaderboardPeriod> listener in listeners.GetInvocationList())
            {
                try { listener(period); }
                catch (Exception exception) { Debug.LogException(exception, this); }
            }
        }

        private void Raise(Action<PowerUpKind> listeners, PowerUpKind kind)
        {
            if (listeners == null) return;
            foreach (Action<PowerUpKind> listener in listeners.GetInvocationList())
            {
                try { listener(kind); }
                catch (Exception exception) { Debug.LogException(exception, this); }
            }
        }

        private void Raise(Action<bool, bool, bool> listeners, bool sound, bool music, bool vibration)
        {
            if (listeners == null) return;
            foreach (Action<bool, bool, bool> listener in listeners.GetInvocationList())
            {
                try { listener(sound, music, vibration); }
                catch (Exception exception) { Debug.LogException(exception, this); }
            }
        }
        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }
    }
}