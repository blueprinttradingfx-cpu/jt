using System.Collections.Generic;
using JT.Domain;
using JT.Runtime.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Presentation
{
    /// <summary>
    /// Turns a fused polyomino piece into a cat: ears and a face on its top-left cell, a tail on
    /// the free side of its farthest cell, tabby stripes or calico patches, and animation.
    /// Idle: breathing bob, blinking, ear twitch, lazy tail wag. Pulled from the tray: lifted, wide
    /// eyes and a fast tail. Plotted on the board: a jelly squash and a content face. Rejected:
    /// a head shake and a grumpy face. Presentation only; piece geometry is never changed.
    /// Not verified in Unity.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CatPieceView : MonoBehaviour
    {
        private const float LiftPixels = 8f;

        private RectTransform[] _cells;
        private Vector2[] _basePositions;
        private CatFaceRig _face;
        private RectTransform _earL, _earR, _tail;
        private float _tailBaseAngle;
        private float _tailFlip = 1f;
        private Vector2 _tailOffset;
        private bool _onBoard;
        private float _pitch;

        private float _clock, _phase, _lift;
        private float _blinkIn, _blinkT = -1f;
        private float _earIn, _earT = -1f;
        private bool _pulled;
        private int _hover;
        private float _plotT = -1f;
        private float _rejectT = -1f;
        private CatMood _appliedMood = CatMood.Happy;
        private bool _built;

        public CatMood CurrentMood => _appliedMood;

        /// <summary>Builds the decorations. Called by PieceView at the end of Build; safe to call again.</summary>
        public void Setup(IList<RectTransform> cellRects, IList<CellCoord> coords, float pitch, int furIndex)
        {
            _built = false;
            _pitch = pitch;
            int count = cellRects.Count;
            _cells = new RectTransform[count];
            _basePositions = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                _cells[i] = cellRects[i];
                _basePositions[i] = cellRects[i].anchoredPosition;
            }

            CatFur fur = CozyPalette.Fur(furIndex);
            int head = FindHead(coords);
            int tail = FindTail(coords, head);

            AddCoat(fur, coords, head);
            AddEars(fur, _cells[head]);
            _face = new CatFaceRig(NewRect("Face", _cells[head]), pitch * 0.9f, CozyPalette.Ink);
            AddTail(fur, coords, head, tail, _cells[tail]);

            _phase = Random.value * 6.28f;
            _blinkIn = Random.Range(1.2f, 3.5f);
            _earIn = Random.Range(2.5f, 6f);
            _clock = 0f;
            _lift = 0f;
            _pulled = false;
            _hover = 0;
            _plotT = -1f;
            _rejectT = -1f;
            _appliedMood = CatMood.Happy;
            _face.Apply(_appliedMood);
            _built = true;
        }

        // ---- states ------------------------------------------------------------

        public void SetPulled(bool pulled)
        {
            _pulled = pulled;
            if (!pulled) _hover = 0;
        }

        /// <summary>1 = preview valid, -1 = preview invalid, 0 = not over the board.</summary>
        public void SetHover(int state)
        {
            _hover = state;
        }

        public void PlayPlotted()
        {
            _pulled = false;
            _hover = 0;
            _plotT = 0f;
        }

        private Dictionary<Image, Color> _alertOriginals;

        /// <summary>
        /// Turns the whole cat red (body, ears, tail and markings; the face stays dark) to flag a piece that
        /// is in the wrong place, and shakes it once. Passing false restores every colour.
        /// </summary>
        public void SetAlert(bool on)
        {
            if (on)
            {
                if (_alertOriginals != null) return;
                _alertOriginals = new Dictionary<Image, Color>();
                Color alert = CozyPalette.Hex("E5383B");
                foreach (Image image in GetComponentsInChildren<Image>(true))
                {
                    if (image == null || IsFacePart(image.transform)) continue;
                    _alertOriginals[image] = image.color;
                    Color mixed = Color.Lerp(image.color, alert, 0.8f);
                    mixed.a = image.color.a;
                    image.color = mixed;
                }
                PlayRejected();
            }
            else if (_alertOriginals != null)
            {
                foreach (KeyValuePair<Image, Color> pair in _alertOriginals)
                    if (pair.Key != null) pair.Key.color = pair.Value;
                _alertOriginals = null;
            }
        }

        private bool IsFacePart(Transform t)
        {
            for (; t != null && t != transform; t = t.parent)
                if (t.name == "Face") return true;
            return false;
        }

        public void PlayRejected()
        {
            _pulled = false;
            _hover = 0;
            _rejectT = 0f;
        }

        // ---- animation ---------------------------------------------------------

        private void Update()
        {
            if (!_built || _cells == null) return;
            float dt = Time.unscaledDeltaTime;
            bool calm = UiMotionPreferences.ReduceMotion;
            _clock += dt;

            if (_plotT >= 0f) { _plotT += dt; if (_plotT > 1.4f) _plotT = -1f; }
            if (_rejectT >= 0f) { _rejectT += dt; if (_rejectT > 0.7f) _rejectT = -1f; }

            CatMood mood = ChooseMood();
            if (mood != _appliedMood)
            {
                _appliedMood = mood;
                _face.Apply(mood);
            }

            UpdateBlink(dt);
            if (!calm) UpdateEars(dt);
            UpdateTail(calm);
            ApplyDeform(calm, dt);
        }

        private CatMood ChooseMood()
        {
            if (_rejectT >= 0f) return CatMood.Grumpy;
            if (_pulled) return _hover > 0 ? CatMood.Cheer : (_hover < 0 ? CatMood.Worried : CatMood.Surprised);
            if (_plotT >= 0f) return CatMood.Content;
            return CatMood.Happy;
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
            const float duration = 0.14f;
            float u = Mathf.Clamp01(_blinkT / duration);
            _face.SetBlink(1f - Mathf.Sin(u * Mathf.PI));
            if (_blinkT >= duration)
            {
                _blinkT = -1f;
                _blinkIn = Random.Range(2.2f, 4.8f);
            }
        }

        private void UpdateEars(float dt)
        {
            if (_earT < 0f)
            {
                _earIn -= dt;
                if (_earIn <= 0f) _earT = 0f;
                SetEarAngles(0f);
                return;
            }

            _earT += dt;
            const float duration = 0.24f;
            float u = Mathf.Clamp01(_earT / duration);
            SetEarAngles(Mathf.Sin(u * Mathf.PI) * 12f);
            if (_earT >= duration)
            {
                _earT = -1f;
                _earIn = Random.Range(3f, 7f);
            }
        }

        private void SetEarAngles(float twitch)
        {
            if (_earL != null) _earL.localRotation = Quaternion.Euler(0f, 0f, 8f);
            if (_earR != null) _earR.localRotation = Quaternion.Euler(0f, 0f, -8f - twitch);
        }

        private void UpdateTail(bool calm)
        {
            if (_tail == null) return;
            float amplitude = _pulled ? 24f : (_plotT >= 0f ? 9f : 10f);
            float speed = _pulled ? 12f : (_plotT >= 0f ? 2.2f : 2.4f);
            float wag = calm ? 0f : Mathf.Sin((_clock * speed) + _phase) * amplitude;
            float curl = _onBoard && Mathf.Approximately(_tailBaseAngle, 0f) ? 55f * _tailFlip : 0f;
            _tail.localRotation = Quaternion.Euler(0f, 0f, _tailBaseAngle + curl + (wag * _tailFlip));
        }

        private void ApplyDeform(bool calm, float dt)
        {
            _lift = Mathf.Lerp(_lift, _pulled ? LiftPixels : 0f, 1f - Mathf.Exp(-14f * dt));
            float bob = calm ? 0f : Mathf.Sin((_clock * 1.8f) + _phase) * 1.2f;

            float sx = 1f, sy = 1f, shake = 0f;
            if (_plotT >= 0f && !calm)
            {
                float k = Mathf.Exp(-6f * _plotT) * Mathf.Sin(_plotT * 26f) * 0.12f;
                sx = 1f + k;
                sy = 1f - k;
            }
            if (_rejectT >= 0f && !calm)
                shake = Mathf.Sin(_rejectT * 55f) * 5f * (1f - (_rejectT / 0.7f));

            for (int i = 0; i < _cells.Length; i++)
            {
                RectTransform cell = _cells[i];
                if (cell == null) continue;
                Vector2 basePos = _basePositions[i];
                cell.anchoredPosition = new Vector2((basePos.x * sx) + shake, (basePos.y * sy) + _lift + bob);
                cell.localScale = new Vector3(sx, sy, 1f);
            }
        }

        // ---- building ----------------------------------------------------------

        private static int FindHead(IList<CellCoord> coords)
        {
            int head = 0;
            for (int i = 1; i < coords.Count; i++)
            {
                if (coords[i].Y > coords[head].Y || (coords[i].Y == coords[head].Y && coords[i].X < coords[head].X))
                    head = i;
            }
            return head;
        }

        private static int FindTail(IList<CellCoord> coords, int head)
        {
            int tail = head;
            int best = -1;
            for (int i = 0; i < coords.Count; i++)
            {
                int distance = Mathf.Abs(coords[i].X - coords[head].X) + Mathf.Abs(coords[i].Y - coords[head].Y);
                if (distance > best || (distance == best && coords[i].X > coords[tail].X))
                {
                    best = distance;
                    tail = i;
                }
            }
            return tail;
        }

        private static bool Has(IList<CellCoord> coords, int x, int y)
        {
            for (int i = 0; i < coords.Count; i++)
                if (coords[i].X == x && coords[i].Y == y) return true;
            return false;
        }

        private void AddCoat(CatFur fur, IList<CellCoord> coords, int head)
        {
            Sprite bar = FaceSprites.Box(_pitch * 0.07f, _pitch * 0.2f, _pitch * 0.03f, Color.white);
            Sprite patch = FaceSprites.Ellipse(_pitch * 0.5f, _pitch * 0.42f, Color.white);
            Color stripe = fur.Shade;
            stripe.a = 0.6f;

            for (int i = 0; i < _cells.Length; i++)
            {
                RectTransform cell = _cells[i];
                if (fur.Stripes)
                {
                    float y = _pitch * 0.34f;
                    if (i == head)
                    {
                        Decor(cell, "Stripe0", -0.1f * _pitch, y, bar, stripe);
                        Decor(cell, "Stripe1", 0f, y + (_pitch * 0.02f), bar, stripe);
                        Decor(cell, "Stripe2", 0.1f * _pitch, y, bar, stripe);
                    }
                    else
                    {
                        Decor(cell, "Stripe0", -0.14f * _pitch, y, bar, stripe);
                        Decor(cell, "Stripe1", 0.14f * _pitch, y, bar, stripe);
                    }
                }
                else if (fur.Patches && (i % 2 == 0))
                {
                    Color patchColor = (i % 4 == 0) ? CozyPalette.Hex("E7913F") : CozyPalette.Hex("6B4630");
                    patchColor.a = 0.9f;
                    float px = (i == head) ? -0.18f * _pitch : 0.12f * _pitch;
                    float py = (i == head) ? 0.16f * _pitch : -0.04f * _pitch;
                    Decor(cell, "Patch", px, py, patch, patchColor);
                }
            }
        }

        private void AddEars(CatFur fur, RectTransform headCell)
        {
            float w = _pitch * 0.34f, h = _pitch * 0.36f;
            Sprite ear = CozySprites.Ear(w, h);
            Sprite inner = CozySprites.Ear(w * 0.55f, h * 0.58f);
            Color body = fur.Body;
            float x = _pitch * 0.27f;
            float y = (_pitch * 0.5f) + (h * 0.5f) - (_pitch * 0.07f);

            _earL = Decor(headCell, "EarL", -x, y, ear, body);
            _earR = Decor(headCell, "EarR", x, y, ear, body);
            Decor(_earL, "EarInnerL", 0f, -h * 0.08f, inner, fur.InnerEar);
            Decor(_earR, "EarInnerR", 0f, -h * 0.08f, inner, fur.InnerEar);
            SetEarAngles(0f);
        }

        /// <summary>
        /// On the board the tail tucks in and curls up over the back so it never pokes past the rug's edge.
        /// </summary>
        public void SetOnBoard(bool onBoard)
        {
            _onBoard = onBoard;
            if (_tail == null) return;
            // Pull the tail root inward by 0.3 of a cell and shrink it a little while on the board.
            Vector2 inward = -_tailOffset.normalized * (_pitch * 0.3f);
            _tail.anchoredPosition = onBoard ? _tailOffset + inward : _tailOffset;
            _tail.localScale = new Vector3(_tailFlip * (onBoard ? 0.8f : 1f), onBoard ? 0.8f : 1f, 1f);
        }

        private void AddTail(CatFur fur, IList<CellCoord> coords, int head, int tail, RectTransform tailCell)
        {
            CellCoord c = coords[tail];
            float size = _pitch * 0.62f;
            Sprite sprite = CozySprites.Tail(size, size);
            Vector2 offset;
            if (!Has(coords, c.X + 1, c.Y))
            {
                _tailBaseAngle = 0f; _tailFlip = 1f;
                offset = new Vector2((_pitch * 0.5f) + (size * 0.38f), -_pitch * 0.12f);
            }
            else if (!Has(coords, c.X - 1, c.Y))
            {
                _tailBaseAngle = 0f; _tailFlip = -1f;
                offset = new Vector2((-_pitch * 0.5f) - (size * 0.38f), -_pitch * 0.12f);
            }
            else if (!Has(coords, c.X, c.Y - 1))
            {
                _tailBaseAngle = -90f; _tailFlip = 1f;
                offset = new Vector2(_pitch * 0.12f, (-_pitch * 0.5f) - (size * 0.38f));
            }
            else if (!Has(coords, c.X, c.Y + 1) && tail != head)
            {
                _tailBaseAngle = 90f; _tailFlip = 1f;
                offset = new Vector2(-_pitch * 0.12f, (_pitch * 0.5f) + (size * 0.38f));
            }
            else
            {
                _tail = null; // fully enclosed: nowhere for a tail to go
                return;
            }

            _tail = Decor(tailCell, "Tail", 0f, 0f, sprite, fur.Body);
            _tail.sizeDelta = new Vector2(size, size);
            // Set the pivot first, then place it, so the tail root sits exactly at the offset.
            _tail.pivot = new Vector2(0.1f, 0.12f);
            _tailOffset = offset;
            _tail.anchoredPosition = offset;
            _tail.localScale = new Vector3(_tailFlip, 1f, 1f);
        }

        private static RectTransform NewRect(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            return rt;
        }

        // Image child centred on its parent at an offset in local px.
        private RectTransform Decor(RectTransform parent, string name, float x, float y, Sprite sprite, Color tint)
        {
            RectTransform rt = NewRect(name, parent);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(sprite.rect.width / sprite.pixelsPerUnit, sprite.rect.height / sprite.pixelsPerUnit);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = tint;
            image.raycastTarget = false;
            return rt;
        }
    }
}
