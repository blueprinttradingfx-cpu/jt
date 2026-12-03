using UnityEngine;

namespace JT.Runtime.Presentation
{
    /// <summary>One cat's fur colours. Body tints the fused piece tiles; the rest are accents.</summary>
    public readonly struct CatFur
    {
        public readonly Color Body;
        public readonly Color Shade;
        public readonly Color InnerEar;
        public readonly bool Stripes;
        public readonly bool Patches;

        public CatFur(Color body, Color shade, Color innerEar, bool stripes, bool patches)
        {
            Body = body;
            Shade = shade;
            InnerEar = innerEar;
            Stripes = stripes;
            Patches = patches;
        }
    }

    /// <summary>Colours for the cozy cat look: warm wood, pink rug, cream cushions and six cat coats.</summary>
    public static class CozyPalette
    {
        public static readonly Color WoodLight = Hex("F4B870");
        public static readonly Color WoodDark = Hex("D99A52");
        public static readonly Color Brown = Hex("98592C");
        public static readonly Color BrownDark = Hex("6A3A18");
        public static readonly Color BrownDeep = Hex("4A2412");
        public static readonly Color Cream = Hex("FFF3DE");
        public static readonly Color CreamPanel = Hex("FFF6E6");
        public static readonly Color RugPink = Hex("F58FB0");
        public static readonly Color RugLight = Hex("FFC2D6");
        public static readonly Color Ink = Hex("3A1F12");
        public static readonly Color Gold = Hex("FFD43B");
        public static readonly Color Orange = Hex("FF8A3D");
        public static readonly Color Pink = Hex("F7A1B7");
        public static readonly Color TrackWood = Hex("D9A66A");

        // Order matches the Level 11 mockup tray: orange, brown, gray, black, then calico and cream.
        private static readonly CatFur[] Coats =
        {
            new CatFur(Hex("F29A3E"), Hex("C9701E"), Hex("FFB6C6"), true, false),
            new CatFur(Hex("A8693A"), Hex("7A4524"), Hex("F2A9A0"), true, false),
            new CatFur(Hex("A9B0BE"), Hex("7C8496"), Hex("F5B3C4"), true, false),
            new CatFur(Hex("3C3A4A"), Hex("25232F"), Hex("C98AA0"), false, false),
            new CatFur(Hex("F6EBDD"), Hex("E0A867"), Hex("FFB6C6"), false, true),
            new CatFur(Hex("FFF0D6"), Hex("E8D2AA"), Hex("FFB6C6"), false, false)
        };

        public static int CoatCount => Coats.Length;

        public static CatFur Fur(int index)
        {
            int count = Coats.Length;
            return Coats[((index % count) + count) % count];
        }

        public static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }
    }
}
