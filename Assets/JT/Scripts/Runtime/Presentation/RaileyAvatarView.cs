using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JT.Runtime.Presentation
{
    public enum RaileyMood { Thinking, Happy, Cheer, Wink, Worried, Sad, Surprised }

    /// <summary>
    /// Railey, the Railey Games avatar, from the head down to the chest (design: ai/design/level-mode-screens/Mascot.dc.html).
    /// The body is one picture (Resources/Branding/railey_blank, the figure with its own face removed);
    /// eyes, brows, cheeks and mouth are drawn on top, so every mood reuses the same picture.
    /// If the picture is missing a plain head is drawn so the screen still works.
    /// Idle: slow breathing and random blinks. A tap makes Railey hop and raises <see cref="Tapped"/>.
    /// View only: it holds no game rules. Not verified in Unity: positions come from the mockup and need a look on device.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class RaileyAvatarView : MonoBehaviour, IPointerClickHandler
    {
        public event Action Tapped;
        public RaileyMood Mood { get; private set; }

        private static readonly Color Ink = Hex("14141C");
        private static readonly Color Skin = Hex("F6C6A4");
        private static readonly Color Cheek = new Color(1f, 128f / 255f, 118f / 255f, 0.5f);
        private static readonly Color MouthRed = Hex("7A1F2B");
        private static readonly Color Tongue = Hex("FF7A98");

        // Picture geometry, from the 640 x 821 source (fractions of its width and height)
        private const float PicAspect = 821f / 640f;
        private const float HeadCentreX = 0.4956f;
        private static readonly Vector2 EyeLPos = new Vector2(0.4061f, 0.2575f);
        private static readonly Vector2 EyeRPos = new Vector2(0.5802f, 0.2569f);
        private static readonly Vector2 MouthPos = new Vector2(0.4956f, 0.3599f);
        private static readonly Vector2 CheekLPos = new Vector2(0.3707f, 0.3222f);
        private static readonly Vector2 CheekRPos = new Vector2(0.6189f, 0.3197f);
        private static readonly Vector2 BrowLPos = new Vector2(0.4053f, 0.19f);
        private static readonly Vector2 BrowRPos = new Vector2(0.5786f, 0.19f);
        private static readonly Vector2 DropPos = new Vector2(0.65f, 0.225f);

        private struct Cfg
        {
            public bool EyeLArc, EyeRArc, Big, Drop, Stars;
            public float LookX, LookY, Bl, Br, Bup, BrUp;
            public int Mouth; // 0 smile, 1 open, 2 flat, 3 frown, 4 big frown, 5 o
            public Color DropColor;
        }

        private float _s, _iw, _ih;
        private bool _built;
        private RaileyMood _baseMood = RaileyMood.Cheer;
        private RectTransform _rig, _head;
        private GameObject _drop, _stars;
        private Image _eyeL, _eyeR, _mouth, _brow1, _brow2;
        private bool _eyeLOpen, _eyeROpen, _hopping;
        private float _phase;
        private Coroutine _idle;

        private static Sprite _photo;
        private static bool _photoTried;

        private static Sprite Photo()
        {
            if (_photoTried) return _photo;
            _photoTried = true;
            Texture2D tex = Resources.Load<Texture2D>("Branding/railey_blank");
            if (tex == null)
            {
                Debug.LogWarning("[Railey] Resources/Branding/railey_blank.png is missing; drawing a plain head instead.");
                return null;
            }
            _photo = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            return _photo;
        }

        /// <summary>Builds into this object's RectTransform. size is the avatar's square, in design px.</summary>
        public void Build(float size, RaileyMood mood = RaileyMood.Cheer)
        {
            if (_built) return;
            _built = true;
            _s = size;
            _baseMood = mood;
            _phase = UnityEngine.Random.value * 10f;
            _iw = size * 1.2f;
            _ih = _iw * PicAspect;

            var root = (RectTransform)transform;
            root.sizeDelta = new Vector2(size, size);

            // Transparent hit area so the whole avatar can be tapped
            RectTransform hit = NewRect("Hit", root);
            Stretch(hit);
            Image hitImage = hit.gameObject.AddComponent<Image>();
            hitImage.color = new Color(1f, 1f, 1f, 0f);
            hitImage.raycastTarget = true;

            // The picture runs past the bottom of the square, so it is cut there. The window has
            // headroom on the top and sides so a hop and the sparkles are not clipped.
            RectTransform window = NewRect("Window", root);
            window.anchorMin = Vector2.zero;
            window.anchorMax = Vector2.one;
            window.offsetMin = new Vector2(-0.15f * size, 0f);
            window.offsetMax = new Vector2(0.15f * size, 0.2f * size);
            window.gameObject.AddComponent<RectMask2D>();

            _rig = NewRect("Rig", window);
            _rig.anchorMin = Vector2.zero;
            _rig.anchorMax = Vector2.one;
            _rig.offsetMin = new Vector2(0.15f * size, 0f);
            _rig.offsetMax = new Vector2(-0.15f * size, -0.2f * size);
            _rig.pivot = new Vector2(0.5f, 0f);

            BuildHead();
            SetMood(mood);
            if (isActiveAndEnabled) _idle = StartCoroutine(Idle());
        }

        private void OnEnable()
        {
            if (_built && _idle == null) _idle = StartCoroutine(Idle());
        }

        private void OnDisable()
        {
            _idle = null;
            _hopping = false;
            if (_rig != null)
            {
                // A disabled screen can interrupt the hop coroutine mid-frame.
                // Restore the avatar pose so re-enabling the screen never leaves it floating.
                _rig.anchoredPosition = Vector2.zero;
                _rig.localScale = Vector3.one;
            }
            if (_built) SetMood(_baseMood);
        }

        public void SetBaseMood(RaileyMood mood)
        {
            _baseMood = mood;
            if (_built && !_hopping) SetMood(mood);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            UiEventDispatcher.Raise(Tapped, this);
            if (!_hopping && _built) StartCoroutine(Hop());
        }

        // ---- building ------------------------------------------------------

        private void BuildHead()
        {
            float ox = _s / 2f - HeadCentreX * _iw, oy = _s * 0.03f;

            _head = NewRect("Head", _rig);
            _head.anchorMin = _head.anchorMax = new Vector2(0f, 1f);
            _head.pivot = new Vector2(0.5f, 0.45f);
            _head.sizeDelta = new Vector2(_iw, _ih);
            _head.anchoredPosition = new Vector2(ox + _iw / 2f, -(oy + _ih * 0.55f));

            Sprite photo = Photo();
            if (photo != null)
            {
                Image pic = Part(_head, "Picture", 0f, 0f, _iw, _ih, photo);
                pic.preserveAspect = false;
            }
            else
            {
                float fw = _iw * 0.42f, fh = _ih * 0.34f;
                Part(_head, "Shirt", _iw * 0.12f, _ih * 0.46f, _iw * 0.76f, _ih * 0.6f,
                    FaceSprites.Box(_iw * 0.76f, _ih * 0.6f, _iw * 0.1f, Hex("F4A6B7")));
                Part(_head, "Skin", HeadCentreX * _iw - fw / 2f, _ih * 0.11f, fw, fh,
                    FaceSprites.Box(fw, fh, fw * 0.3f, Skin));
            }

            float cw = _iw * 0.054f;
            Sprite cheek = FaceSprites.Ellipse(cw, cw * 0.9f, Cheek);
            PlaceCentred(Part(_head, "CheekL", 0, 0, 1, 1, null), CheekLPos, cw, cw * 0.9f, 0f, cheek);
            PlaceCentred(Part(_head, "CheekR", 0, 0, 1, 1, null), CheekRPos, cw, cw * 0.9f, 0f, cheek);

            _brow1 = Part(_head, "Brow1", 0, 0, 10, 4, null);
            _brow2 = Part(_head, "Brow2", 0, 0, 10, 4, null);
            _eyeL = Part(_head, "EyeL", 0, 0, 10, 10, null);
            _eyeR = Part(_head, "EyeR", 0, 0, 10, 10, null);
            _mouth = Part(_head, "Mouth", 0, 0, 10, 10, null);
            _drop = Part(_head, "Drop", 0, 0, 10, 10, null).gameObject;

            _stars = NewRect("Stars", _rig).gameObject;
            var starsRt = (RectTransform)_stars.transform;
            Stretch(starsRt);
            float s1 = _s * 0.16f, s2 = _s * 0.12f;
            Part(starsRt, "StarGold", _s * 0.02f, _s * 0.1f, s1, s1, FaceSprites.Star(s1, Hex("FFD43B")));
            Part(starsRt, "StarBlue", _s * 0.85f, _s * 0.04f, s2, s2, FaceSprites.Star(s2, Hex("8ED4FF")));
        }

        // ---- moods ---------------------------------------------------------

        private static Cfg ConfigFor(RaileyMood mood)
        {
            var c = new Cfg { DropColor = Hex("6EC3FF") };
            switch (mood)
            {
                case RaileyMood.Thinking: c.LookX = 0.45f; c.LookY = -0.5f; c.Bl = -4; c.Br = 12; c.BrUp = 0.012f; c.Mouth = 2; break;
                case RaileyMood.Happy: c.Bup = 0.004f; c.Mouth = 0; break;
                case RaileyMood.Cheer: c.EyeLArc = c.EyeRArc = true; c.Bup = 0.014f; c.Mouth = 1; c.Stars = true; break;
                case RaileyMood.Wink: c.EyeLArc = true; c.BrUp = 0.012f; c.Mouth = 0; break;
                case RaileyMood.Worried: c.Bl = -16; c.Br = 16; c.Bup = 0.004f; c.Mouth = 3; c.Drop = true; break;
                case RaileyMood.Sad: c.Bl = -18; c.Br = 18; c.Mouth = 4; c.Drop = true; c.DropColor = Hex("8ED4FF"); break;
                case RaileyMood.Surprised: c.Bup = 0.012f; c.Mouth = 5; c.Big = true; break;
            }
            return c;
        }

        public void SetMood(RaileyMood mood)
        {
            if (!_built) return;
            Mood = mood;
            Cfg c = ConfigFor(mood);
            float line = Mathf.Max(2f, Mathf.Round(_iw * 0.011f));

            _stars.SetActive(c.Stars);
            _drop.SetActive(c.Drop);
            if (c.Drop)
            {
                float dw = _iw * 0.034f, dh = _iw * 0.05f;
                PlaceCentred(_drop.GetComponent<Image>(), DropPos, dw, dh, 0f, FaceSprites.Box(dw, dh, dw / 2f, c.DropColor));
            }

            float bw = _iw * 0.062f, bh = Mathf.Max(2f, _iw * 0.012f);
            Sprite browSprite = FaceSprites.Box(bw, bh, bh / 2f, Ink);
            PlaceCentred(_brow1, new Vector2(BrowLPos.x, BrowLPos.y - c.Bup), bw, bh, c.Bl, browSprite);
            PlaceCentred(_brow2, new Vector2(BrowRPos.x, BrowRPos.y - c.Bup - c.BrUp), bw, bh, c.Br, browSprite);

            float grow = c.Big ? 1.18f : 1f;
            float ew = _iw * 0.05f * grow, eh = _ih * 0.0603f * grow;
            float arcW = ew * 1.25f, arcH = ew * 0.7f;
            float lx = c.LookX * _iw * 0.012f, ly = c.LookY * _iw * 0.012f;
            _eyeLOpen = !c.EyeLArc;
            _eyeROpen = !c.EyeRArc;
            float wl = c.EyeLArc ? arcW : ew, wr = c.EyeRArc ? arcW : ew;
            float hl = c.EyeLArc ? arcH : eh, hr = c.EyeRArc ? arcH : eh;
            float yl = EyeLPos.y * _ih - hl / 2f + ly + (c.EyeLArc ? eh * 0.1f : 0f);
            float yr = EyeRPos.y * _ih - hr / 2f + ly + (c.EyeRArc ? eh * 0.1f : 0f);
            PlaceFace(_eyeL, EyeLPos.x * _iw - wl / 2f + lx, yl, wl, hl, 0f,
                c.EyeLArc ? FaceSprites.Arch(arcW, arcH, line, Ink) : FaceSprites.Eye(ew, eh, Ink));
            PlaceFace(_eyeR, EyeRPos.x * _iw - wr / 2f + lx, yr, wr, hr, 0f,
                c.EyeRArc ? FaceSprites.Arch(arcW, arcH, line, Ink) : FaceSprites.Eye(ew, eh, Ink));
            _eyeL.rectTransform.localScale = Vector3.one;
            _eyeR.rectTransform.localScale = Vector3.one;

            float mw, mh, rot = 0f, dx = 0f, dy = 0f;
            Sprite mouth;
            switch (c.Mouth)
            {
                case 0:
                    mw = _iw * 0.145f; mh = _iw * 0.066f;
                    mouth = FaceSprites.Mouth(mw, mh, Color.white, Ink, Tongue, false);
                    break;
                case 1:
                    mw = _iw * 0.17f; mh = _iw * 0.105f; dy = _iw * 0.004f;
                    mouth = FaceSprites.Mouth(mw, mh, MouthRed, Ink, Tongue, true);
                    break;
                case 2:
                    mw = _iw * 0.07f; mh = line; rot = -7f; dx = _iw * 0.006f;
                    mouth = FaceSprites.Box(mw, mh, mh / 2f, Ink);
                    break;
                case 3:
                    mw = _iw * 0.1f; mh = _iw * 0.04f; dy = _iw * 0.01f;
                    mouth = FaceSprites.Arch(mw, mh, line, Ink);
                    break;
                case 4:
                    mw = _iw * 0.13f; mh = _iw * 0.055f; dy = _iw * 0.014f;
                    mouth = FaceSprites.Arch(mw, mh, line, Ink);
                    break;
                default:
                    mw = _iw * 0.05f; mh = _iw * 0.065f;
                    mouth = FaceSprites.Eye(mw, mh, Ink);
                    break;
            }
            PlaceFace(_mouth, MouthPos.x * _iw - mw / 2f + dx, MouthPos.y * _ih - mh / 2f + dy, mw, mh, rot, mouth);
        }

        // ---- life ----------------------------------------------------------

        private IEnumerator Idle()
        {
            float nextBlink = Time.unscaledTime + UnityEngine.Random.Range(2f, 4.5f);
            while (true)
            {
                float t = Time.unscaledTime + _phase;
                if (!_hopping)
                {
                    // slow breathing with the feet planted
                    float breathe = 1f + Mathf.Sin(t * 1.6f) * 0.012f;
                    _rig.localScale = new Vector3(1f, breathe, 1f);
                }

                if (Time.unscaledTime >= nextBlink)
                {
                    nextBlink = Time.unscaledTime + UnityEngine.Random.Range(2.2f, 5f);
                    yield return Blink();
                }
                yield return null;
            }
        }

        private IEnumerator Blink()
        {
            SetEyeScale(0.1f);
            yield return new WaitForSecondsRealtime(0.11f);
            SetEyeScale(1f);
        }

        private void SetEyeScale(float y)
        {
            if (_eyeLOpen) _eyeL.rectTransform.localScale = new Vector3(1f, y, 1f);
            if (_eyeROpen) _eyeR.rectTransform.localScale = new Vector3(1f, y, 1f);
        }

        private IEnumerator Hop()
        {
            _hopping = true;
            SetMood(RaileyMood.Cheer);
            const float duration = 0.45f;
            float height = _s * 0.12f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float u = t / duration;
                _rig.anchoredPosition = new Vector2(0f, 4f * height * u * (1f - u));
                yield return null;
            }
            _rig.anchoredPosition = Vector2.zero;
            _rig.localScale = Vector3.one;
            SetMood(_baseMood);
            _hopping = false;
        }

        // ---- helpers -------------------------------------------------------

        private static RectTransform NewRect(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // A non-interactive image placed by its top-left corner, design px (y down)
        private static Image Part(RectTransform parent, string name, float x, float y, float w, float h, Sprite sprite)
        {
            RectTransform rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + w / 2f, -(y + h / 2f));
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        // Places a face part by its top-left in head space; rotation (CSS degrees) is about its centre
        private static void PlaceFace(Image image, float x, float y, float w, float h, float rotCss, Sprite sprite)
        {
            image.sprite = sprite;
            RectTransform rt = image.rectTransform;
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + w / 2f, -(y + h / 2f));
            rt.localRotation = Quaternion.Euler(0f, 0f, -rotCss);
        }

        private void PlaceCentred(Image image, Vector2 centre, float w, float h, float rotCss, Sprite sprite)
        {
            PlaceFace(image, centre.x * _iw - w / 2f, centre.y * _ih - h / 2f, w, h, rotCss, sprite);
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }
    }
}
