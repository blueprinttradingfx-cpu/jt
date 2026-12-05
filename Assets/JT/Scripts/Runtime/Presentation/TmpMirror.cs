using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Presentation
{
    /// <summary>
    /// Draws a legacy uGUI Text with TextMeshPro instead, so labels are signed-distance-field crisp at
    /// any canvas scale (Block Pals does the same with Fredoka). The legacy Text stays on the object as
    /// the data holder: every layout, test and LocalizedUiText keeps reading and writing .text, .color,
    /// .fontSize and so on, and this component mirrors them into TMP child objects each frame.
    /// Outline and Shadow effects on the same object become offset TMP copies (no shader keywords, so
    /// they survive build stripping). Play mode only. Attached by UiFont.Apply.
    /// Not verified in Unity: needs a look on device (text size and baseline can differ slightly).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TmpMirror : MonoBehaviour
    {
        private static readonly Dictionary<string, TMP_FontAsset> FontAssets = new Dictionary<string, TMP_FontAsset>();

        private Text _src;
        private TextMeshProUGUI _main;
        private readonly List<TextMeshProUGUI> _fx = new List<TextMeshProUGUI>();
        private readonly List<Vector2> _fxOffsets = new List<Vector2>();
        private readonly List<Color> _fxColors = new List<Color>();
        private bool _effectsBuilt;

        private string _text;
        private Color _color;
        private int _size = -1;
        private TextAnchor _anchor = (TextAnchor)(-1);
        private Font _font;
        private FontStyle _style = (FontStyle)(-1);
        private bool _rich;
        private HorizontalWrapMode _hMode = (HorizontalWrapMode)(-1);
        private bool _bestFit;
        private float _lineSpacing = -1f;

        public static void Attach(Text text)
        {
            if (text == null || !Application.isPlaying) return;
            if (text.GetComponent<TmpMirror>() == null) text.gameObject.AddComponent<TmpMirror>();
        }

        private void Awake()
        {
            _src = GetComponent<Text>();
            if (_src == null || !Application.isPlaying) { enabled = false; return; }
            _main = NewTmp("TmpText", -1);
            _src.enabled = false; // hidden; kept as the data holder
        }

        private void LateUpdate()
        {
            if (_src == null || _main == null) return;
            if (!_effectsBuilt) BuildEffects();

            bool dirty = !string.Equals(_text, _src.text) || _color != _src.color || _size != _src.fontSize ||
                         _anchor != _src.alignment || _font != _src.font || _style != _src.fontStyle ||
                         _rich != _src.supportRichText || _hMode != _src.horizontalOverflow ||
                         _bestFit != _src.resizeTextForBestFit || !Mathf.Approximately(_lineSpacing, _src.lineSpacing);
            if (!dirty) return;

            _text = _src.text; _color = _src.color; _size = _src.fontSize; _anchor = _src.alignment;
            _font = _src.font; _style = _src.fontStyle; _rich = _src.supportRichText;
            _hMode = _src.horizontalOverflow; _bestFit = _src.resizeTextForBestFit; _lineSpacing = _src.lineSpacing;

            Apply(_main, _color);
            for (int i = 0; i < _fx.Count; i++)
            {
                Color c = _fxColors[i];
                c.a *= _color.a;
                Apply(_fx[i], c);
            }
        }

        private void BuildEffects()
        {
            _effectsBuilt = true;
            Shadow[] effects = GetComponents<Shadow>();
            int order = 0;
            for (int i = 0; i < effects.Length; i++)
            {
                Shadow effect = effects[i];
                if (effect == null) continue;
                Vector2 d = effect.effectDistance;
                bool outline = effect is Outline;
                int copies = outline ? 4 : 1;
                for (int k = 0; k < copies; k++)
                {
                    Vector2 o = !outline ? d
                        : new Vector2((k & 1) == 0 ? d.x : -d.x, (k & 2) == 0 ? d.y : -d.y);
                    TextMeshProUGUI t = NewTmp("TmpFx" + order, order);
                    order++;
                    _fx.Add(t);
                    _fxOffsets.Add(o);
                    _fxColors.Add(effect.effectColor);
                    t.rectTransform.anchoredPosition = o;
                }
            }
            _main.rectTransform.SetSiblingIndex(order); // effect copies draw behind the main text
            _text = null; // force a refresh
        }

        private TextMeshProUGUI NewTmp(string objectName, int siblingIndex)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            if (siblingIndex >= 0) rect.SetSiblingIndex(siblingIndex);
            TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
            t.raycastTarget = false;
            t.overflowMode = TextOverflowModes.Overflow;
            t.margin = Vector4.zero;
            return t;
        }

        private void Apply(TextMeshProUGUI t, Color color)
        {
            TMP_FontAsset asset = AssetFor(_font);
            if (asset != null) t.font = asset;
            t.text = _text;
            t.color = color;
            t.fontSize = _size;
            t.richText = _rich;
            t.lineSpacing = (_lineSpacing - 1f) * 100f;
            t.alignment = Map(_anchor);
            t.textWrappingMode = _hMode == HorizontalWrapMode.Wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.fontStyle = (_style == FontStyle.Italic || _style == FontStyle.BoldAndItalic ? FontStyles.Italic : FontStyles.Normal) |
                          (_style == FontStyle.Bold || _style == FontStyle.BoldAndItalic ? FontStyles.Bold : FontStyles.Normal);
            t.enableAutoSizing = _bestFit;
            if (_bestFit)
            {
                t.fontSizeMin = _src.resizeTextMinSize;
                t.fontSizeMax = _src.resizeTextMaxSize;
            }
        }

        // Fredoka ships as plain TTFs in Resources, so the SDF font assets are made at runtime
        // (dynamic atlas), with TMP's default font behind them for glyphs Fredoka lacks.
        private static TMP_FontAsset AssetFor(Font font)
        {
            if (font == null || font.name.StartsWith("LegacyRuntime") || font.name == "Arial")
                return TMP_Settings.defaultFontAsset;
            if (FontAssets.TryGetValue(font.name, out TMP_FontAsset cached) && cached != null) return cached;

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font);
            if (asset == null) return TMP_Settings.defaultFontAsset;
            asset.name = font.name + " (runtime SDF)";
            asset.isMultiAtlasTexturesEnabled = true;
            TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;
            if (fallback != null) asset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            FontAssets[font.name] = asset;
            return asset;
        }

        private static TextAlignmentOptions Map(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                case TextAnchor.LowerRight: return TextAlignmentOptions.BottomRight;
                default: return TextAlignmentOptions.Center;
            }
        }
    }
}
