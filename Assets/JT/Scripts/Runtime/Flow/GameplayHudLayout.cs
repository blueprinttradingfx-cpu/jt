using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Presentation;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Builds the gameplay HUD in the Railey Games / Block Pals style from
    /// ai/design/level-mode-screens/Main.dc.html: a blue header panel with Railey, the level and
    /// balance in an inset box and a round pause button; the level progress strip with the reward
    /// chest; the Remove ads tab; the hint button with its count badge; and the banner reservation.
    /// It also moves the board area and piece tray to the design's vertical positions.
    /// Everything is built at runtime (the sprites are procedural) and the controls are exposed
    /// for <see cref="MockupHudController"/>, which owns the behaviour. View only. Not verified in Unity.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameplayHudLayout : MonoBehaviour
    {
        private const float DesignWidth = 390f;
        private const float DesignHeight = 844f;

        public Text LevelLabel { get; private set; }
        public Text CurrencyLabel { get; private set; }
        public GameObject HardBadge { get; private set; }
        public Button PauseButton { get; private set; }
        public Text[] ProgressLabels { get; private set; }
        public Image[] ProgressNodes { get; private set; }
        public Button RewardChestButton { get; private set; }
        public Button NoAdsButton { get; private set; }
        public Button HintButton { get; private set; }
        public Text HintCountLabel { get; private set; }
        public GameObject BannerReservation { get; private set; }

        private RectTransform _top, _bottom;
        private bool _built;
        private Vector2 _lastSize;

        private static readonly Color Ink = Hex("0F5666");
        private static readonly Color Gold = Hex("FFD43B");
        private static readonly Color Orange = Hex("FF8E3A");

        private void Awake() { Build(); }

        private void LateUpdate()
        {
            Vector2 size = ((RectTransform)transform).rect.size;
            if (size != _lastSize) Fit();
        }

        public void Build()
        {
            if (_built) return;
            _built = true;

            ApplyGameplayBackground();

            var host = (RectTransform)transform;
            host.anchorMin = Vector2.zero;
            host.anchorMax = Vector2.one;
            host.offsetMin = host.offsetMax = Vector2.zero;

            _top = NewRect("Top", host);
            _top.anchorMin = _top.anchorMax = new Vector2(0.5f, 1f);
            _top.pivot = new Vector2(0.5f, 1f);
            _top.sizeDelta = new Vector2(DesignWidth, 270f);
            _top.anchoredPosition = Vector2.zero;

            _bottom = NewRect("Bottom", host);
            _bottom.anchorMin = _bottom.anchorMax = new Vector2(0.5f, 0f);
            _bottom.pivot = new Vector2(0.5f, 0f);
            _bottom.sizeDelta = new Vector2(DesignWidth, 190f);
            _bottom.anchoredPosition = Vector2.zero;

            BuildHeader(_top);
            BuildProgress(_top);
            BuildNoAdsTab(_top);
            BuildHintAndBanner(_bottom);
            Fit();
            PlacePlayfield();
        }

        private void ApplyGameplayBackground()
        {
            // The first playable scene was authored before the light Jigsaw redesign.
            // Replace its legacy navy background at runtime and place the aqua fades
            // behind SafeAreaRoot so Main, Progress, and Hard share the current theme.
            Transform safeArea = transform.parent;
            Transform screenRoot = safeArea != null ? safeArea.parent : null;
            if (screenRoot == null) return;

            Transform backgroundTransform = screenRoot.Find("GameplayBackground");
            Image background = backgroundTransform != null
                ? backgroundTransform.GetComponent<Image>()
                : null;
            if (background == null)
            {
                var backgroundObject = new GameObject("GameplayBackground",
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                backgroundObject.transform.SetParent(screenRoot, false);
                backgroundObject.transform.SetAsFirstSibling();
                RectTransform backgroundRect = (RectTransform)backgroundObject.transform;
                backgroundRect.anchorMin = Vector2.zero;
                backgroundRect.anchorMax = Vector2.one;
                backgroundRect.offsetMin = Vector2.zero;
                backgroundRect.offsetMax = Vector2.zero;
                background = backgroundObject.GetComponent<Image>();
            }

            background.sprite = null;
            background.color = Hex("C6EFEE");
            background.raycastTarget = false;
            background.transform.SetAsFirstSibling();

            EnsureBackgroundFade(screenRoot, "GameplayTopGlow",
                FaceSprites.Fade(true, Color.white), new Vector2(0f, 0.4f), Vector2.one);
            EnsureBackgroundFade(screenRoot, "GameplayBottomShade",
                FaceSprites.Fade(false, Hex("93D8DD")), Vector2.zero, new Vector2(1f, 0.55f));

            Transform topGlow = screenRoot.Find("GameplayTopGlow");
            Transform bottomShade = screenRoot.Find("GameplayBottomShade");
            if (topGlow != null) topGlow.SetSiblingIndex(1);
            if (bottomShade != null) bottomShade.SetSiblingIndex(2);
        }

        private static void EnsureBackgroundFade(Transform parent, string name, Sprite sprite,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            Transform existing = parent.Find(name);
            RectTransform rect;
            Image image;
            if (existing == null)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(parent, false);
                rect = (RectTransform)go.transform;
                image = go.GetComponent<Image>();
            }
            else
            {
                rect = (RectTransform)existing;
                image = existing.GetComponent<Image>();
            }

            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            image.sprite = sprite;
            image.color = Color.white;
            image.raycastTarget = false;
        }

        // ---- header ---------------------------------------------------------

        private void BuildHeader(RectTransform c)
        {
            Img(c, "PanelShadow", 17f, 43f, 356f, 70f, FaceSprites.Box(356f, 70f, 24f, Hex("0F6B66")));
            Img(c, "Panel", 17f, 38f, 356f, 70f, FaceSprites.Box(356f, 70f, 24f, Hex("2EC4B6")));
            Img(c, "PanelGloss", 23f, 41f, 344f, 26f,
                FaceSprites.Box(344f, 26f, 13f, new Color(1f, 1f, 1f, 0.14f)));

            Img(c, "Inset", 115f, 47f, 168f, 52f, FaceSprites.Box(168f, 52f, 18f, Ink));
            LevelLabel = Txt(c, "LevelLabel", "LEVEL 11", 115f, 49f, 168f, 32f, 26, Color.white,
                TextAnchor.MiddleCenter);
            Img(c, "CoinIcon", 178f, 83f, 14f, 14f, FaceSprites.Ellipse(14f, 14f, Gold));
            CurrencyLabel = Txt(c, "CurrencyLabel", "655", 196f, 80f, 60f, 20f, 13, Gold,
                TextAnchor.MiddleLeft);

            Image pause = Img(c, "PauseButton", 315f, 49f, 48f, 48f, FaceSprites.Ellipse(48f, 48f, Hex("1B8A93")));
            pause.raycastTarget = true;
            Img(c, "PauseBarL", 330f, 65f, 5f, 16f, FaceSprites.Box(5f, 16f, 2.5f, Color.white));
            Img(c, "PauseBarR", 343f, 65f, 5f, 16f, FaceSprites.Box(5f, 16f, 2.5f, Color.white));
            PauseButton = pause.gameObject.AddComponent<Button>();
            PauseButton.targetGraphic = pause;

            // Railey leans over the panel's top-left corner; his lower body is cut 22 px inside it
            RectTransform railey = NewRect("Railey", c);
            Place(railey, 26f, 16f, 84f, 84f);
            railey.gameObject.AddComponent<RaileyAvatarView>().Build(84f, RaileyMood.Thinking);

            Image hardBadge = Img(c, "HardBadge", 129f, 20f, 76f, 22f,
                FaceSprites.Box(76f, 22f, 11f, Hex("E5484D")));
            hardBadge.color = Color.white;
            HardBadge = hardBadge.gameObject;
            Txt(c, "HardBadgeText", "HARD", 129f, 20f, 76f, 22f, 12, Color.white,
                TextAnchor.MiddleCenter);
            HardBadge.SetActive(false);
        }

        // ---- progress strip -------------------------------------------------

        private void BuildProgress(RectTransform c)
        {
            Img(c, "ProgressTrack", 52f, 149f, 286f, 6f, FaceSprites.Box(286f, 6f, 3f, Hex("A9D4D8")));

            float[] xs = { 34f, 104f, 174f, 244f };
            ProgressLabels = new Text[4];
            ProgressNodes = new Image[4];
            Sprite disc = FaceSprites.Ellipse(36f, 36f, Color.white);
            Sprite ring = FaceSprites.Ring(36f, 3f, Hex("1B8A93"));
            for (int i = 0; i < 4; i++)
            {
                ProgressNodes[i] = Img(c, "ProgressNode_" + i, xs[i], 134f, 36f, 36f, disc);
                ProgressNodes[i].color = i == 0 ? Orange : Ink;
                Img(c, "NodeRing_" + i, xs[i], 134f, 36f, 36f, ring);
                ProgressLabels[i] = Txt(c, "LevelNumber_" + i, (11 + i).ToString(), xs[i], 134f, 36f, 36f,
                    16, i == 0 ? Hex("3A2A00") : Hex("CFF1F0"), TextAnchor.MiddleCenter);
            }

            // Reward chest, drawn from boxes
            Img(c, "ChestBody", 318f, 144f, 36f, 26f, FaceSprites.Box(36f, 26f, 6f, Hex("9A5FE0")));
            Img(c, "ChestLid", 318f, 144f, 36f, 9f, FaceSprites.Box(36f, 9f, 5f, Hex("B98BFF")));
            Img(c, "ChestBand", 331f, 142f, 10f, 28f, FaceSprites.Box(10f, 28f, 2f, Gold));
            Img(c, "ChestLock", 333f, 153f, 6f, 7f, FaceSprites.Box(6f, 7f, 2f, Hex("A86A00")));
            Image chestHit = Img(c, "RewardChest", 312f, 128f, 48f, 48f,
                FaceSprites.Box(48f, 48f, 12f, new Color(1f, 1f, 1f, 0f)));
            chestHit.raycastTarget = true;
            RewardChestButton = chestHit.gameObject.AddComponent<Button>();
            RewardChestButton.targetGraphic = chestHit;
        }

        // ---- remove ads tab -------------------------------------------------

        private void BuildNoAdsTab(RectTransform c)
        {
            // The tab is wider than the screen edge so only its left side is rounded
            Img(c, "NoAdsShadow", 314f, 200f, 106f, 64f, FaceSprites.Box(106f, 64f, 32f, Hex("0F5666")));
            Image tab = Img(c, "NoAdsButton", 314f, 196f, 106f, 64f, FaceSprites.Box(106f, 64f, 32f, Hex("1B8A93")));
            tab.raycastTarget = true;
            NoAdsButton = tab.gameObject.AddComponent<Button>();
            NoAdsButton.targetGraphic = tab;

            Img(c, "NoAdsRing", 330f, 206f, 44f, 44f, FaceSprites.Ring(44f, 4f, Hex("FF6B6B")));
            Image slash = Img(c, "NoAdsSlash", 350f, 203f, 4f, 50f, FaceSprites.Box(4f, 50f, 2f, Hex("FF6B6B")));
            slash.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            slash.rectTransform.anchoredPosition = new Vector2(352f, -228f);
            slash.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f);
            Txt(c, "NoAdsText", "ADS", 330f, 206f, 44f, 44f, 11, Color.white, TextAnchor.MiddleCenter);
        }

        // ---- hint and banner ------------------------------------------------

        private void BuildHintAndBanner(RectTransform c)
        {
            Img(c, "HintShadow", 157f, 23f, 76f, 76f, FaceSprites.Ellipse(76f, 76f, Hex("0F5666")));
            Image hint = Img(c, "HintButton", 157f, 18f, 76f, 76f, FaceSprites.Ellipse(76f, 76f, Hex("1B8A93")));
            hint.raycastTarget = true;
            HintButton = hint.gameObject.AddComponent<Button>();
            HintButton.targetGraphic = hint;

            // Light bulb: glass, neck and base
            Img(c, "BulbGlass", 182f, 32f, 26f, 26f, FaceSprites.Ellipse(26f, 26f, Gold));
            Img(c, "BulbNeck", 189f, 50f, 12f, 8f, FaceSprites.Box(12f, 8f, 3f, Gold));
            Img(c, "BulbBase", 188f, 60f, 14f, 6f, FaceSprites.Box(14f, 6f, 3f, Hex("B9C2F2")));

            Img(c, "HintBadge", 214f, 10f, 26f, 26f, FaceSprites.Ellipse(26f, 26f, Hex("FF5A5F")));
            HintCountLabel = Txt(c, "HintCount", "1", 214f, 10f, 26f, 26f, 14, Color.white, TextAnchor.MiddleCenter);

            var banner = NewRect("BannerReservation", c);
            Place(banner, 35f, 124f, 320f, 50f);
            Img(banner, "BannerBack", 0f, 0f, 320f, 50f, FaceSprites.Box(320f, 50f, 8f, Hex("FFFFFF")));
            Txt(banner, "BannerText", "Banner ad 320 x 50", 0f, 0f, 320f, 50f, 13, Hex("5E8590"),
                TextAnchor.MiddleCenter);
            BannerReservation = banner.gameObject;
            BannerReservation.SetActive(false);
        }

        // ---- layout ---------------------------------------------------------

        private void Fit()
        {
            Rect r = ((RectTransform)transform).rect;
            _lastSize = r.size;
            float width = r.width > 0f ? r.width : Screen.width;
            float height = r.height > 0f ? r.height : Screen.height;
            float scale = Mathf.Max(0.01f, Mathf.Min(width / DesignWidth, height / DesignHeight));
            if (_top != null) _top.localScale = Vector3.one * scale;
            if (_bottom != null) _bottom.localScale = Vector3.one * scale;
        }

        // Moves the board area and the piece tray to the design's vertical positions
        private void PlacePlayfield()
        {
            Transform parent = transform.parent;
            if (parent == null) return;

            LightBackground();

            var board = parent.Find("BoardViewport") as RectTransform;
            if (board != null)
            {
                board.anchorMin = new Vector2(0.06f, 0.42f);
                board.anchorMax = new Vector2(0.94f, 0.74f);
                board.offsetMin = board.offsetMax = Vector2.zero;
            }

            var tray = parent.Find("PieceTray") as RectTransform;
            if (tray != null)
            {
                tray.anchorMin = new Vector2(0.04f, 0.25f);
                tray.anchorMax = new Vector2(0.96f, 0.385f);
                tray.offsetMin = tray.offsetMax = Vector2.zero;
                Image back = tray.GetComponent<Image>();
                if (back != null) back.color = new Color(1f, 1f, 1f, 0.55f);
            }
        }

        // Light aqua backdrop with a pale glow at the top, replacing the scene's dark gameplay background
        private void LightBackground()
        {
            for (Transform t = transform.parent; t != null; t = t.parent)
            {
                var bgTransform = t.Find("GameplayBackground") as RectTransform;
                if (bgTransform == null) continue;
                Image bg = bgTransform.GetComponent<Image>();
                if (bg != null) bg.color = Hex("C6EFEE");
                if (bgTransform.Find("TopGlow") == null)
                {
                    RectTransform glow = NewRect("TopGlow", bgTransform);
                    glow.anchorMin = new Vector2(0f, 0.4f);
                    glow.anchorMax = Vector2.one;
                    glow.offsetMin = glow.offsetMax = Vector2.zero;
                    Image g = glow.gameObject.AddComponent<Image>();
                    g.sprite = FaceSprites.Fade(true, Color.white);
                    g.color = new Color(0.95f, 0.99f, 0.98f, 1f);
                    g.raycastTarget = false;
                }
                return;
            }
        }

        // ---- helpers --------------------------------------------------------

        private static RectTransform NewRect(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static Image Img(RectTransform parent, string name, float x, float y, float w, float h, Sprite sprite)
        {
            RectTransform rt = NewRect(name, parent);
            Place(rt, x, y, w, h);
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static Text Txt(RectTransform parent, string name, string value, float x, float y, float w, float h,
            int size, Color color, TextAnchor anchor)
        {
            RectTransform rt = NewRect(name, parent);
            Place(rt, x, y, w, h);
            Text text = rt.gameObject.AddComponent<Text>();
            UiFont.Apply(text, null, FontStyle.Bold);
            LocalizedUiText.Bind(text, value);
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }
    }
}
