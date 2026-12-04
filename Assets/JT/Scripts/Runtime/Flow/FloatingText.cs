using JT.Runtime.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// A short-lived label that rises and fades next to a HUD element (for example a gold "-50" beside the
    /// coin counter). Uses unscaled time so it still plays while the game is paused.
    /// </summary>
    public sealed class FloatingText : MonoBehaviour
    {
        private const float Life = 1.1f;
        private const float Rise = 30f;

        private RectTransform _rect;
        private Text _text;
        private Vector2 _start;
        private float _age;

        public static FloatingText Spawn(RectTransform near, string message, Color color, int fontSize = 18,
            Vector2 offset = default)
        {
            if (near == null || near.parent == null) return null;
            var go = new GameObject("FloatingText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(near.parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = near.anchorMin;
            rect.anchorMax = near.anchorMax;
            rect.pivot = near.pivot;
            rect.sizeDelta = new Vector2(80f, 26f);
            rect.anchoredPosition = near.anchoredPosition + offset;
            var text = go.GetComponent<Text>();
            UiFont.Apply(text, null, FontStyle.Bold);
            text.text = message;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.29f, 0.16f, 0.1f, 0.9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            rect.SetAsLastSibling();

            var view = go.AddComponent<FloatingText>();
            view._rect = rect;
            view._text = text;
            view._start = rect.anchoredPosition;
            return view;
        }

        private void Update()
        {
            _age += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_age / Life);
            float rise = UiMotionPreferences.ReduceMotion ? 0f : Rise * (1f - Mathf.Pow(1f - t, 2f));
            _rect.anchoredPosition = _start + new Vector2(0f, rise);
            Color c = _text.color;
            c.a = t < 0.55f ? 1f : 1f - ((t - 0.55f) / 0.45f);
            _text.color = c;
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
