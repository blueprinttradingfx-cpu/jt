using System.Collections.Generic;
using UnityEngine;

namespace JT.Runtime.Presentation
{
    /// <summary>
    /// Procedural sprites for the cozy cat look: ears, tails, hearts, 9-slice cushions and rugs,
    /// and a tileable wood floor. Sprites are white where they should be tinted with Image.color.
    /// Sizes are design px. Not verified in Unity: needs a look on device.
    /// </summary>
    public static class CozySprites
    {
        private const int Scale = 4;
        private const float SliceUnitsPerPixel = 100f * Scale; // Image sliced scales by 100/PPU, so baked 4x art renders at design size
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>A white, softly rounded triangle ear pointing up. Tint with Image.color.</summary>
        public static Sprite Ear(float w, float h)
        {
            float r = Mathf.Max(1.5f, Mathf.Min(w, h) * 0.07f);
            var poly = new[]
            {
                new Vector2(r * 1.6f, h - r),
                new Vector2(w - (r * 1.6f), h - r),
                new Vector2(w * 0.5f, r * 1.8f)
            };
            return Bake("ear|" + K(w) + "|" + K(h), w, h, (x, y) =>
            {
                float d = PolyDistance(poly, x, y) - r;
                return new Color(1f, 1f, 1f, Cov(d));
            });
        }

        /// <summary>A white curled tail that rises from the lower left. Tint with Image.color.</summary>
        public static Sprite Tail(float w, float h)
        {
            float thickness = Mathf.Max(3f, Mathf.Min(w, h) * 0.3f);
            var pts = new Vector2[20];
            Vector2 p0 = new Vector2(thickness * 0.4f, h - (thickness * 0.6f));
            Vector2 p1 = new Vector2(w * 0.55f, h);
            Vector2 p2 = new Vector2(w * 1.0f, h * 0.5f);
            Vector2 p3 = new Vector2(w - (thickness * 0.7f), thickness * 0.6f);
            for (int i = 0; i < pts.Length; i++)
                pts[i] = Bezier(p0, p1, p2, p3, i / (float)(pts.Length - 1));
            return Bake("tail|" + K(w) + "|" + K(h), w, h, (x, y) =>
            {
                float d = PolylineDistance(pts, x, y) - (thickness * 0.5f);
                return new Color(1f, 1f, 1f, Cov(d));
            });
        }

        /// <summary>A white heart, for love effects. Tint with Image.color.</summary>
        public static Sprite Heart(float size)
        {
            return Bake("heart|" + K(size), size, size, (x, y) =>
            {
                int inside = 0;
                for (int sy = 0; sy < 3; sy++)
                    for (int sx = 0; sx < 3; sx++)
                    {
                        // Map to the implicit heart curve; y is flipped because design y runs down.
                        float u = (((x + ((sx - 1) * 0.33f)) / size) - 0.5f) * 2.7f;
                        float v = (0.5f - ((y + ((sy - 1) * 0.33f)) / size)) * 2.7f + 0.15f;
                        float a = (u * u) + (v * v) - 1f;
                        if ((a * a * a) - (u * u * v * v * v) <= 0f) inside++;
                    }
                return new Color(1f, 1f, 1f, inside / 9f);
            });
        }

