using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Presentation;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Builds the gameplay HUD in the cozy cat style (ai/design/cozy-cats): a wooden header plank
    /// with the animated orange mascot cat, the level and balance in an inset box and a round pause
    /// button; the level progress strip with the pink reward chest; the Remove ads tab; a speaker
    /// toggle; the hint button with its count badge; and the banner reservation.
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
        public Button UndoButton { get; private set; }
        public GameObject UndoIcon { get; private set; }
        public Button SoundButton { get; private set; }
        public MascotCatView Mascot { get; private set; }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public Button AutoPlayButton { get; private set; }
#endif
        public Text HintCountLabel { get; private set; }
        public Image HintBadge { get; private set; }
        public GameObject BannerReservation { get; private set; }

        private RectTransform _top, _bottom;
        private bool _built;
        private Vector2 _lastSize;

        private static readonly Color Ink = CozyPalette.BrownDeep;
        private static readonly Color Gold = CozyPalette.Gold;
        private static readonly Color Orange = CozyPalette.Orange;
        private static readonly Color Cream = CozyPalette.Cream;
        private static readonly Color Plank = CozyPalette.Brown;
        private static readonly Color PlankDark = CozyPalette.BrownDark;

        private GameObject _soundWaves, _soundSlash;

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
            BuildSoundButton(_top);
            BuildHintAndBanner(_bottom);
            Fit();
            PlacePlayfield();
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
            Img(c, "PanelShadow", 17f, 43f, 356f, 70f, FaceSprites.Box(356f, 70f, 24f, PlankDark));
            Img(c, "Panel", 17f, 38f, 356f, 70f, FaceSprites.Box(356f, 70f, 24f, Plank));
            Img(c, "PanelGloss", 23f, 41f, 344f, 26f,
                FaceSprites.Box(344f, 26f, 13f, new Color(1f, 1f, 1f, 0.14f)));

            Img(c, "Inset", 115f, 47f, 168f, 52f, FaceSprites.Box(168f, 52f, 18f, Ink));
            LevelLabel = Txt(c, "LevelLabel", "LEVEL 11", 115f, 49f, 168f, 32f, 26, Cream,
                TextAnchor.MiddleCenter);
            Img(c, "CoinIcon", 178f, 83f, 14f, 14f, FaceSprites.Ellipse(14f, 14f, Gold));
            CurrencyLabel = Txt(c, "CurrencyLabel", "655", 196f, 80f, 60f, 20f, 13, Gold,
                TextAnchor.MiddleLeft);

            Image pause = Img(c, "PauseButton", 315f, 49f, 48f, 48f, FaceSprites.Ellipse(48f, 48f, PlankDark));
            pause.raycastTarget = true;
            Img(c, "PauseBarL", 330f, 65f, 5f, 16f, FaceSprites.Box(5f, 16f, 2.5f, Cream));
            Img(c, "PauseBarR", 343f, 65f, 5f, 16f, FaceSprites.Box(5f, 16f, 2.5f, Cream));
            PauseButton = pause.gameObject.AddComponent<Button>();
            PauseButton.targetGraphic = pause;

            // The mascot cat leans over the plank's top-left corner; its lower body is cut inside it
            RectTransform mascot = NewRect("MascotCat", c);
            Place(mascot, 26f, 16f, 84f, 84f);
            Mascot = mascot.gameObject.AddComponent<MascotCatView>();
            Mascot.Build(84f);

            Image hardBadge = Img(c, "HardBadge", 161f, 18f, 76f, 22f,
                FaceSprites.Box(76f, 22f, 11f, Hex("E5484D")));
            hardBadge.color = Color.white;
            HardBadge = hardBadge.gameObject;
            Txt(c, "HardBadgeText", "HARD", 161f, 18f, 76f, 22f, 12, Color.white,
                TextAnchor.MiddleCenter);
            HardBadge.SetActive(false);
        }

        // ---- progress strip -------------------------------------------------

        private void BuildProgress(RectTransform c)
        {
            Img(c, "ProgressTrack", 52f, 149f, 286f, 6f, FaceSprites.Box(286f, 6f, 3f, CozyPalette.TrackWood));

            float[] xs = { 34f, 104f, 174f, 244f };
            ProgressLabels = new Text[4];
            ProgressNodes = new Image[4];
            Sprite disc = FaceSprites.Ellipse(36f, 36f, Color.white);
            Sprite ring = FaceSprites.Ring(36f, 3f, PlankDark);
            for (int i = 0; i < 4; i++)
            {
                ProgressNodes[i] = Img(c, "ProgressNode_" + i, xs[i], 134f, 36f, 36f, disc);
                ProgressNodes[i].color = i == 0 ? Orange : Plank;
                Img(c, "NodeRing_" + i, xs[i], 134f, 36f, 36f, ring);
                ProgressLabels[i] = Txt(c, "LevelNumber_" + i, (11 + i).ToString(), xs[i], 134f, 36f, 36f,
                    16, i == 0 ? Hex("3A2A00") : Cream, TextAnchor.MiddleCenter);
            }

            // Reward chest, drawn from boxes
            Img(c, "ChestBody", 318f, 144f, 36f, 26f, FaceSprites.Box(36f, 26f, 6f, CozyPalette.RugPink));
            Img(c, "ChestLid", 318f, 144f, 36f, 9f, FaceSprites.Box(36f, 9f, 5f, CozyPalette.RugLight));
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
            // A compact pill fully inside the safe area, so the ring, slash and label stay centred on it.
            const float x = 322f, y = 204f, w = 62f, h = 46f;
            float cx = x + (w * 0.5f), cy = y + (h * 0.5f);
            Img(c, "NoAdsShadow", x, y + 4f, w, h, FaceSprites.Box(w, h, h * 0.5f, PlankDark));
            Image tab = Img(c, "NoAdsButton", x, y, w, h, FaceSprites.Box(w, h, h * 0.5f, Plank));
            tab.raycastTarget = true;
            NoAdsButton = tab.gameObject.AddComponent<Button>();
            NoAdsButton.targetGraphic = tab;

            const float ring = 34f;
            Color red = Hex("FF6B6B");
            Img(c, "NoAdsRing", cx - (ring * 0.5f), cy - (ring * 0.5f), ring, ring, FaceSprites.Ring(ring, 3.5f, red));
            Image slash = Img(c, "NoAdsSlash", cx - 1.75f, cy - 17f, 3.5f, 34f, FaceSprites.Box(3.5f, 34f, 1.75f, red));
            Rotate(slash, -45f);
            Text label = Txt(c, "NoAdsText", "ADS", cx - (ring * 0.5f), cy - (ring * 0.5f), ring, ring, 10, Cream,
                TextAnchor.MiddleCenter);
            label.raycastTarget = false;
        }

        // ---- sound toggle ---------------------------------------------------

        // A round speaker button at the board's top-left. The controller owns the behaviour.
        private void BuildSoundButton(RectTransform c)
        {
            Img(c, "SoundShadow", 12f, 202f, 56f, 56f, FaceSprites.Ellipse(56f, 56f, PlankDark));
            Image face = Img(c, "SoundButton", 12f, 197f, 56f, 56f, FaceSprites.Ellipse(56f, 56f, Plank));
            face.raycastTarget = true;
            SoundButton = face.gameObject.AddComponent<Button>();
            SoundButton.targetGraphic = face;

            // Speaker sits left of centre so the larger sound waves have room on the right.
            Img(c, "SpeakerBody", 19f, 217f, 9f, 16f, FaceSprites.Box(9f, 16f, 2f, Cream));
            Img(c, "SpeakerCone", 26f, 212f, 13f, 26f, FaceSprites.Box(13f, 26f, 4f, Cream));

            var waves = NewRect("SpeakerWaves", c);
            Place(waves, 0f, 0f, 1f, 1f);
            Image wave1 = Img(waves, "Wave1", 42f, 218f, 14f, 14f, FaceSprites.Arch(14f, 14f, 3f, Cream));
            Rotate(wave1, -90f);
            Image wave2 = Img(waves, "Wave2", 45f, 215f, 20f, 20f, FaceSprites.Arch(20f, 20f, 3f, Cream));
            Rotate(wave2, -90f);
            _soundWaves = waves.gameObject;

            Image slash = Img(c, "SpeakerSlash", 38f, 205f, 4f, 40f, FaceSprites.Box(4f, 40f, 2f, Cream));
            Rotate(slash, -45f);
            _soundSlash = slash.gameObject;
            _soundSlash.SetActive(false);
        }

        // Rotates an image about its own centre (images are placed with a top-left pivot).
        private static void Rotate(Image image, float degrees)
        {
            RectTransform rt = image.rectTransform;
            Vector2 centre = rt.anchoredPosition + new Vector2(rt.sizeDelta.x * 0.5f, -rt.sizeDelta.y * 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = centre;
            rt.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }

        /// <summary>Shows the speaker with sound waves (on) or struck through (off).</summary>
        public void SetSoundIcon(bool soundOn)
        {
            if (_soundWaves != null) _soundWaves.SetActive(soundOn);
            if (_soundSlash != null) _soundSlash.SetActive(!soundOn);
        }

        // ---- hint and banner ------------------------------------------------

        private void BuildHintAndBanner(RectTransform c)
        {
            BuildUndoButton(c);
            Img(c, "HintShadow", 157f, 23f, 76f, 76f, FaceSprites.Ellipse(76f, 76f, PlankDark));
            Image hint = Img(c, "HintButton", 157f, 18f, 76f, 76f, FaceSprites.Ellipse(76f, 76f, Plank));
            hint.raycastTarget = true;
            HintButton = hint.gameObject.AddComponent<Button>();
            HintButton.targetGraphic = hint;

            // Light bulb: glass, neck and base
            Img(c, "BulbGlass", 182f, 32f, 26f, 26f, FaceSprites.Ellipse(26f, 26f, Gold));
            Img(c, "BulbNeck", 189f, 50f, 12f, 8f, FaceSprites.Box(12f, 8f, 3f, Gold));
            Img(c, "BulbBase", 188f, 60f, 14f, 6f, FaceSprites.Box(14f, 6f, 3f, Hex("E8D2AA")));

            HintBadge = Img(c, "HintBadge", 211f, 8f, 32f, 28f, FaceSprites.Box(32f, 28f, 14f, Color.white));
            HintBadge.color = Hex("FF5A5F");
            HintCountLabel = Txt(c, "HintCount", "1", 211f, 8f, 32f, 28f, 14, Color.white, TextAnchor.MiddleCenter);

            BuildFloorProps(c);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Image autoPlay = Img(c, "AutoPlayButton", 14f, 100f, 78f, 28f,
                FaceSprites.Box(78f, 28f, 10f, PlankDark));
            autoPlay.raycastTarget = true;
            AutoPlayButton = autoPlay.gameObject.AddComponent<Button>();
            AutoPlayButton.targetGraphic = autoPlay;
            Text autoPlayLabel = Txt(autoPlay.rectTransform, "Label", "AUTO",
                0f, 0f, 78f, 28f, 13, Color.white, TextAnchor.MiddleCenter);
            autoPlayLabel.raycastTarget = false;
#endif

            var banner = NewRect("BannerReservation", c);
            Place(banner, 35f, 124f, 320f, 50f);
            Img(banner, "BannerBack", 0f, 0f, 320f, 50f, FaceSprites.Box(320f, 50f, 8f, CozyPalette.CreamPanel));
            Txt(banner, "BannerText", "Banner ad 320 x 50", 0f, 0f, 320f, 50f, 13, Hex("7A5238"),
                TextAnchor.MiddleCenter);
            BannerReservation = banner.gameObject;
            BannerReservation.SetActive(false);
        }

        // Yarn ball bottom-left and a potted flower bottom-right, like the design's floor props.
        private static void BuildFloorProps(RectTransform c)
        {
            CozyProps.Yarn(c, 16f, 24f, 60f);
            CozyProps.Flower(c, 306f, 10f);
        }

        // A round "take back" button left of the hint bulb: an open ring with an arrowhead.
        private void BuildUndoButton(RectTransform c)
        {
            const float x = 84f, y = 26f, d = 60f;
            float cx = x + (d * 0.5f), cy = y + (d * 0.5f);
            Img(c, "UndoShadow", x, y + 5f, d, d, FaceSprites.Ellipse(d, d, PlankDark));
            Image face = Img(c, "UndoButton", x, y, d, d, FaceSprites.Ellipse(d, d, Plank));
            face.raycastTarget = true;
            UndoButton = face.gameObject.AddComponent<Button>();
            UndoButton.targetGraphic = face;

            const float ring = 28f;
            var icon = NewRect("UndoIcon", c);
            Place(icon, 0f, 0f, 1f, 1f);
            Img(icon, "UndoRing", cx - (ring * 0.5f), cy - (ring * 0.5f), ring, ring, FaceSprites.Ring(ring, 4.5f, Cream));
            // Gap in the ring at the upper left, closed off by a plank-coloured patch, then the arrowhead.
            Img(icon, "UndoGap", cx - 15f, cy - 15f, 11f, 11f, FaceSprites.Box(11f, 11f, 0f, Plank));
            Image head = Img(icon, "UndoHead", cx - 15f, cy - 10f, 11f, 11f, FaceSprites.Box(11f, 11f, 2.5f, Cream));
            Rotate(head, 45f);
            UndoIcon = icon.gameObject;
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
                if (back != null)
                {
                    // Each cat gets its own cushion tile (PieceTrayLayout), so the panel itself is invisible.
                    back.sprite = null;
                    back.color = new Color(1f, 1f, 1f, 0f);
                }
            }
        }

        // Light aqua Jigsaw backdrop with the approved top glow and bottom shade.
        private void LightBackground()
        {
            for (Transform t = transform.parent; t != null; t = t.parent)
            {
                var bgTransform = t.Find("GameplayBackground") as RectTransform;
                if (bgTransform == null) continue;

                Image background = bgTransform.GetComponent<Image>();
                if (background != null)
                {
                    // Warm wood floor planks, with window light at the top and shade at the bottom.
                    background.sprite = CozySprites.WoodFloor();
                    background.type = Image.Type.Tiled;
                    background.color = Color.white;
                    background.raycastTarget = false;
                }

                EnsureBackgroundFade(bgTransform, "TopGlow",
                    FaceSprites.Fade(true, new Color(1f, 0.95f, 0.8f)), new Vector2(0f, 0.4f), Vector2.one);
                EnsureBackgroundFade(bgTransform, "BottomShade",
                    FaceSprites.Fade(false, Hex("B9742F")), Vector2.zero, new Vector2(1f, 0.55f));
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
