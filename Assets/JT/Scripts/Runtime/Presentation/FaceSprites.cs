using System.Collections.Generic;
using UnityEngine;

namespace JT.Runtime.Presentation
{
    /// <summary>
    /// Small procedural sprites for faces and Home props (eyes, arcs, mouths, stars, rounded boxes).
    /// Colours are baked in, so images that use them stay white-tinted. Sizes are design px (y down).
    /// Ported from the Railey Block Pals MascotSprites, trimmed to what Home needs.
    /// Not verified in Unity: needs a look on device.
    /// </summary>
    public static class FaceSprites
    {
        private const int Scale = 4;
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Box(float w, float h, float radius, Color fill)
        {
            string key = "box|" + K(w) + "|" + K(h) + "|" + K(radius) + "|" + ColorUtility.ToHtmlStringRGBA(fill);
            return Bake(key, w, h, (x, y) =>
            {
                float cover = Cov(BoxSdf(x, y, w, h, radius));
                if (cover <= 0f) return Color.clear;
                Color c = fill;
                c.a *= cover;
                return c;
            });
        }

        public static Sprite Ellipse(float w, float h, Color fill)
        {
            string key = "ell|" + K(w) + "|" + K(h) + "|" + ColorUtility.ToHtmlStringRGBA(fill);
            return Bake(key, w, h, (x, y) =>
            {
                Color c = fill;
                c.a *= Cov(EllipseSdf(x, y, w / 2f, h / 2f, w, h));
                return c;
            });
        }

        /// <summary>Dark oval eye with a small upper-left highlight.</summary>
        public static Sprite Eye(float w, float h, Color ink)
        {
            string key = "eye|" + K(w) + "|" + K(h) + "|" + ColorUtility.ToHtmlStringRGBA(ink);
            return Bake(key, w, h, (x, y) =>
            {
                float cover = Cov(EllipseSdf(x, y, w / 2f, h / 2f, w, h));
                if (cover <= 0f) return Color.clear;
                float band = 1f - Cov(EllipseSdf(x - 1f, y - 2f, w / 2f, h / 2f, w, h));
                Color c = Over(new Color(1f, 1f, 1f, 0.35f * band), ink);
                c.a = cover;
                return c;
            });
        }

        /// <summary>Upper half of a ring: a closed eye, or a frown.</summary>
        public static Sprite Arch(float w, float h, float thickness, Color ink)
        {
            string key = "arch|" + K(w) + "|" + K(h) + "|" + K(thickness) + "|" + ColorUtility.ToHtmlStringRGBA(ink);
            return Bake(key, w, h, (x, y) =>
            {
                float outer = Cov(EllipseSdf(x, y, w / 2f, h, w, h * 2f));
                float inner = Cov(EllipseSdf(x, y, w / 2f, h, w - 0.01f, (h - thickness) * 2f));
                float upper = Mathf.Clamp01((h - y) * Scale + 0.5f);
                Color c = ink;
                c.a = Mathf.Clamp01(outer - inner) * upper;
                return c;
            });
        }

        /// <summary>Lower half of a ring: a gentle smile line.</summary>
        public static Sprite Smile(float w, float h, float thickness, Color ink)
        {
            string key = "smile|" + K(w) + "|" + K(h) + "|" + K(thickness) + "|" + ColorUtility.ToHtmlStringRGBA(ink);
            return Bake(key, w, h, (x, y) =>
            {
                float outer = Cov(EllipseSdf(x, y, w / 2f, 0f, w, h * 2f));
                float inner = Cov(EllipseSdf(x, y, w / 2f, 0f, w - 0.01f, (h - thickness) * 2f));
                float lower = Mathf.Clamp01(y * Scale + 0.5f);
                Color c = ink;
                c.a = Mathf.Clamp01(outer - inner) * lower;
                return c;
            });
        }

