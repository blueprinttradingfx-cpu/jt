using System;
using System.Collections.Generic;
using UnityEngine;

namespace JT.Runtime.Presentation
{
    /// <summary>
    /// Crisp vector icons for the Home buttons (trophy, shopping bag, gear), drawn on the design's
    /// 34-unit grid from polygons, round-capped strokes and circles, anti-aliased and baked at 6
    /// texels per unit. White (or the given colour) so they sit on coloured buttons. Original art.
    /// Not verified in Unity: needs a look on device.
    /// </summary>
    public static class CozyIcons
    {
        private const float Grid = 34f;
        private const int Texels = 6;
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        private delegate float Sdf(float x, float y);

        public static Sprite Trophy(Color color) => Get("trophy", color, Color.clear, BuildTrophy);
        public static Sprite Bag(Color color, Color heart) => Get("bag", color, heart, BuildBag);
        public static Sprite Gear(Color color, Color hole) => Get("gear", color, hole, BuildGear);
        public static Sprite Speaker(Color color) => Get("speaker", color, Color.clear, BuildSpeaker);
        public static Sprite SpeakerWaves(Color color) => Get("speakerwaves", color, Color.clear, BuildSpeakerWaves);

        public static Sprite Bulb(Color color, Color base_) => Get("bulb", color, base_, BuildBulb);
        public static Sprite Undo(Color color) => Get("undo", color, Color.clear, BuildUndo);

