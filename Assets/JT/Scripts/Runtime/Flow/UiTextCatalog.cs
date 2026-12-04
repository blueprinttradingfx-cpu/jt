using System;
using System.Collections.Generic;
using System.Globalization;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Small runtime string catalog for UI built in code. English remains the
    /// source/fallback copy; a locale dictionary can be supplied by a future
    /// localization asset without changing layout or gameplay code.
    /// </summary>
    public static class UiTextCatalog
    {
        private static IReadOnlyDictionary<string, string> _translations =
            new Dictionary<string, string>(StringComparer.Ordinal);

        public static event Action LanguageChanged;

        /// <summary>Returns a translated value or the original source text.</summary>
        public static string Resolve(string sourceText)
        {
            if (string.IsNullOrEmpty(sourceText))
                return sourceText;

            return _translations.TryGetValue(sourceText, out string translated) &&
                   !string.IsNullOrEmpty(translated)
                ? translated
                : sourceText;
        }

        /// <summary>Formats a localized template using the current culture.</summary>
        public static string Format(string sourceFormat, params object[] arguments)
        {
            string translatedFormat = Resolve(sourceFormat);
            if (arguments == null || arguments.Length == 0)
                return translatedFormat;

            try
            {
                return string.Format(CultureInfo.CurrentCulture, translatedFormat, arguments);
            }
            catch (FormatException)
            {
                // A malformed/incompatible translation must not break the UI.
                try
                {
                    return string.Format(CultureInfo.CurrentCulture, sourceFormat, arguments);
                }
                catch (FormatException)
                {
                    return sourceFormat;
                }
            }
        }

        /// <summary>
        /// Replaces the active locale dictionary. Keys are exact source-language
        /// strings so existing approved English copy remains the fallback.
        /// Pass null to restore source-language-only behavior.
        /// </summary>
        public static void SetTranslations(IDictionary<string, string> translations)
        {
            _translations = translations == null
                ? new Dictionary<string, string>(StringComparer.Ordinal)
                : new Dictionary<string, string>(translations, StringComparer.Ordinal);
            RaiseLanguageChanged();
        }

        private static void RaiseLanguageChanged()
        {
            Action listeners = LanguageChanged;
            if (listeners == null) return;
            foreach (Action listener in listeners.GetInvocationList())
            {
                try { listener(); }
                catch (Exception exception)
                {
                    // Localization observers must not prevent other screens from refreshing.
                    UnityEngine.Debug.LogException(exception);
                }
            }
        }
        /// <summary>Clears translations and listeners' locale-specific state.</summary>
        public static void Reset()
        {
            SetTranslations(null);
        }
    }
}
