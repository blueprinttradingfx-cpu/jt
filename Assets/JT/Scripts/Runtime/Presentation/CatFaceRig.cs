using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Presentation
{
    public enum CatMood { Happy, Content, Surprised, Worried, Sad, Grumpy, Thinking, Wink, Cheer }

    /// <summary>
    /// A cat face (eyes, brows, nose, mouth, cheeks, whiskers and a tear/sweat drop) built from
    /// procedural sprites inside a parent rect. Shared by the HUD mascot and the cat pieces.
    /// Coordinates are fractions of the face width, centred on the parent, y up.
    /// View only; not verified in Unity.
    /// </summary>
    public sealed class CatFaceRig
    {
        private readonly float _w;
        private readonly Color _ink;
        private readonly Image _eyeL, _eyeR, _browL, _browR, _nose, _mouth, _cheekL, _cheekR, _drop;
        private readonly RectTransform _eyeLRect, _eyeRRect, _mouthRect, _browLRect, _browRRect;
        private bool _eyesBlinkable = true;
        private Vector2 _look;
        private CatMood _mood = CatMood.Happy;

        public CatMood Mood => _mood;

        public CatFaceRig(RectTransform parent, float faceWidth, Color ink)
        {
            _w = Mathf.Max(8f, faceWidth);
            _ink = ink;

            Color cheek = new Color(1f, 0.52f, 0.6f, 0.5f);
            _cheekL = Part(parent, "CheekL", -0.34f, -0.1f, 0.14f, 0.09f, FaceSprites.Ellipse(_w * 0.14f, _w * 0.09f, cheek));
            _cheekR = Part(parent, "CheekR", 0.34f, -0.1f, 0.14f, 0.09f, FaceSprites.Ellipse(_w * 0.14f, _w * 0.09f, cheek));

            // Whiskers: three thin bars per side, fanned out from the cheeks.
            Sprite whisker = FaceSprites.Box(_w * 0.26f, Mathf.Max(1.5f, _w * 0.014f), 1f, new Color(1f, 1f, 1f, 0.9f));
            float[] angles = { 9f, 0f, -9f };
            for (int i = 0; i < 3; i++)
            {
                Image l = Part(parent, "WhiskerL" + i, -0.5f, -0.07f - (i * 0.028f), 0.26f, 0.014f, whisker);
                l.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -angles[i]);
                Image r = Part(parent, "WhiskerR" + i, 0.5f, -0.07f - (i * 0.028f), 0.26f, 0.014f, whisker);
                r.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angles[i]);
            }

            _eyeL = Part(parent, "EyeL", -0.21f, 0.05f, 0.12f, 0.16f, null);
            _eyeR = Part(parent, "EyeR", 0.21f, 0.05f, 0.12f, 0.16f, null);
            _eyeLRect = _eyeL.rectTransform;
            _eyeRRect = _eyeR.rectTransform;
            _browL = Part(parent, "BrowL", -0.2f, 0.19f, 0.15f, 0.03f, null);
            _browR = Part(parent, "BrowR", 0.2f, 0.19f, 0.15f, 0.03f, null);
            _browLRect = _browL.rectTransform;
            _browRRect = _browR.rectTransform;
            _nose = Part(parent, "Nose", 0f, -0.05f, 0.08f, 0.055f,
                FaceSprites.Ellipse(_w * 0.08f, _w * 0.055f, CozyPalette.Pink));
            _mouth = Part(parent, "Mouth", 0f, -0.15f, 0.22f, 0.1f, null);
            _mouthRect = _mouth.rectTransform;
            _drop = Part(parent, "Drop", 0.31f, 0.1f, 0.07f, 0.1f,
                FaceSprites.Ellipse(_w * 0.07f, _w * 0.1f, new Color(0.45f, 0.78f, 1f, 0.9f)));
            Apply(CatMood.Happy);
        }

        /// <summary>Sets the expression. Cheap enough to call on every mood change, not every frame.</summary>
        public void Apply(CatMood mood)
        {
            _mood = mood;
            float thick = Mathf.Max(2f, _w * 0.034f);
            bool leftArc = false, rightArc = false, flat = false, wide = false;
            int mouth = 0; // 0 smile, 1 open, 2 flat, 3 frown, 4 big frown, 5 o
            float browL = 0f, browR = 0f, browLift = 0f;
            bool browsVisible = false, drop = false;
            float cheek = 0.5f;
            _look = Vector2.zero;

            switch (mood)
            {
                case CatMood.Content: leftArc = rightArc = true; cheek = 0.8f; break;
                case CatMood.Surprised: wide = true; mouth = 5; browsVisible = true; browLift = 0.04f; cheek = 0.3f; break;
                case CatMood.Worried: browsVisible = true; browL = -16f; browR = 16f; mouth = 3; drop = true; break;
                case CatMood.Sad: browsVisible = true; browL = -22f; browR = 22f; mouth = 4; drop = true; break;
                case CatMood.Grumpy: flat = true; browsVisible = true; browL = 18f; browR = -18f; mouth = 3; cheek = 0.2f; break;
                case CatMood.Thinking: _look = new Vector2(0.025f, 0.03f); browsVisible = true; browR = 8f; browLift = 0.01f; mouth = 2; break;
                case CatMood.Wink: leftArc = true; break;
                case CatMood.Cheer: leftArc = rightArc = true; mouth = 1; cheek = 0.85f; break;
            }

            Sprite open = FaceSprites.Eye(_w * (wide ? 0.15f : 0.12f), _w * (wide ? 0.2f : 0.16f), _ink);
            Sprite arc = FaceSprites.Arch(_w * 0.14f, _w * 0.09f, thick, _ink);
            Sprite flatEye = FaceSprites.Box(_w * 0.14f, Mathf.Max(2f, _w * 0.035f), _w * 0.015f, _ink);

            SetEye(_eyeL, _eyeLRect, leftArc ? arc : (flat ? flatEye : open), leftArc, flat, wide, -1f);
            SetEye(_eyeR, _eyeRRect, rightArc ? arc : (flat ? flatEye : open), rightArc, flat, wide, 1f);
            _eyesBlinkable = !(leftArc && rightArc) && !flat;

            Sprite brow = FaceSprites.Box(_w * 0.15f, Mathf.Max(2f, _w * 0.03f), _w * 0.015f, _ink);
            _browL.sprite = brow;
            _browR.sprite = brow;
            _browL.enabled = browsVisible;
            _browR.enabled = browsVisible;
            _browLRect.localRotation = Quaternion.Euler(0f, 0f, browL);
            _browRRect.localRotation = Quaternion.Euler(0f, 0f, browR);
            _browLRect.anchoredPosition = new Vector2(-0.2f * _w, (0.19f + browLift) * _w);
            _browRRect.anchoredPosition = new Vector2(0.2f * _w, (0.19f + browLift + (mood == CatMood.Thinking ? 0.025f : 0f)) * _w);

            ApplyMouth(mouth, thick);
            _drop.enabled = drop;
            Color cheekColor = _cheekL.color;
            cheekColor.a = cheek;
            _cheekL.color = cheekColor;
            _cheekR.color = cheekColor;
            ApplyLook();
        }

        /// <summary>Scales the open eyes vertically: 1 is open, 0 is shut. Ignored for closed-eye moods.</summary>
        public void SetBlink(float openness)
        {
            if (!_eyesBlinkable) return;
            float y = Mathf.Clamp(openness, 0.08f, 1f);
            _eyeLRect.localScale = new Vector3(1f, y, 1f);
            _eyeRRect.localScale = new Vector3(1f, y, 1f);
        }

        private void SetEye(Image image, RectTransform rect, Sprite sprite, bool arc, bool flat, bool wide, float side)
        {
            image.sprite = sprite;
            rect.localScale = Vector3.one;
            Vector2 size = arc ? new Vector2(0.14f, 0.09f) : (flat ? new Vector2(0.14f, 0.035f) : (wide ? new Vector2(0.15f, 0.2f) : new Vector2(0.12f, 0.16f)));
            rect.sizeDelta = size * _w;
            rect.anchoredPosition = new Vector2(side * 0.21f * _w, (arc ? 0.03f : 0.05f) * _w);
        }

        private void ApplyLook()
        {
            _eyeLRect.anchoredPosition += _look * _w;
            _eyeRRect.anchoredPosition += _look * _w;
        }

        private void ApplyMouth(int kind, float thick)
        {
            Sprite sprite;
            Vector2 size;
            switch (kind)
            {
                case 1:
                    size = new Vector2(0.22f, 0.15f);
                    sprite = FaceSprites.Mouth(_w * size.x, _w * size.y, new Color(0.48f, 0.12f, 0.17f, 1f), _ink,
                        new Color(1f, 0.48f, 0.6f, 1f), true);
                    break;
                case 2:
                    size = new Vector2(0.16f, 0.03f);
                    sprite = FaceSprites.Box(_w * size.x, Mathf.Max(2f, _w * size.y), _w * 0.015f, _ink);
                    break;
                case 3:
                    size = new Vector2(0.16f, 0.07f);
                    sprite = FaceSprites.Arch(_w * size.x, _w * size.y, thick, _ink);
                    break;
                case 4:
                    size = new Vector2(0.22f, 0.1f);
                    sprite = FaceSprites.Arch(_w * size.x, _w * size.y, thick, _ink);
                    break;
                case 5:
                    size = new Vector2(0.09f, 0.12f);
                    sprite = FaceSprites.Ellipse(_w * size.x, _w * size.y, _ink);
                    break;
                default:
                    size = new Vector2(0.22f, 0.1f);
                    sprite = FaceSprites.Smile(_w * size.x, _w * size.y, thick, _ink);
                    break;
            }
            _mouth.sprite = sprite;
            _mouthRect.sizeDelta = size * _w;
            _mouthRect.anchoredPosition = new Vector2(0f, (kind == 3 || kind == 4 ? -0.18f : -0.15f) * _w);
        }

        // Child centred on its parent; offsets and sizes are fractions of the face width.
        private Image Part(RectTransform parent, string name, float fx, float fy, float fw, float fh, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(fw * _w, fh * _w);
            rt.anchoredPosition = new Vector2(fx * _w, fy * _w);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }
    }
}
