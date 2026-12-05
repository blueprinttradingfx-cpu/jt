using UnityEngine;

namespace JT.Runtime.Presentation
{
    /// <summary>
    /// Shared finishing step for procedurally baked UI textures: bleeds colour into transparent
    /// pixels (so mip levels do not get dark or light fringes) and builds a mip chain with trilinear
    /// filtering, so art baked at 4x stays smooth when the screen shows it smaller (Editor Game view,
    /// low-res phones). Not verified in Unity: needs a look on device and in the Editor.
    /// </summary>
    internal static class BakedTexture
    {
        public static Texture2D Create(int w, int h, Color32[] pixels, TextureWrapMode wrap, string name = null)
        {
            Bleed(pixels, w, h, wrap == TextureWrapMode.Repeat);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = wrap,
                hideFlags = HideFlags.HideAndDontSave
            };
            if (name != null) tex.name = name;
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        // Fully transparent pixels take the colour of an opaque-ish neighbour, a few passes deep.
        private static void Bleed(Color32[] p, int w, int h, bool wrap)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                var src = (Color32[])p.Clone();
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int i = (y * w) + x;
                        if (src[i].a != 0) continue;
                        int best = -1;
                        for (int n = 0; n < 4 && best < 0; n++)
                        {
                            int nx = x + (n == 0 ? -1 : n == 1 ? 1 : 0);
                            int ny = y + (n == 2 ? -1 : n == 3 ? 1 : 0);
                            if (wrap) { nx = (nx + w) % w; ny = (ny + h) % h; }
                            else if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                            int j = (ny * w) + nx;
                            if (src[j].a != 0 || pass > 0 && (src[j].r | src[j].g | src[j].b) != 0) best = j;
                        }
                        if (best >= 0) p[i] = new Color32(src[best].r, src[best].g, src[best].b, 0);
                    }
                }
            }
        }
    }
}
