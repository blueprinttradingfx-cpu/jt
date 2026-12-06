using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Presentation;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Builds the official Level Complete modal composition. The +25 display matches the current endless-level and daily-completion coin rewards.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class LevelCompleteLayout : MonoBehaviour
    {
        [SerializeField] private Font displayFont;
        public event Action NextLevelPressed;

        private bool _built;
        private readonly RectTransform[] _stars = new RectTransform[3];
        private readonly Vector3[] _starRestScales = new Vector3[3];
        private Coroutine _celebrationRoutine;

        private void Awake()
        {
            Build();
        }

        public void SetDailyChallengeMode(bool daily)
        {
            if (!_built) Build();
            Text title = transform.Find("ResultPanel/Title")?.GetComponent<Text>();
            Text action = transform.Find("ResultPanel/NextLevelButton/NextLevelText")?.GetComponent<Text>();
            if (title != null) LocalizedUiText.Bind(title, daily ? "DAILY COMPLETE!" : "ALL CATS PURRING!");
            if (action != null) LocalizedUiText.Bind(action, daily ? "Back to Daily" : "Next level");
            Text reward = transform.Find("ResultPanel/Reward")?.GetComponent<Text>();
            if (reward != null) LocalizedUiText.Bind(reward, "+25");
        }

        public void SetHardModeReward(int bonusCoins)
        {
            if (!_built) Build();
            Text title = transform.Find("ResultPanel/Title")?.GetComponent<Text>();
            Text action = transform.Find("ResultPanel/NextLevelButton/NextLevelText")?.GetComponent<Text>();
            Text reward = transform.Find("ResultPanel/Reward")?.GetComponent<Text>();
            if (title != null) LocalizedUiText.Bind(title, "HARD COMPLETE!");
            if (action != null) LocalizedUiText.Bind(action, "Next Hard level");
            if (reward != null) LocalizedUiText.Bind(reward, bonusCoins > 0 ? "+25 +" + bonusCoins : "+25");
        }

        public void PlayCelebration()
        {
            if (!_built) Build();
            if (_celebrationRoutine != null)
                StopCoroutine(_celebrationRoutine);
            GameplayFeedback.RaiseCoinsGained();
            _celebrationRoutine = null;

            if (UiMotionPreferences.ReduceMotion)
            {
                for (int i = 0; i < _stars.Length; i++)
                    if (_stars[i] != null) _stars[i].localScale = _starRestScales[i];
                return;
            }

            _celebrationRoutine = StartCoroutine(AnimateStars());
        }

        private IEnumerator AnimateStars()
        {
            for (int i = 0; i < _stars.Length; i++)
                if (_stars[i] != null) _stars[i].localScale = Vector3.zero;

            for (int i = 0; i < _stars.Length; i++)
            {
                RectTransform star = _stars[i];
                if (star == null) continue;

                Vector3 resting = _starRestScales[i];
                star.localScale = Vector3.zero;
                float elapsed = 0f;
                const float duration = 0.24f;

                while (elapsed < duration && star != null)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float progress = Mathf.Clamp01(elapsed / duration);
                    float eased = 1f - Mathf.Pow(1f - progress, 3f);
                    float overshoot = 1f + 0.14f * Mathf.Sin(progress * Mathf.PI);
                    star.localScale = resting * (eased * overshoot);
                    yield return null;
                }

                if (star != null) star.localScale = resting;
                GameplayFeedback.RaiseStarAwarded(i);
                float pause = 0.055f;
                while (pause > 0f)
                {
                    pause -= Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            _celebrationRoutine = null;
        }

        public void Build()
        {
            if (_built) return;
            _built = true;

            RectTransform host = (RectTransform)transform;
            Image dim = ImageObject("Dim", host, new Color(0.17f, 0.09f, 0.04f, 0.55f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            RectTransform panelShadow = RectObject("ResultPanelShadow", host);
            Place(panelShadow, 30f, 238f, 330f, 380f);
            Image shadow = panelShadow.gameObject.AddComponent<Image>();
            shadow.sprite = CozySprites.Tintable(330f, 380f, 26f, false);
            shadow.type = Image.Type.Simple;
            shadow.color = Hex("D9A877");
            shadow.raycastTarget = false;

            RectTransform panel = RectObject("ResultPanel", host);
            Place(panel, 30f, 230f, 330f, 380f);
            Image panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = CozySprites.Tintable(330f, 380f, 26f, true);
            panelImage.type = Image.Type.Simple;
            panelImage.color = Hex("FFFBF2");

            // Railey sits on the top edge of the panel; his lower body is cut 20 px inside it
            RectTransform railey = RectObject("Railey", panel);
            Place(railey, 105f, -100f, 120f, 120f);
            railey.gameObject.AddComponent<MascotCatView>().BuildLocked(120f, CatMood.Cheer);

            Label("Title", panel, "ALL CATS PURRING!", 12f, 74f, 306f, 42f,
                28, Hex("A84A10"), TextAnchor.MiddleCenter, FontStyle.Bold);

            // Three rating stars, drawn (no font glyph)
            Sprite star = FaceSprites.Star5(52f, Gold);
            for (int n = 0; n < 3; n++)
            {
                RectTransform s = RectObject("Star" + n, panel);
                Place(s, 79f + n * 60f, 122f, 52f, 52f);
                _stars[n] = s;
                _starRestScales[n] = s.localScale;
                Image si = s.gameObject.AddComponent<Image>();
                si.sprite = star;
                si.raycastTarget = false;
            }

            // Reward: drawn coin and amount. Visual only until an economy exists.
            RectTransform coin = RectObject("RewardCoin", panel);
            Place(coin, 112f, 188f, 28f, 28f);
            Image coinImage = coin.gameObject.AddComponent<Image>();
            coinImage.sprite = FaceSprites.Ellipse(28f, 28f, Gold);
            coinImage.raycastTarget = false;
            Label("Reward", panel, "+25", 150f, 182f, 100f, 40f,
                25, Hex("A84A10"), TextAnchor.MiddleLeft, FontStyle.Bold);

            RectTransform nextShadow = RectObject("NextLevelShadow", panel);
            Place(nextShadow, 55f, 263f, 220f, 54f);
            Image nextShadowImage = nextShadow.gameObject.AddComponent<Image>();
            nextShadowImage.sprite = CozySprites.Tintable(220f, 54f, 22f, false);
            nextShadowImage.type = Image.Type.Simple;
            nextShadowImage.color = Hex("0E6F66");
            nextShadowImage.raycastTarget = false;

            RectTransform next = RectObject("NextLevelButton", panel);
            Place(next, 55f, 258f, 220f, 54f);
            Image nextImage = next.gameObject.AddComponent<Image>();
            nextImage.sprite = CozySprites.Tintable(220f, 54f, 22f, true);
            nextImage.type = Image.Type.Simple;
            nextImage.color = Hex("1FB8A6");
            Button button = next.gameObject.AddComponent<Button>();
            button.targetGraphic = nextImage;
            button.onClick.AddListener(() => UiEventDispatcher.Raise(NextLevelPressed, this));
            Label("NextLevelText", next, "Next level", 0f, 0f, 220f, 54f,
                20, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        private Text Label(string name, RectTransform parent, string value, float x, float y,
            float width, float height, int size, Color color, TextAnchor anchor,
            FontStyle style = FontStyle.Bold)
        {
            RectTransform rt = RectObject(name, parent);
            Place(rt, x, y, width, height);
            Text text = rt.gameObject.AddComponent<Text>();
            UiFont.Apply(text, displayFont, style);
            LocalizedUiText.Bind(text, value);
            text.fontSize = size;
                        text.color = color;
            text.alignment = anchor;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static Image ImageObject(string name, RectTransform parent, Color color)
        {
            RectTransform rt = RectObject(name, parent);
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform RectObject(string name, RectTransform parent)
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

        private static readonly Color Gold = new Color(1f, 0.847f, 0.29f, 1f);
    }
}
