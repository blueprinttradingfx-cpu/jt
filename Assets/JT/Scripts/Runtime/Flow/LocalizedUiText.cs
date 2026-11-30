using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Flow
{
    /// <summary>Keeps one uGUI Text synchronized with the active UI string catalog.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Text))]
    public sealed class LocalizedUiText : MonoBehaviour
    {
        [SerializeField, TextArea] private string sourceText;
        private Text _text;

        private void Awake()
        {
            _text = GetComponent<Text>();
            Refresh();
        }

        private void OnEnable()
        {
            UiTextCatalog.LanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            UiTextCatalog.LanguageChanged -= Refresh;
        }

        public void SetSourceText(string value)
        {
            sourceText = value ?? string.Empty;
            if (_text == null) _text = GetComponent<Text>();
            Refresh();
        }

        public void Refresh()
        {
            if (_text == null) _text = GetComponent<Text>();
            if (_text != null) _text.text = UiTextCatalog.Resolve(sourceText);
        }

        public static void Bind(Text text, string source)
        {
            if (text == null) return;
            LocalizedUiText localized = text.GetComponent<LocalizedUiText>();
            if (localized == null) localized = text.gameObject.AddComponent<LocalizedUiText>();
            localized.SetSourceText(source);
        }
    }
}
