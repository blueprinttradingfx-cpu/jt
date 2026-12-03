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
        private const int MaxParticles = 96;

        private struct Particle
        {
            public bool Alive;
            public Vector2 Position, Velocity;
            public float Gravity, Age, Life, Size0, Size1, Rotation, Spin;
            public Color Color;
        }

        private readonly Particle[] _particles = new Particle[MaxParticles];
        private readonly Image[] _images = new Image[MaxParticles];
        private RectTransform _rect;
        private int _cursor;

        private static Sprite _puff, _sparkle, _heart, _confetti;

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
                    -60f, Random.Range(0.5f, 0.8f), 18f, 4f, Random.Range(0f, 90f), Random.Range(-200f, 200f),
                    CozyPalette.Gold);
            }
            for (int i = 0; i < 2; i++)
            {
                Spawn(HeartSprite(), origin + new Vector2(Random.Range(-14f, 14f), 8f),
                    new Vector2(Random.Range(-15f, 15f), Random.Range(70f, 100f)), -10f,
                    Random.Range(0.7f, 1f), 14f, 22f, Random.Range(-15f, 15f), 0f, CozyPalette.RugPink);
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
            float size0, float size1, float rotation, float spin, Color color)
        {
            int index = _cursor;
            _cursor = (_cursor + 1) % MaxParticles; // oldest particle is recycled when the pool is full
            if (_images[index] == null) _images[index] = CreateImage(index);

            _particles[index] = new Particle
            {
                Alive = true, Position = position, Velocity = velocity, Gravity = gravity, Age = 0f,
                Life = life, Size0 = size0, Size1 = size1, Rotation = rotation, Spin = spin, Color = color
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
            float size = Mathf.Lerp(p.Size0, p.Size1, u);
            var rt = image.rectTransform;
            rt.anchoredPosition = p.Position;
            rt.sizeDelta = new Vector2(size, size);
            rt.localRotation = Quaternion.Euler(0f, 0f, p.Rotation);
            Color c = p.Color;
            c.a *= 1f - (u * u); // stay solid, then fade out at the end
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