        /// <summary>
        /// A 9-slice rounded panel (use Image.Type.Sliced, tint white). The top is a little lighter
        /// than the bottom, and an optional rim is drawn inside the edge.
        /// </summary>
        public static Sprite Slice(int radius, Color fill, Color rim, int rimPixels)
        {
            string key = "slice|" + radius + "|" + ColorUtility.ToHtmlStringRGBA(fill) + "|" +
                         ColorUtility.ToHtmlStringRGBA(rim) + "|" + rimPixels;
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            int designSize = (radius * 2) + 6;
            int size = designSize * Scale;
            var pixels = new Color32[size * size];
            float half = designSize * 0.5f;
            float corner = half - radius;
            for (int y = 0; y < size; y++)
            {
                float vertical = y / (float)(size - 1); // 0 bottom, 1 top
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(((x + 0.5f) / Scale) - half) - corner;
                    float py = Mathf.Abs(((y + 0.5f) / Scale) - half) - corner;
                    float outside = Mathf.Sqrt((Mathf.Max(px, 0f) * Mathf.Max(px, 0f)) +
                                               (Mathf.Max(py, 0f) * Mathf.Max(py, 0f)));
                    float d = Mathf.Min(Mathf.Max(px, py), 0f) + outside - radius;
                    float alpha = Mathf.Clamp01(0.5f - (d * Scale));
                    if (alpha <= 0f)
                    {
                        pixels[(y * size) + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }

                    Color c = Color.Lerp(Shade(fill, 0.92f), Shade(fill, 1.06f), vertical);
                    if (rimPixels > 0 && d > -rimPixels) c = Color.Lerp(c, rim, rim.a);
                    c.a = fill.a * alpha;
                    pixels[(y * size) + x] = c;
                }
            }

            Texture2D texture = BakedTexture.Create(size, size, pixels, TextureWrapMode.Clamp);
            float border = (radius + 2f) * Scale;
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                SliceUnitsPerPixel, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// A 9-slice rounded outline: a flat fill and a crisp ring of the given thickness just inside
        /// the edge (the design's rug slots: white 2.5px ring over a faint white fill). Tint white.
        /// </summary>
        public static Sprite Outlined(int radius, Color fill, Color ring, float thickness)
        {
            string key = "outl|" + radius + "|" + ColorUtility.ToHtmlStringRGBA(fill) + "|" +
                         ColorUtility.ToHtmlStringRGBA(ring) + "|" + K(thickness);
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            int designSize = (radius * 2) + 6;
            int size = designSize * Scale;
            var pixels = new Color32[size * size];
            float half = designSize * 0.5f;
            float corner = half - radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(((x + 0.5f) / Scale) - half) - corner;
                    float py = Mathf.Abs(((y + 0.5f) / Scale) - half) - corner;
                    float outside = Mathf.Sqrt((Mathf.Max(px, 0f) * Mathf.Max(px, 0f)) +
                                               (Mathf.Max(py, 0f) * Mathf.Max(py, 0f)));
                    float d = Mathf.Min(Mathf.Max(px, py), 0f) + outside - radius;
                    float inside = Mathf.Clamp01(0.5f - (d * Scale));
                    if (inside <= 0f)
                    {
                        pixels[(y * size) + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }

                    float band = Mathf.Clamp01(0.5f + ((d + thickness) * Scale));
                    Color c = Color.Lerp(fill, ring, band);
                    c.a = Mathf.Lerp(fill.a, ring.a, band) * inside;
                    pixels[(y * size) + x] = c;
                }
            }

            Texture2D texture = BakedTexture.Create(size, size, pixels, TextureWrapMode.Clamp);
            float border = (radius + 2f) * Scale;
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                SliceUnitsPerPixel, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// Tileable 48 design px zigzag (the design rug's chevron): faint white V stripes.
        /// Use Image.Type.Tiled, tint white, and mask it to the rug.
        /// </summary>
        public static Sprite Chevron(float alpha)
        {
            string key = "chev|" + K(alpha);
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            const int designSize = 48;
            int size = designSize * Scale;
            var pixels = new Color32[size * size];
            const int sub = 2;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < sub; sy++)
                        for (int sx = 0; sx < sub; sx++)
                        {
                            float dx = (x + ((sx + 0.5f) / sub)) / Scale;
                            float dy = (y + ((sy + 0.5f) / sub)) / Scale;
                            float tri = Mathf.Abs(dx - 24f);
                            float v = Mathf.Repeat(dy + tri, 48f);
                            if (v < 24f) hit++;
                        }
                    pixels[(y * size) + x] = new Color(1f, 1f, 1f, alpha * hit / (sub * sub));
                }
            }