        /// <summary>Half-ellipse mouth: a white-toothed smile, or an open mouth with a tongue.</summary>
        public static Sprite Mouth(float w, float h, Color fill, Color ink, Color tongue, bool hasTongue)
        {
            string key = "mouth|" + K(w) + "|" + K(h) + "|" + ColorUtility.ToHtmlStringRGBA(fill) + "|" +
                ColorUtility.ToHtmlStringRGBA(ink) + "|" + ColorUtility.ToHtmlStringRGBA(tongue) + "|" + hasTongue;
            const float side = 2f, top = 3f, bottom = 2f;
            return Bake(key, w, h, (x, y) =>
            {
                float lower = Mathf.Clamp01(y * Scale + 0.5f);
                float outer = Cov(EllipseSdf(x, y, w / 2f, 0f, w, h * 2f)) * lower;
                if (outer <= 0f) return Color.clear;

                float innerH = h - bottom - top;
                float inner = Cov(EllipseSdf(x, y - top, w / 2f, 0f, w - 2f * side, Mathf.Max(0.1f, innerH) * 2f)) *
                    Mathf.Clamp01((y - top) * Scale + 0.5f);

                Color c = Over(new Color(fill.r, fill.g, fill.b, fill.a * inner), new Color(ink.r, ink.g, ink.b, 1f));
                if (hasTongue)
                {
                    float tx = w / 2f, ty = h - bottom, ta = w * 0.25f, tb = innerH * 0.55f;
                    float inTongue = Cov(EllipseSdf(x, y, tx, ty, ta * 2f, tb * 2f)) *
                        Mathf.Clamp01((ty - y) * Scale + 0.5f);
                    c = Over(new Color(tongue.r, tongue.g, tongue.b, tongue.a * inTongue * inner), c);
                }
                c.a = outer;
                return c;
            });
        }

        /// <summary>Four-point sparkle.</summary>
        public static Sprite Star(float size, Color color)
        {
            string key = "star|" + K(size) + "|" + ColorUtility.ToHtmlStringRGBA(color);
            Vector2[] poly =
            {
                new Vector2(12f, 1f), new Vector2(14.6f, 9.4f), new Vector2(23f, 12f), new Vector2(14.6f, 14.6f),
                new Vector2(12f, 23f), new Vector2(9.4f, 14.6f), new Vector2(1f, 12f), new Vector2(9.4f, 9.4f),
            };
            return Bake(key, size, size, (x, y) =>
            {
                float step = 0.25f / Scale;
                int inside = 0;
                for (int i = 0; i < 4; i++)
                {
                    float sx = (x + ((i & 1) == 0 ? -step : step)) / size * 24f;
                    float sy = (y + ((i & 2) == 0 ? -step : step)) / size * 24f;
                    if (InPoly(poly, sx, sy)) inside++;
                }
                Color c = color;
                c.a *= inside / 4f;
                return c;
            });
        }

        /// <summary>Five-point star (rating star).</summary>
        public static Sprite Star5(float size, Color color)
        {
            string key = "star5|" + K(size) + "|" + ColorUtility.ToHtmlStringRGBA(color);
            var poly = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = (-90f + i * 36f) * Mathf.Deg2Rad;
                float radius = (i % 2 == 0) ? 11.5f : 4.9f;
                poly[i] = new Vector2(12f + Mathf.Cos(angle) * radius, 12.8f + Mathf.Sin(angle) * radius);
            }
            return Bake(key, size, size, (x, y) =>
            {
                float step = 0.25f / Scale;
                int inside = 0;
                for (int i = 0; i < 4; i++)
                {
                    float sx = (x + ((i & 1) == 0 ? -step : step)) / size * 24f;
                    float sy = (y + ((i & 2) == 0 ? -step : step)) / size * 24f;
                    if (InPoly(poly, sx, sy)) inside++;
                }
                Color c = color;
                c.a *= inside / 4f;
                return c;
            });
        }

