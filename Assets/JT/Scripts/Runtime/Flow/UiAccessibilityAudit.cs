using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Development-time diagnostics for common uGUI accessibility issues.
    /// Reports findings only; it never changes approved layout, colours, or navigation.
    /// Touch sizes are measured in the project's 390 x 844 reference-canvas units.
    /// </summary>
    public static class UiAccessibilityAudit
    {
        public const float MinimumTouchTarget = 44f;
        public const float NormalTextContrastMinimum = 4.5f;
        public const float LargeTextContrastMinimum = 3f;

        public static bool HasMinimumTouchTarget(RectTransform rect, float minimum = MinimumTouchTarget)
        {
            if (rect == null) return false;
            float width = rect.rect.width * Mathf.Abs(rect.lossyScale.x);
            float height = rect.rect.height * Mathf.Abs(rect.lossyScale.y);
            return width >= minimum && height >= minimum;
        }

        public static float ContrastRatio(Color foreground, Color background)
        {
            float a = RelativeLuminance(foreground);
            float b = RelativeLuminance(background);
            float lighter = Mathf.Max(a, b);
            float darker = Mathf.Min(a, b);
            return (lighter + 0.05f) / (darker + 0.05f);
        }

        public static bool MeetsTextContrast(Color foreground, Color background, bool largeText)
        {
            float minimum = largeText ? LargeTextContrastMinimum : NormalTextContrastMinimum;
            return ContrastRatio(foreground, background) >= minimum;
        }

        /// <summary>Logs issues for the supplied UI hierarchy and returns their count.</summary>
        public static int LogReport(Transform root)
        {
            if (root == null) return 0;

            int issues = 0;
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null || !button.gameObject.activeInHierarchy) continue;

                RectTransform rect = button.transform as RectTransform;
                if (!HasMinimumTouchTarget(rect))
                {
                    Vector2 size = rect != null
                        ? new Vector2(rect.rect.width * Mathf.Abs(rect.lossyScale.x),
                            rect.rect.height * Mathf.Abs(rect.lossyScale.y))
                        : Vector2.zero;
                    Debug.LogWarning(
                        $"[UI Accessibility] Button '{GetPath(button.transform)}' is below the " +
                        $"{MinimumTouchTarget:0} x {MinimumTouchTarget:0} reference-unit touch target ({size.x:0.#} x {size.y:0.#}).",
                        button);
                    issues++;
                }

                if (button.targetGraphic == null)
                {
                    Debug.LogWarning(
                        $"[UI Accessibility] Button '{GetPath(button.transform)}' has no target Graphic.",
                        button);
                    issues++;
                }

                if (button.interactable && button.navigation.mode == Navigation.Mode.None)
                {
                    Debug.LogWarning(
                        $"[UI Accessibility] Interactive button '{GetPath(button.transform)}' is excluded from keyboard/gamepad navigation.",
                        button);
                    issues++;
                }
            }

            Text[] labels = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < labels.Length; i++)
            {
                Text label = labels[i];
                if (label == null || !label.gameObject.activeInHierarchy || !label.enabled ||
                    string.IsNullOrEmpty(label.text))
                    continue;

                Image background = FindOpaqueBackground(label.transform);
                if (background == null || label.color.a < 0.999f) continue;

                bool largeText = label.fontSize >= 24 ||
                    (label.fontSize >= 18 && label.fontStyle == FontStyle.Bold);
                float ratio = ContrastRatio(label.color, background.color);
                float minimum = largeText ? LargeTextContrastMinimum : NormalTextContrastMinimum;
                if (ratio + 0.001f >= minimum) continue;

                Debug.LogWarning(
                    $"[UI Accessibility] Text '{GetPath(label.transform)}' has estimated contrast " +
                    $"{ratio:0.00}:1 against nearest opaque Image; target is {minimum:0.0}:1. " +
                    "Verify the actual composited background visually.",
                    label);
                issues++;
            }

            Debug.Log($"[UI Accessibility] Audit complete: {buttons.Length} buttons, {labels.Length} text labels, {issues} findings.", root);
            return issues;
        }

        private static Image FindOpaqueBackground(Transform current)
        {
            for (Transform parent = current != null ? current.parent : null;
                 parent != null; parent = parent.parent)
            {
                Image image = parent.GetComponent<Image>();
                if (image != null && image.enabled && image.color.a >= 0.999f)
                    return image;
            }

            return null;
        }

        private static float RelativeLuminance(Color color)
        {
            float red = Linearize(color.r);
            float green = Linearize(color.g);
            float blue = Linearize(color.b);
            return 0.2126f * red + 0.7152f * green + 0.0722f * blue;
        }

        private static float Linearize(float value)
        {
            value = Mathf.Clamp01(value);
            return value <= 0.04045f
                ? value / 12.92f
                : Mathf.Pow((value + 0.055f) / 1.055f, 2.4f);
        }

        private static string GetPath(Transform current)
        {
            if (current == null) return "(missing)";
            string path = current.name;
            while (current.parent != null)
            {
                current = current.parent;
                path = current.name + "/" + path;
            }
            return path;
        }
    }
}
