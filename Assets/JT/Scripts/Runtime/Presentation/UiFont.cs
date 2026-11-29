using UnityEngine;

namespace JT.Runtime.Presentation
{
    /// <summary>
    /// The built-in font for legacy uGUI Text. Unity 2022.2 and later renamed the built-in
    /// Arial.ttf to LegacyRuntime.ttf; asking for the old name logs an error and returns no font,
    /// so text would not draw. LegacyRuntime.ttf is used (Unity 6000.5 target); if it is missing
    /// the OS Arial font is used instead.
    /// </summary>
    public static class UiFont
    {
        private static Font _font;

        public static Font Get()
        {
            if (_font != null) return _font;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 16);
            return _font;
        }
    }
}