            Texture2D texture = BakedTexture.Create(size, size, pixels, TextureWrapMode.Repeat);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                SliceUnitsPerPixel, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>Tileable warm wood planks (use Image.Type.Tiled, tint white).</summary>
        public static Sprite WoodFloor()
        {
            const string key = "wood";
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            const int designSize = 96;
            const int designPlank = 48;
            int size = designSize * Scale;
            int plank = designPlank * Scale;
            Color light = CozyPalette.WoodLight;
            Color dark = CozyPalette.WoodDark;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int plankIndex = x / plank;
                    float local = (x % plank) / (float)plank;
                    float tone = plankIndex == 0 ? 0.25f : 0.55f;
                    // Wavy grain streaks, repeating cleanly in y.
                    float grain = 0.5f + (0.5f * Mathf.Sin(((y / (float)size) * Mathf.PI * 2f * 2f) +
                                                           (local * 9f) + (plankIndex * 1.7f)));
                    tone += grain * 0.12f;
                    Color c = Color.Lerp(light, dark, Mathf.Clamp01(tone));
                    float seam = Mathf.Min(x % plank, (plank - 1) - (x % plank)) / (float)Scale;
                    c = Color.Lerp(c, dark, 0.65f * Mathf.Clamp01(1.5f - seam + 0.5f));
                    pixels[(y * size) + x] = c;
                }
            }

            Texture2D texture = BakedTexture.Create(size, size, pixels, TextureWrapMode.Repeat);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                SliceUnitsPerPixel, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// A button/panel face baked at its exact size (Block Pals style): top-to-bottom two-colour
        /// gradient and a light band along the top edge. Colours are baked in; use Image.Type.Simple
        /// and a white tint. Put a darker flat copy a few px below it for the raised lip.
        /// </summary>
        /// <summary>
        /// A crisp rounded face baked at its exact size in white (flat) or white-to-light-grey (gradient),
        /// meant to be tinted through Image.color so state code can still recolour the Image.
        /// </summary>
        public static Sprite Tintable(float w, float h, float radius, bool gradient)
        {
            float r = Mathf.Min(radius, Mathf.Min(w, h) * 0.5f);
            return gradient
                ? Face(w, h, r, Color.white, new Color(0.86f, 0.86f, 0.86f, 1f), 0f, 0f)
                : Face(w, h, r, Color.white, Color.white, 0f, 0f);
        }

        public static Sprite Face(float w, float h, float radius, Color top, Color bottom,
            float highlightPx, float highlightAlpha)
        {
            string key = "face|" + K(w) + "|" + K(h) + "|" + K(radius) + "|" + ColorUtility.ToHtmlStringRGBA(top) + "|" +
                         ColorUtility.ToHtmlStringRGBA(bottom) + "|" + K(highlightPx) + "|" + K(highlightAlpha);
            return Bake(key, w, h, (x, y) =>
            {
                float cover = Cov(RoundBoxSdf(x, y, w, h, radius));
                if (cover <= 0f) return Color.clear;
                Color c = Color.Lerp(top, bottom, y / h);
                if (highlightPx > 0f)
                {
                    float band = 1f - Cov(RoundBoxSdf(x, y - highlightPx, w, h, radius));
                    float a = highlightAlpha * band;
                    c = Color.Lerp(c, Color.white, a);
                }
                c.a = cover;
                return c;
            });
        }

        /// <summary>
        /// A blurred rounded-box shadow. The sprite is bigger than the box by pad on every side;
        /// place it at (x - pad, y - pad) with size (w + 2 pad, h + 2 pad). Image.Type.Simple.
        /// </summary>
        public static Sprite Soft(float w, float h, float radius, float blur, Color color, out float pad)
        {
            pad = Mathf.Ceil(blur * 1.2f);
            float p = pad;
            string key = "soft|" + K(w) + "|" + K(h) + "|" + K(radius) + "|" + K(blur) + "|" + ColorUtility.ToHtmlStringRGBA(color);
            return Bake(key, w + (2f * p), h + (2f * p), (x, y) =>
            {
                float sdf = RoundBoxSdf(x - p, y - p, w, h, radius);
                float a = Mathf.Clamp01(0.5f - (sdf / blur));
                a = a * a * (3f - (2f * a));
                Color c = color;
                c.a *= a;
                return c;
            });
        }

        private static float RoundBoxSdf(float x, float y, float w, float h, float radius)
        {
            radius = Mathf.Min(radius, Mathf.Min(w, h) * 0.5f);
            float px = Mathf.Abs(x - (w * 0.5f)) - ((w * 0.5f) - radius);
            float py = Mathf.Abs(y - (h * 0.5f)) - ((h * 0.5f) - radius);
            float ox = Mathf.Max(px, 0f), oy = Mathf.Max(py, 0f);
            return Mathf.Min(Mathf.Max(px, py), 0f) + Mathf.Sqrt((ox * ox) + (oy * oy)) - radius;
        }

        // ---- helpers -----------------------------------------------------------

        private static Sprite Bake(string key, float w, float h, System.Func<float, float, Color> sample)
        {
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            int tw = Mathf.Max(1, Mathf.CeilToInt(w * Scale));
            int th = Mathf.Max(1, Mathf.CeilToInt(h * Scale));
            var pixels = new Color32[tw * th];
            float sx = w / tw, sy = h / th;
            for (int ty = 0; ty < th; ty++)
            {
                float y = h - ((ty + 0.5f) * sy); // texture rows run bottom-up, design y runs top-down
                for (int tx = 0; tx < tw; tx++)
                    pixels[(ty * tw) + tx] = sample((tx + 0.5f) * sx, y);
            }

            Texture2D tex = BakedTexture.Create(tw, th, pixels, TextureWrapMode.Clamp);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), Scale);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Cache[key] = sprite;
            return sprite;
        }

        private static string K(float v) => v.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);

        private static float Cov(float sdf) => Mathf.Clamp01(0.5f - (sdf * Scale));

        private static Color Shade(Color c, float factor)
        {
            return new Color(Mathf.Clamp01(c.r * factor), Mathf.Clamp01(c.g * factor), Mathf.Clamp01(c.b * factor), c.a);
        }

        private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float u = 1f - t;
            return (u * u * u * a) + (3f * u * u * t * b) + (3f * u * t * t * c) + (t * t * t * d);
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            float t = len2 > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
            return Vector2.Distance(p, a + (ab * t));
        }

        private static float PolylineDistance(Vector2[] pts, float x, float y)
        {
            var p = new Vector2(x, y);
            float best = float.MaxValue;
            for (int i = 0; i < pts.Length - 1; i++)
                best = Mathf.Min(best, SegmentDistance(p, pts[i], pts[i + 1]));
            return best;
        }

        // Signed distance to a convex polygon: negative inside.
        private static float PolyDistance(Vector2[] poly, float x, float y)
        {
            var p = new Vector2(x, y);
            float best = float.MaxValue;
            bool inside = true;
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[(i + 1) % poly.Length];
                best = Mathf.Min(best, SegmentDistance(p, a, b));
                float cross = ((b.x - a.x) * (p.y - a.y)) - ((b.y - a.y) * (p.x - a.x));
                if (cross > 0f) inside = false; // design y runs down, so the inside is on one fixed side
            }
            return inside ? -best : best;
        }
    }
}