        private static Sprite Get(string name, Color color, Color accent,
            Func<List<Sdf>, List<Sdf>> build)
        {
            string key = name + "|" + ColorUtility.ToHtmlStringRGBA(color) + "|" + ColorUtility.ToHtmlStringRGBA(accent);
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            var main = new List<Sdf>();
            List<Sdf> over = build(main);
            int size = (int)Grid * Texels;
            var pixels = new Color32[size * size];
            for (int py = 0; py < size; py++)
            {
                for (int px = 0; px < size; px++)
                {
                    float x = (px + 0.5f) / Texels;
                    float y = Grid - ((py + 0.5f) / Texels); // y down in the grid, texture y up
                    float d = float.MaxValue;
                    for (int i = 0; i < main.Count; i++) d = Mathf.Min(d, main[i](x, y));
                    float cover = Mathf.Clamp01(0.5f - (d * Texels));
                    Color c = color;
                    if (over != null && accent.a > 0f)
                    {
                        float od = float.MaxValue;
                        for (int i = 0; i < over.Count; i++) od = Mathf.Min(od, over[i](x, y));
                        c = Color.Lerp(color, accent, Mathf.Clamp01(0.5f - (od * Texels)));
                    }
                    c.a = color.a * cover;
                    pixels[(py * size) + px] = c;
                }
            }

            Texture2D texture = BakedTexture.Create(size, size, pixels, TextureWrapMode.Clamp);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), Texels);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Cache[key] = sprite;
            return sprite;
        }

        private static List<Sdf> BuildTrophy(List<Sdf> main)
        {
            // Cup: flat top, round bottom
            var cup = new List<Vector2> { new Vector2(10f, 5f), new Vector2(24f, 5f) };
            Arc(cup, 17f, 13f, 7f, 0f, 180f, true);
            main.Add(Polygon(cup));
            // Handles
            var left = new List<Vector2> { new Vector2(10f, 7f), new Vector2(6.5f, 7f), new Vector2(6.5f, 9.5f) };
            Arc(left, 11f, 9.5f, 4.5f, 180f, 90f, true);
            main.Add(Stroke(left, 2.4f));
            var right = new List<Vector2> { new Vector2(24f, 7f), new Vector2(27.5f, 7f), new Vector2(27.5f, 9.5f) };
            Arc(right, 23f, 9.5f, 4.5f, 0f, 90f, true);
            main.Add(Stroke(right, 2.4f));
            // Stem and base
            main.Add(Stroke(new List<Vector2> { new Vector2(17f, 19f), new Vector2(17f, 25f) }, 3f));
            main.Add(RoundRect(10.5f, 25f, 13f, 4.5f, 2f));
            return null;
        }

        private static List<Sdf> BuildBag(List<Sdf> main)
        {
            var body = new List<Vector2>
            {
                new Vector2(7f, 12f), new Vector2(27f, 12f), new Vector2(25.4f, 28.5f), new Vector2(8.6f, 28.5f)
            };
            main.Add(Inflate(Polygon(body), 1f));
            var handle = new List<Vector2> { new Vector2(12f, 12f), new Vector2(12f, 10f) };
            Arc(handle, 17f, 10f, 5f, 180f, 0f, false);
            handle.Add(new Vector2(22f, 12f));
            main.Add(Stroke(handle, 2.6f));

            var heart = new List<Vector2>();
            for (int i = 0; i < 48; i++)
            {
                float t = (i / 48f) * Mathf.PI * 2f;
                float hx = 16f * Mathf.Pow(Mathf.Sin(t), 3f);
                float hy = (13f * Mathf.Cos(t)) - (5f * Mathf.Cos(2f * t)) - (2f * Mathf.Cos(3f * t)) - Mathf.Cos(4f * t);
                heart.Add(new Vector2(17f + (hx * 0.27f), 21.6f - (hy * 0.27f)));
            }
            return new List<Sdf> { Polygon(heart) };
        }

        private static List<Sdf> BuildSpeaker(List<Sdf> main)
        {
            var cone = new List<Vector2>
            {
                new Vector2(7f, 13.5f), new Vector2(12f, 13.5f), new Vector2(19f, 8f),
                new Vector2(19f, 26f), new Vector2(12f, 20.5f), new Vector2(7f, 20.5f)
            };
            main.Add(Inflate(Polygon(cone), 1.2f));
            return null;
        }

        private static List<Sdf> BuildSpeakerWaves(List<Sdf> main)
        {
            var inner = new List<Vector2> { new Vector2(22.9f, 12.1f) };
            Arc(inner, 19f, 17f, 6.4f, -50f, 50f, false);
            main.Add(Stroke(inner, 2.6f));
            var outer = new List<Vector2> { new Vector2(25.5f, 9f) };
            Arc(outer, 19f, 17f, 11f, -50f, 50f, false);
            main.Add(Stroke(outer, 2.6f));
            return null;
        }

        private static List<Sdf> BuildBulb(List<Sdf> main)
        {
            // Glass globe and tapered neck in the main colour; the screw base in the accent colour.
            main.Add((x, y) => Mathf.Sqrt(((x - 17f) * (x - 17f)) + ((y - 13f) * (y - 13f))) - 9f);
            var neck = new List<Vector2>
            {
                new Vector2(11.5f, 17f), new Vector2(22.5f, 17f), new Vector2(20.5f, 24f), new Vector2(13.5f, 24f)
            };
            main.Add(Polygon(neck));
            var over = new List<Sdf>
            {
                RoundRect(12.5f, 24.5f, 9f, 3f, 1.5f),
                RoundRect(14f, 28.5f, 6f, 2.6f, 1.3f)
            };
            return over;
        }

        private static List<Sdf> BuildUndo(List<Sdf> main)
        {
            const float cx = 17f, cy = 18.5f, r = 8f;
            const float a0 = 215f;
            var arc = new List<Vector2> { new Vector2(cx + (Mathf.Cos(a0 * Mathf.Deg2Rad) * r), cy + (Mathf.Sin(a0 * Mathf.Deg2Rad) * r)) };
            Arc(arc, cx, cy, r, a0, 505f, false);
            main.Add(Stroke(arc, 3.4f));
            float a = a0 * Mathf.Deg2Rad;
            Vector2 p = new Vector2(cx + (Mathf.Cos(a) * r), cy + (Mathf.Sin(a) * r));
            Vector2 dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)); // heading of decreasing angle
            Vector2 perp = new Vector2(-dir.y, dir.x);
            var head = new List<Vector2>
            {
                p + (dir * 5.2f), p + (perp * 5f) - (dir * 1.2f), p - (perp * 5f) - (dir * 1.2f)
            };
            main.Add(Inflate(Polygon(head), 0.5f));
            return null;
        }

        private static List<Sdf> BuildGear(List<Sdf> main)
        {
            main.Add((x, y) => Mathf.Sqrt(((x - 17f) * (x - 17f)) + ((y - 17f) * (y - 17f))) - 9f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
                Vector2 from = new Vector2(17f, 17f) + (dir * 8f);
                Vector2 to = new Vector2(17f, 17f) + (dir * 14f - dir * 1.3f);
                main.Add(Stroke(new List<Vector2> { from, to }, 5.2f));
            }
            return new List<Sdf> { (x, y) => Mathf.Sqrt(((x - 17f) * (x - 17f)) + ((y - 17f) * (y - 17f))) - 3.8f };
        }

        // Points along an arc in grid space (y down). Angles in degrees, 0 = +x, 90 = down.
        private static void Arc(List<Vector2> pts, float cx, float cy, float r, float from, float to, bool _)
        {
            const int steps = 20;
            for (int i = 1; i <= steps; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad;
                pts.Add(new Vector2(cx + (Mathf.Cos(a) * r), cy + (Mathf.Sin(a) * r)));
            }
        }

        private static Sdf Inflate(Sdf shape, float by) => (x, y) => shape(x, y) - by;

        private static Sdf RoundRect(float x0, float y0, float w, float h, float r) => (x, y) =>
        {
            float px = Mathf.Abs(x - (x0 + (w * 0.5f))) - ((w * 0.5f) - r);
            float py = Mathf.Abs(y - (y0 + (h * 0.5f))) - ((h * 0.5f) - r);
            float ox = Mathf.Max(px, 0f), oy = Mathf.Max(py, 0f);
            return Mathf.Min(Mathf.Max(px, py), 0f) + Mathf.Sqrt((ox * ox) + (oy * oy)) - r;
        };

        private static Sdf Stroke(List<Vector2> pts, float width)
        {
            float half = width * 0.5f;
            return (x, y) =>
            {
                float best = float.MaxValue;
                for (int i = 0; i < pts.Count - 1; i++) best = Mathf.Min(best, Segment(x, y, pts[i], pts[i + 1]));
                return best - half;
            };
        }

        private static Sdf Polygon(List<Vector2> pts) => (x, y) =>
        {
            float best = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = pts.Count - 1; i < pts.Count; j = i++)
            {
                best = Mathf.Min(best, Segment(x, y, pts[j], pts[i]));
                if (((pts[i].y > y) != (pts[j].y > y)) &&
                    (x < ((pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y)) + pts[i].x))
                    inside = !inside;
            }
            return inside ? -best : best;
        };

        private static float Segment(float x, float y, Vector2 a, Vector2 b)
        {
            Vector2 ap = new Vector2(x - a.x, y - a.y), ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return (ap - (ab * t)).magnitude;
        }
    }
}