        /// <summary>Ring with the given stroke thickness (design px).</summary>
        public static Sprite Ring(float size, float thickness, Color color)
        {
            string key = "ring|" + K(size) + "|" + K(thickness) + "|" + ColorUtility.ToHtmlStringRGBA(color);
            return Bake(key, size, size, (x, y) =>
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f, size / 2f));
                float sdf = Mathf.Abs(dist - (size / 2f - thickness / 2f)) - thickness / 2f;
                Color c = color;
                c.a *= Cov(sdf);
                return c;
            });
        }

        /// <summary>Soft radial glow, brightest in the centre.</summary>
        public static Sprite Glow(float size, Color color, float alpha)
        {
            string key = "glow|" + K(size) + "|" + ColorUtility.ToHtmlStringRGBA(color) + "|" + K(alpha);
            return Bake(key, size, size, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                Color c = color;
                c.a = alpha * Mathf.Clamp01(1f - d / 0.68f);
                return c;
            });
        }

        /// <summary>Vertical alpha fade: opaque at the top (or bottom) of the sprite, clear at the other end.</summary>
        public static Sprite Fade(bool opaqueAtTop, Color color)
        {
            string key = "fade|" + opaqueAtTop + "|" + ColorUtility.ToHtmlStringRGBA(color);
            return Bake(key, 4f, 64f, (x, y) =>
            {
                float t = y / 64f; // 0 at top, 1 at bottom (design y runs top-down)
                float a = opaqueAtTop ? 1f - t : t;
                Color c = color;
                c.a *= a * a;
                return c;
            });
        }

        /// <summary>
        /// A jigsaw piece: a size x size body with a round tab on each edge (1 out, -1 in, 0 flat),
        /// in order top, right, bottom, left. The sprite is 1.4 x size so tabs have room (0.2 x size margin).
        /// </summary>
        public static Sprite Jigsaw(float size, int top, int right, int bottom, int left, Color fill)
        {
            string key = "jig|" + K(size) + "|" + top + right + bottom + left + "|" + ColorUtility.ToHtmlStringRGBA(fill);
            float full = size * 1.4f, m = size * 0.2f;
            float r = size * 0.13f, off = size * 0.083f, mid = size * 0.5f;
            int[] kinds = { top, right, bottom, left };
            // Tab circle centres: outward when kind = 1, inward when kind = -1
            Vector2[] centres = new Vector2[4];
            centres[0] = new Vector2(m + mid, m - off * top);
            centres[1] = new Vector2(m + size + off * right, m + mid);
            centres[2] = new Vector2(m + mid, m + size + off * bottom);
            centres[3] = new Vector2(m - off * left, m + mid);
            return Bake(key, full, full, (x, y) =>
            {
                float d = BoxSdf(x - m, y - m, size, size, size * 0.04f);
                for (int i = 0; i < 4; i++)
                    if (kinds[i] == 1) d = Mathf.Min(d, Vector2.Distance(new Vector2(x, y), centres[i]) - r);
                for (int i = 0; i < 4; i++)
                    if (kinds[i] == -1) d = Mathf.Max(d, r - Vector2.Distance(new Vector2(x, y), centres[i]));
                Color c = fill;
                c.a *= Cov(d);
                return c;
            });
        }

        /// <summary>
        /// A white square tile with each corner rounded or square, so cells of one polyomino fuse into a
        /// single block whose only rounded corners are the outer convex ones. Tint with Image.color.
        /// </summary>
        public static Sprite CornerBox(bool topLeft, bool topRight, bool bottomRight, bool bottomLeft)
        {
            const float size = 48f, radius = 13f;
            string key = "cb|" + (topLeft ? 1 : 0) + (topRight ? 1 : 0) + (bottomRight ? 1 : 0) + (bottomLeft ? 1 : 0);
            return Bake(key, size, size, (x, y) =>
            {
                bool right = x > size / 2f, bottom = y > size / 2f;
                bool round = bottom ? (right ? bottomRight : bottomLeft) : (right ? topRight : topLeft);
                float d;
                if (round)
                {
                    d = BoxSdf(x, y, size, size, radius);
                }
                else
                {
                    // Square corner: plain box distance
                    d = Mathf.Max(Mathf.Abs(x - size / 2f) - size / 2f, Mathf.Abs(y - size / 2f) - size / 2f);
                }
                return new Color(1f, 1f, 1f, Cov(d));
            });
        }

        /// <summary>
        /// A shaded piece tile in the Block Pals style: only outer corners rounded, a bright top bevel,
        /// a dark bottom bevel, a soft gloss on the piece's top-left cell and hairline seams to fused
        /// neighbours. Greys only, so Image.color tints it. The flags say which neighbours exist.
        /// </summary>
        public static Sprite ShadedTile(bool up, bool down, bool left, bool right)
        {
            const float size = 48f, radius = 13f, top = 3.4f, bottom = 5.8f;
            string key = "st|" + (up ? 1 : 0) + (down ? 1 : 0) + (left ? 1 : 0) + (right ? 1 : 0);
            return Bake(key, size, size, (x, y) =>
            {
                bool isRight = x > size / 2f, isBottom = y > size / 2f;
                bool round = isBottom ? (isRight ? !down && !right : !down && !left)
                                      : (isRight ? !up && !right : !up && !left);
                float d = round
                    ? BoxSdf(x, y, size, size, radius)
                    : Mathf.Max(Mathf.Abs(x - (size / 2f)) - (size / 2f), Mathf.Abs(y - (size / 2f)) - (size / 2f));
                float cover = Cov(d);
                if (cover <= 0f) return Color.clear;

                float g = 0.93f;
                if (!up && !left)
                {
                    float dist = Mathf.Sqrt(((x - (0.3f * size)) * (x - (0.3f * size))) + ((y - (0.22f * size)) * (y - (0.22f * size))));
                    float k = 1f - (dist / (0.58f * size));
                    if (k > 0f) g = Mathf.Lerp(g, 1f, 0.7f * k);
                }
                if (!right && x > size - top) g = Mathf.Lerp(g, 0f, 0.14f);
                if (!left && x < top) g = Mathf.Lerp(g, 1f, 0.2f);
                if (!down && y > size - bottom) g = Mathf.Lerp(g, 0f, 0.26f);
                if (!up && y < top) g = Mathf.Lerp(g, 1f, 0.5f);
                if (up && y < 1f) g = Mathf.Lerp(g, 0f, 0.16f);
                if (left && x < 1f) g = Mathf.Lerp(g, 0f, 0.16f);
                return new Color(g, g, g, cover);
            });
        }

        private static Sprite Bake(string key, float w, float h, System.Func<float, float, Color> sample)
        {
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            int tw = Mathf.Max(1, Mathf.CeilToInt(w * Scale));
            int th = Mathf.Max(1, Mathf.CeilToInt(h * Scale));
            var pixels = new Color32[tw * th];
            float sx = w / tw, sy = h / th;
            for (int ty = 0; ty < th; ty++)
            {
                float y = h - (ty + 0.5f) * sy; // texture rows run bottom-up, design y runs top-down
                for (int tx = 0; tx < tw; tx++)
                    pixels[ty * tw + tx] = sample((tx + 0.5f) * sx, y);
            }

            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), Scale);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Cache[key] = sprite;
            return sprite;
        }

        private static string K(float v) => v.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);

        // Coverage of a pixel from a signed distance in design px (negative inside)
        private static float Cov(float sdf) => Mathf.Clamp01(0.5f - sdf * Scale);

        private static Color Over(Color top, Color under)
        {
            float a = top.a + under.a * (1f - top.a);
            if (a <= 0f) return Color.clear;
            Color c = (top * top.a + under * under.a * (1f - top.a)) / a;
            c.a = a;
            return c;
        }

        private static float BoxSdf(float x, float y, float w, float h, float radius)
        {
            float rad = Mathf.Min(radius, Mathf.Min(w, h) / 2f);
            float px = Mathf.Abs(x - w / 2f) - (w / 2f - rad);
            float py = Mathf.Abs(y - h / 2f) - (h / 2f - rad);
            float outside = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
            return outside + Mathf.Min(Mathf.Max(px, py), 0f) - rad;
        }

        // Approximate signed distance to an ellipse (exact on its axes, close elsewhere), in design px
        private static float EllipseSdf(float x, float y, float cx, float cy, float w, float h)
        {
            float rx = Mathf.Max(0.01f, w / 2f), ry = Mathf.Max(0.01f, h / 2f);
            float nx = (x - cx) / rx, ny = (y - cy) / ry;
            float d = Mathf.Sqrt(nx * nx + ny * ny);
            return (d - 1f) * Mathf.Min(rx, ry);
        }

        private static bool InPoly(Vector2[] poly, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > y) != (poly[j].y > y) &&
                    x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }
    }
}
