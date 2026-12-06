using JT.Runtime.Flow;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JT.Runtime.Presentation
{
    /// <summary>
    /// The orange HUD cat that peeks over the header plank. In auto mode it loops through moods
    /// (happy, thinking, wink, thinking). It also reacts to what the player does through
    /// <see cref="GameplayFeedback"/>: surprise on pick-up, a wink or worry while hovering the board,
    /// a cheerful jump on a placement, a sad shake on a rejected drop, a nod on a hint.
    /// Idle: breathing bob, blinking and ear twitch. View only; not verified in Unity.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class MascotCatView : MonoBehaviour, IPointerClickHandler
    {
        public enum Motion { None, Jump, Shake, Pop, Nod }

        private static readonly CatMood[] LoopMoods =
            { CatMood.Happy, CatMood.Thinking, CatMood.Wink, CatMood.Thinking };

        private const float LoopSeconds = 2.6f;

        private float _s;
        private bool _built;
        private RectTransform _rig, _head, _earL, _earR;
        private CatFaceRig _face;
        private GameObject _sparkles;
        private bool _subscribed;

        private float _clock, _loopT;
        private int _loopIndex;
        private CatMood _loopMood = CatMood.Happy;
        private float _holdT;
        private Motion _motion;
        private float _motionT = 1f;
        private float _blinkIn = 2f, _blinkT = -1f;
        private float _earIn = 3f, _earT = -1f;

        /// <summary>Holds one mood and stops the auto loop (used on dialogs, where the cat reacts to the outcome).</summary>
        public void LockMood(CatMood mood)
        {
            _lockLoop = true;
            _loopMood = mood;
            if (_built) ApplyMood(mood);
        }

        /// <summary>Build and hold a mood in one call.</summary>
        public void BuildLocked(float size, CatMood mood, int furIndex = 0)
        {
            Build(size, furIndex);
            LockMood(mood);
        }

        private bool _lockLoop;

        public CatMood Mood => _face != null ? _face.Mood : CatMood.Happy;

        /// <summary>Builds into this object's RectTransform. size is the square the cat peeks out of, in design px.</summary>
        public void Build(float size, int furIndex = 0)
        {
            if (_built) return;
            _built = true;
            _s = size;

            var root = (RectTransform)transform;
            root.sizeDelta = new Vector2(size, size);

            // The body runs past the bottom of the square, so it is cut there; the window has
            // headroom on the top and sides so jumps and sparkles are not clipped.
            RectTransform window = NewRect("Window", root);
            window.anchorMin = Vector2.zero;
            window.anchorMax = Vector2.one;
            window.offsetMin = new Vector2(-0.2f * size, 0f);
            window.offsetMax = new Vector2(0.2f * size, 0.3f * size);
            window.gameObject.AddComponent<RectMask2D>();

            _rig = NewRect("Rig", window);
            _rig.pivot = new Vector2(0.5f, 0f);
            _rig.anchorMin = Vector2.zero;
            _rig.anchorMax = Vector2.one;
            _rig.offsetMin = new Vector2(0.2f * size, 0f);
            _rig.offsetMax = new Vector2(-0.2f * size, -0.3f * size);

            Color fur = CozyPalette.Fur(furIndex).Body;
            Color shade = CozyPalette.Fur(furIndex).Shade;

            // Proportions follow the design's cat: a round head about three quarters of the width,
            // narrow shoulders, small cream paws and ears that sit on top of the head.
            Part(_rig, "Body", 0.5f, 0.13f, 0.6f, 0.46f, FaceSprites.Ellipse(size * 0.6f, size * 0.46f, fur));
            Part(_rig, "PawL", 0.37f, 0.07f, 0.16f, 0.12f, FaceSprites.Ellipse(size * 0.16f, size * 0.12f, CozyPalette.Cream));
            Part(_rig, "PawR", 0.63f, 0.07f, 0.16f, 0.12f, FaceSprites.Ellipse(size * 0.16f, size * 0.12f, CozyPalette.Cream));

            _head = Part(_rig, "Head", 0.5f, 0.45f, 0.76f, 0.66f, FaceSprites.Ellipse(size * 0.76f, size * 0.66f, fur));
            _earL = EarPart(_rig, "EarL", 0.29f, 0.79f, fur, CozyPalette.Fur(furIndex).InnerEar, 8f);
            _earR = EarPart(_rig, "EarR", 0.71f, 0.79f, fur, CozyPalette.Fur(furIndex).InnerEar, -8f);

            Sprite bar = FaceSprites.Box(size * 0.05f, size * 0.13f, size * 0.025f, new Color(shade.r, shade.g, shade.b, 0.7f));
            Part(_head, "Stripe0", 0.4f, 0.9f, 0.05f, 0.13f, bar);
            Part(_head, "Stripe1", 0.5f, 0.93f, 0.05f, 0.13f, bar);
            Part(_head, "Stripe2", 0.6f, 0.9f, 0.05f, 0.13f, bar);

            _face = new CatFaceRig(NewRect("Face", _head), size * 0.64f, CozyPalette.Ink);
            ((RectTransform)_head.Find("Face")).anchoredPosition = new Vector2(0f, -size * 0.02f);

            _sparkles = NewRect("Sparkles", _rig).gameObject;
            var sp = (RectTransform)_sparkles.transform;
            sp.anchorMin = Vector2.zero;
            sp.anchorMax = Vector2.one;
            sp.offsetMin = sp.offsetMax = Vector2.zero;
            Part(sp, "StarGold", 0.08f, 0.82f, 0.16f, 0.16f, FaceSprites.Star(size * 0.16f, CozyPalette.Gold));
            Part(sp, "StarPink", 0.92f, 0.78f, 0.12f, 0.12f, FaceSprites.Star(size * 0.12f, CozyPalette.Pink));
            _sparkles.SetActive(false);

            _clock = Random.value * 10f;
            ApplyMood(CatMood.Happy);
            Subscribe();
        }

        private int _tapIndex;

        private static readonly (CatMood mood, Motion motion)[] TapReactions =
        {
            (CatMood.Cheer, Motion.Jump), (CatMood.Surprised, Motion.Pop),
            (CatMood.Wink, Motion.Nod), (CatMood.Happy, Motion.Jump)
        };

        /// <summary>Makes the cat tappable: a tap plays a little mood and motion and a soft tap sound.</summary>
        public void EnableTouch()
        {
            if (!_built || transform.Find("TouchHit") != null) return;
            RectTransform hit = NewRect("TouchHit", (RectTransform)transform);
            hit.anchorMin = Vector2.zero;
            hit.anchorMax = Vector2.one;
            hit.offsetMin = hit.offsetMax = Vector2.zero;
            Image image = hit.gameObject.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = true;
            _tapIndex = Random.Range(0, TapReactions.Length);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (transform.Find("TouchHit") == null) return;
            var reaction = TapReactions[_tapIndex++ % TapReactions.Length];
            React(reaction.mood, reaction.motion, 1.4f);
            GameplayFeedback.RaiseUiTapped();
        }

        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();
        private void OnDestroy() => Unsubscribe();

        private void Subscribe()
        {
            if (!Application.isPlaying || !_built || _subscribed || !isActiveAndEnabled) return;
            _subscribed = true;
            GameplayFeedback.PiecePicked += HandlePicked;
            GameplayFeedback.PlacementHover += HandleHover;
            GameplayFeedback.PiecePlotted += HandlePlotted;
            GameplayFeedback.PieceRejected += HandleRejected;
            GameplayFeedback.HintShown += HandleHint;
            GameplayFeedback.LevelRestarted += HandleRestarted;
            GameplayFeedback.PlacementUndone += HandleUndone;
            GameplayFeedback.GameOverShown += HandleGameOver;
            GameplayFeedback.LevelPresented += HandlePresented;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            GameplayFeedback.PiecePicked -= HandlePicked;
            GameplayFeedback.PlacementHover -= HandleHover;
            GameplayFeedback.PiecePlotted -= HandlePlotted;
            GameplayFeedback.PieceRejected -= HandleRejected;
            GameplayFeedback.HintShown -= HandleHint;
            GameplayFeedback.LevelRestarted -= HandleRestarted;
            GameplayFeedback.PlacementUndone -= HandleUndone;
            GameplayFeedback.GameOverShown -= HandleGameOver;
            GameplayFeedback.LevelPresented -= HandlePresented;
        }

        // ---- reactions ---------------------------------------------------------

        /// <summary>Shows a mood with a motion, overriding the auto loop for holdSeconds.</summary>
        public void React(CatMood mood, Motion motion, float holdSeconds = 1.7f)
        {
            if (this == null || !_built || _face == null) return;
            ApplyMood(mood);
            _holdT = holdSeconds;
            _motion = motion;
            _motionT = 0f;
        }

        private void HandlePicked() => React(CatMood.Surprised, Motion.Pop, 1.2f);
        private void HandleHover(bool valid) => React(valid ? CatMood.Wink : CatMood.Worried, Motion.None, 0.9f);
        private void HandlePlotted(Vector3 worldPosition, bool completesLevel) =>
            React(CatMood.Cheer, Motion.Jump, completesLevel ? 4f : 1.7f);
        private void HandleRejected() => React(CatMood.Sad, Motion.Shake, 1.7f);
        private void HandleHint() => React(CatMood.Wink, Motion.Nod, 1.7f);
        private void HandleGameOver() => React(CatMood.Sad, Motion.Shake, 2f);
        private void HandleUndone() => React(CatMood.Thinking, Motion.Nod, 0.9f);
        private void HandleRestarted() => React(CatMood.Surprised, Motion.Pop, 1.2f);

        private void HandlePresented()
        {
            if (this == null || _face == null) return;
            _holdT = 0f;
            _loopIndex = 0;
            _loopT = 0f;
            ApplyMood(CatMood.Happy);
        }

        private void ApplyMood(CatMood mood)
        {
            if (_face == null) return;
            _face.Apply(mood);
            if (_sparkles != null) _sparkles.SetActive(mood == CatMood.Cheer);
        }

        // ---- animation ---------------------------------------------------------

        private void Update()
        {
            if (!_built) return;
            float dt = Time.unscaledDeltaTime;
            bool calm = UiMotionPreferences.ReduceMotion;
            _clock += dt;

            // Auto mood loop, paused while a reaction is showing.
            if (_holdT > 0f)
            {
                _holdT -= dt;
                if (_holdT <= 0f) ApplyMood(_loopMood);
            }
            else
            {
                _loopT += dt;
                if (!_lockLoop && _loopT >= LoopSeconds)
                {
                    _loopT = 0f;
                    _loopIndex = (_loopIndex + 1) % LoopMoods.Length;
                    _loopMood = LoopMoods[_loopIndex];
                    ApplyMood(_loopMood);
                }
            }

            UpdateBlink(dt);
            if (!calm) UpdateEars(dt);
            ApplyRig(calm, dt);
        }

        private void UpdateBlink(float dt)
        {
            if (_blinkT < 0f)
            {
                _blinkIn -= dt;
                if (_blinkIn <= 0f) _blinkT = 0f;
                _face.SetBlink(1f);
                return;
            }
            _blinkT += dt;
            const float duration = 0.15f;
            _face.SetBlink(1f - Mathf.Sin(Mathf.Clamp01(_blinkT / duration) * Mathf.PI));
            if (_blinkT >= duration)
            {
                _blinkT = -1f;
                _blinkIn = Random.Range(2f, 4.5f);
            }
        }

        private void UpdateEars(float dt)
        {
            float twitch = 0f;
            if (_earT < 0f)
            {
                _earIn -= dt;
                if (_earIn <= 0f) _earT = 0f;
            }
            else
            {
                _earT += dt;
                const float duration = 0.25f;
                twitch = Mathf.Sin(Mathf.Clamp01(_earT / duration) * Mathf.PI) * 12f;
                if (_earT >= duration)
                {
                    _earT = -1f;
                    _earIn = Random.Range(2.5f, 6f);
                }
            }
            _earL.localRotation = Quaternion.Euler(0f, 0f, 8f);
            _earR.localRotation = Quaternion.Euler(0f, 0f, -8f - twitch);
        }

        private void ApplyRig(bool calm, float dt)
        {
            float x = 0f, y = 0f, scale = 1f;
            if (!calm) y += Mathf.Sin(_clock * 2.2f) * 0.012f * _s;

            if (_motionT < 1f)
            {
                _motionT = Mathf.Min(1f, _motionT + (dt / 0.55f));
                float u = _motionT;
                if (!calm)
                {
                    switch (_motion)
                    {
                        case Motion.Jump: y += Mathf.Sin(u * Mathf.PI) * 0.18f * _s; scale += Mathf.Sin(u * Mathf.PI) * 0.04f; break;
                        case Motion.Shake: x += Mathf.Sin(u * 48f) * 0.05f * _s * (1f - u); break;
                        case Motion.Pop: scale += Mathf.Sin(u * Mathf.PI) * 0.12f; break;
                        case Motion.Nod: y -= Mathf.Sin(u * Mathf.PI * 4f) * 0.03f * _s * (1f - u); break;
                    }
                }
            }

            _rig.anchoredPosition = new Vector2(x, y);
            _rig.localScale = new Vector3(scale, scale, 1f);
            _head.localRotation = Quaternion.Euler(0f, 0f, calm ? 0f : Mathf.Sin(_clock * 1.1f) * 1.2f);
        }

        // ---- building helpers --------------------------------------------------

        private static RectTransform NewRect(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        // Child centred at (fx, fy) as fractions of the parent's size (origin bottom-left).
        private RectTransform Part(RectTransform parent, string name, float fx, float fy, float fw, float fh,
            Sprite sprite)
        {
            RectTransform rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(fx, fy);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(fw * _s, fh * _s);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return rt;
        }

        private RectTransform EarPart(RectTransform parent, string name, float fx, float fy, Color fur, Color inner, float angle)
        {
            float w = _s * 0.28f, h = _s * 0.3f;
            RectTransform ear = Part(parent, name, fx, fy, 0.28f, 0.3f, CozySprites.Ear(w, h));
            ear.GetComponent<Image>().color = fur;
            ear.localRotation = Quaternion.Euler(0f, 0f, angle);
            RectTransform innerRt = Part(ear, name + "Inner", 0.5f, 0.45f, 0.15f, 0.17f, CozySprites.Ear(w * 0.55f, h * 0.58f));
            innerRt.GetComponent<Image>().color = inner;
            return ear;
        }
    }
}
