using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Presentation
{
    /// <summary>
    /// Resolves the licensed Fredoka static faces for legacy uGUI Text.
    /// Runtime assets live under Resources so generated layouts can load them
    /// without scene or prefab references. Explicit inspector overrides win.
    /// </summary>
    public static class UiFont
    {
        private const string MediumPath = "Fonts/Fredoka/Fredoka-Medium";
        private const string SemiBoldPath = "Fonts/Fredoka/Fredoka-SemiBold";
        private const string BoldPath = "Fonts/Fredoka/Fredoka-Bold";
        private static Font _medium, _semiBold, _bold, _fallback;

        public static Font Get() { return Get(FontStyle.Normal); }

        public static Font Get(FontStyle style)
        {
            Font face = IsBold(style) ? GetBold() : GetMedium();
            return face != null ? face : GetFallback();
        }

        public static Font GetSemibold()
        {
            if (_semiBold == null) _semiBold = Resources.Load<Font>(SemiBoldPath);
            return _semiBold != null ? _semiBold : GetMediumOrFallback();
        }

        public static void Apply(Text text, Font overrideFont, FontStyle style)
        {
            if (text == null) return;
            TmpMirror.Attach(text);
            if (overrideFont != null)
            {
                text.font = overrideFont;
                text.fontStyle = style;
                return;
            }

            Font face = Get(style);
            text.font = face;
            if (face == GetFallback())
            {
                text.fontStyle = style;
                return;
            }

            // Weight is carried by the selected TTF; retain only italic styling.
            text.fontStyle = style == FontStyle.Italic || style == FontStyle.BoldAndItalic
                ? FontStyle.Italic : FontStyle.Normal;
        }

        private static bool IsBold(FontStyle style)
        {
            return style == FontStyle.Bold || style == FontStyle.BoldAndItalic;
        }
        private static Font GetMedium()
        {
            if (_medium == null) _medium = Resources.Load<Font>(MediumPath);
            return _medium;
        }
        private static Font GetBold()
        {
            if (_bold == null) _bold = Resources.Load<Font>(BoldPath);
            return _bold;
        }
        private static Font GetMediumOrFallback()
        {
            Font medium = GetMedium();
            return medium != null ? medium : GetFallback();
        }
        private static Font GetFallback()
        {
            if (_fallback != null) return _fallback;
            _fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_fallback == null) _fallback = Font.CreateDynamicFontFromOSFont("Arial", 16);
            return _fallback;
        }
    }
}
