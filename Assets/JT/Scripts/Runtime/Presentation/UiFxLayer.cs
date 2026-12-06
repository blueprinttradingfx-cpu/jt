using JT.Runtime.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Presentation
{
    /// <summary>
    /// A pooled burst-particle layer for the gameplay canvas: soft dust puffs, sparkles, hearts and
    /// confetti. One layer lives on the root canvas; particles are plain uGUI Images moved in Update
    /// with unscaled time. Skipped entirely when reduced motion is on. View only; not verified in Unity.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiFxLayer : MonoBehaviour
    {
        private const string LayerName = "CozyFx";
        private const int MaxParticles = 160;

        private struct Particle
        {
            public bool Alive;
            public Vector2 Position, Velocity;
            public float Gravity, Age, Life, Size0, Size1, Rotation, Spin, Drag;
            public bool Twinkle;
            public Color Color;
        }

        private readonly Particle[] _particles = new Particle[MaxParticles];
        private readonly Image[] _images = new Image[MaxParticles];
        private RectTransform _rect;
        private int _cursor;

        private static Sprite _puff, _sparkle, _heart, _confetti, _ring, _coin;

        /// <summary>Finds or creates the layer on the canvas's root canvas.</summary>
        public static UiFxLayer For(Canvas canvas)
        {
            if (canvas == null) return null;
            Transform root = canvas.rootCanvas.transform;
            Transform existing = root.Find(LayerName);
            UiFxLayer layer = existing != null ? existing.GetComponent<UiFxLayer>() : null;
            if (layer == null)
            {
                var go = new GameObject(LayerName, typeof(RectTransform));
                go.transform.SetParent(root, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                layer = go.AddComponent<UiFxLayer>();
                layer.transform.SetAsLastSibling();
            }
            return layer;
        }

        private void Awake()
        {
            _rect = (RectTransform)transform;
        }

        // ---- bursts ------------------------------------------------------------

        /// <summary>Soft cream dust puffs where a cat settles onto the rug.</summary>
        public void Puff(Vector3 worldPosition, int count = 7)
        {
            if (UiMotionPreferences.ReduceMotion) return;
            Vector2 origin = ToLocal(worldPosition);
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.3f, 0.3f);
                float speed = Random.Range(40f, 90f);
                Spawn(PuffSprite(), origin, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, -20f,
                    Random.Range(0.35f, 0.55f), Random.Range(26f, 36f), Random.Range(48f, 64f), 0f, 0f,
                    new Color(1f, 0.95f, 0.85f, 0.9f));
            }
        }

        /// <summary>Gold sparkles and pink hearts rising from a placement.</summary>
        public void Delight(Vector3 worldPosition)
        {
            if (UiMotionPreferences.ReduceMotion) return;
            Vector2 origin = ToLocal(worldPosition);
            for (int i = 0; i < 5; i++)
            {
                float angle = Random.Range(0.3f, Mathf.PI - 0.3f);
                Spawn(SparkleSprite(), origin, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(60f, 130f),
                    -60f, Random.Range(0.5f, 0.8f), 14f, 24f, Random.Range(0f, 90f), Random.Range(-200f, 200f),
                    CozyPalette.Gold, 1.6f, true);
            }
            for (int i = 0; i < 2; i++)
            {
                Spawn(HeartSprite(), origin + new Vector2(Random.Range(-14f, 14f), 8f),
                    new Vector2(Random.Range(-15f, 15f), Random.Range(70f, 100f)), -10f,
                    Random.Range(0.7f, 1f), 14f, 22f, Random.Range(-15f, 15f), 0f, CozyPalette.RugPink);
            }
        }

        /// <summary>A quick expanding ring where a piece lands: the "pop" that sells the placement.</summary>
        public void Ring(Vector3 worldPosition, Color color, float endSize = 150f)
        {
            if (UiMotionPreferences.ReduceMotion) return;
            Spawn(RingSprite(), ToLocal(worldPosition), Vector2.zero, 0f, 0.38f, 36f, endSize, 0f, 0f,
                new Color(color.r, color.g, color.b, 0.85f), 0f, false);
        }

        /// <summary>Radial star burst with a ring and a soft glow flash: used when a level is cleared.</summary>
        public void Burst(Vector3 worldPosition, int count = 18)
        {
            if (UiMotionPreferences.ReduceMotion) return;
            Vector2 origin = ToLocal(worldPosition);
            Spawn(PuffSprite(), origin, Vector2.zero, 0f, 0.45f, 60f, 260f, 0f, 0f,
                new Color(1f, 0.9f, 0.55f, 0.75f), 0f, false);
            Spawn(RingSprite(), origin, Vector2.zero, 0f, 0.55f, 50f, 260f, 0f, 0f,
                new Color(1f, 0.85f, 0.35f, 0.9f), 0f, false);
            Color[] colors = { CozyPalette.Gold, CozyPalette.RugPink, CozyPalette.Cream, CozyPalette.Hex("8ED4FF") };
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
                float speed = Random.Range(160f, 300f);
                Spawn(SparkleSprite(), origin, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, -80f,
                    Random.Range(0.6f, 1f), 26f, 6f, Random.Range(0f, 90f), Random.Range(-240f, 240f),
                    colors[i % colors.Length], 2.2f, true);
            }
        }

        /// <summary>Two confetti cannons from the lower corners, fanned toward the middle.</summary>
        public void Cannons(int perSide = 22)
        {
            if (UiMotionPreferences.ReduceMotion) return;
            Rect r = _rect.rect;
            Color[] colors =
            {
                CozyPalette.Gold, CozyPalette.RugPink, CozyPalette.Orange,
                CozyPalette.Hex("8EEA9E"), CozyPalette.Hex("8ED4FF"), CozyPalette.Cream
            };
            for (int side = 0; side < 2; side++)
            {
                float dir = side == 0 ? 1f : -1f;
                Vector2 origin = new Vector2(side == 0 ? r.xMin + 10f : r.xMax - 10f, r.yMin + r.height * 0.18f);
                for (int i = 0; i < perSide; i++)
                {
                    float angle = Random.Range(55f, 80f) * Mathf.Deg2Rad;
                    float speed = Random.Range(420f, 700f);
                    Spawn(ConfettiSprite(), origin, new Vector2(Mathf.Cos(angle) * dir, Mathf.Sin(angle)) * speed,
                        -520f, Random.Range(1.3f, 2f), Random.Range(9f, 14f), Random.Range(9f, 14f),
                        Random.Range(0f, 360f), Random.Range(-540f, 540f), colors[(i + side) % colors.Length],
                        1.4f, false);
                }
            }
        }

        /// <summary>A few small gold coins popping up from a point (rewards).</summary>
        public void Coins(Vector3 worldPosition, int count = 6)
        {
            if (UiMotionPreferences.ReduceMotion) return;
            Vector2 origin = ToLocal(worldPosition);
            for (int i = 0; i < count; i++)
            {
                float angle = Random.Range(0.5f, Mathf.PI - 0.5f);
                Spawn(CoinSprite(), origin, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(160f, 260f),
                    -520f, Random.Range(0.7f, 1f), 22f, 18f, 0f, Random.Range(-120f, 120f), Color.white, 0.6f, false);
            }
        }

        /// <summary>Confetti pouring from the top of the screen.</summary>
        public void Confetti(int count = 48)
        {
            if (UiMotionPreferences.ReduceMotion) return;
            Rect r = _rect.rect;
            Color[] colors =
            {
                CozyPalette.Gold, CozyPalette.RugPink, CozyPalette.Orange,
                CozyPalette.Hex("8EEA9E"), CozyPalette.Hex("8ED4FF"), CozyPalette.Cream
            };
            for (int i = 0; i < count; i++)
            {
                var pos = new Vector2(Random.Range(r.xMin, r.xMax), r.yMax + Random.Range(0f, 80f));
                Spawn(ConfettiSprite(), pos, new Vector2(Random.Range(-60f, 60f), Random.Range(-160f, -60f)),
                    -90f, Random.Range(1.4f, 2.2f), Random.Range(9f, 14f), Random.Range(9f, 14f),
                    Random.Range(0f, 360f), Random.Range(-360f, 360f), colors[i % colors.Length]);
            }
        }

        // ---- engine ------------------------------------------------------------

        private void Spawn(Sprite sprite, Vector2 position, Vector2 velocity, float gravity, float life,
            float size0, float size1, float rotation, float spin, Color color, float drag = 0f, bool twinkle = false)
        {
            int index = _cursor;
            _cursor = (_cursor + 1) % MaxParticles; // oldest particle is recycled when the pool is full
            if (_images[index] == null) _images[index] = CreateImage(index);

            _particles[index] = new Particle
            {
                Alive = true, Position = position, Velocity = velocity, Gravity = gravity, Age = 0f,
                Life = life, Size0 = size0, Size1 = size1, Rotation = rotation, Spin = spin, Color = color,
                Drag = drag, Twinkle = twinkle
            };
            Image image = _images[index];
            image.sprite = sprite;
            image.color = color;
            image.gameObject.SetActive(true);
            Apply(index);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < MaxParticles; i++)
            {
                if (!_particles[i].Alive) continue;
                ref Particle p = ref _particles[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    p.Alive = false;
                    if (_images[i] != null) _images[i].gameObject.SetActive(false);
                    continue;
                }
                p.Velocity.y += p.Gravity * dt;
                if (p.Drag > 0f) p.Velocity *= Mathf.Max(0f, 1f - (p.Drag * dt));
                p.Position += p.Velocity * dt;
                p.Rotation += p.Spin * dt;
                Apply(i);
            }
        }

        private void Apply(int index)
        {
            Particle p = _particles[index];
            Image image = _images[index];
            float u = Mathf.Clamp01(p.Age / p.Life);
            float size = p.Twinkle
                ? Mathf.Max(0.01f, Mathf.Max(p.Size0, p.Size1) * Mathf.Sin(u * Mathf.PI)) // grow, then shrink
                : Mathf.Lerp(p.Size0, p.Size1, u);
            var rt = image.rectTransform;
            rt.anchoredPosition = p.Position;
            rt.sizeDelta = new Vector2(size, size);
            rt.localRotation = Quaternion.Euler(0f, 0f, p.Rotation);
            Color c = p.Color;
            c.a *= p.Twinkle ? 1f - (u * u * u) : 1f - (u * u); // stay solid, then fade out at the end
            image.color = c;
        }

        private Image CreateImage(int index)
        {
            var go = new GameObject("Fx" + index, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private Vector2 ToLocal(Vector3 world)
        {
            if (_rect == null) _rect = (RectTransform)transform;
            Vector3 local = _rect.InverseTransformPoint(world);
            return new Vector2(local.x, local.y);
        }

        private static Sprite RingSprite()
        {
            if (_ring == null) _ring = FaceSprites.Ring(96f, 6f, Color.white);
            return _ring;
        }

        private static Sprite CoinSprite()
        {
            if (_coin == null) _coin = FaceSprites.Ellipse(32f, 32f, CozyPalette.Gold);
            return _coin;
        }

        private static Sprite PuffSprite()
        {
            if (_puff == null) _puff = FaceSprites.Glow(48f, Color.white, 0.9f);
            return _puff;
        }

        private static Sprite SparkleSprite()
        {
            if (_sparkle == null) _sparkle = FaceSprites.Star(32f, Color.white);
            return _sparkle;
        }

        private static Sprite HeartSprite()
        {
            if (_heart == null) _heart = CozySprites.Heart(32f);
            return _heart;
        }

        private static Sprite ConfettiSprite()
        {
            if (_confetti == null) _confetti = FaceSprites.Box(12f, 7f, 2f, Color.white);
            return _confetti;
        }
    }
}
