using JT.Runtime.Presentation;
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

        /// <summary>
        /// Returns the explicit transparent hit-area rect when one is installed,
        /// otherwise the visible button rect used by the legacy audit.
        /// </summary>
        public static RectTransform GetEffectiveHitTarget(Button button, RectTransform fallback = null)
        {
            if (button == null) return fallback;
            Transform hitArea = button.transform.Find("AccessibilityHitArea");
            Image graphic = hitArea != null ? hitArea.GetComponent<Image>() : null;
            RectTransform rect = hitArea as RectTransform;
            return graphic != null && graphic.raycastTarget && rect != null ? rect : fallback;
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

        public static bool WouldOverflowVertically(float preferredHeight, float availableHeight)
        {
            return preferredHeight > availableHeight + 1f;
        }

        public static bool WouldOverflowHorizontally(float preferredWidth, float availableWidth)
        {
            return preferredWidth > availableWidth + 1f;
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
                if (button == null) continue;

                RectTransform rect = button.transform as RectTransform;
                RectTransform hitTarget = GetEffectiveHitTarget(button, rect);
                if (!HasMinimumTouchTarget(hitTarget))
                {
                    Vector2 size = hitTarget != null
                        ? new Vector2(hitTarget.rect.width * Mathf.Abs(hitTarget.lossyScale.x),
                            hitTarget.rect.height * Mathf.Abs(hitTarget.lossyScale.y))
                        : Vector2.zero;
                    Debug.LogWarning(
                        $"[UI Accessibility] Button '{GetPath(button.transform)}' is below the " +
                        $"{MinimumTouchTarget:0} x {MinimumTouchTarget:0} reference-unit touch target ({size.x:0.00} x {size.y:0.00}).",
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
                if (label == null || (!label.enabled && label.GetComponent<TmpMirror>() == null) ||
                    string.IsNullOrEmpty(label.text))
                    continue;

                RectTransform labelRect = label.rectTransform;
                if (label.font != null && labelRect != null &&
                    labelRect.rect.width > 0f && labelRect.rect.height > 0f)
                {
                    Vector2 extents = labelRect.rect.size;
                    TextGenerationSettings settings = label.GetGenerationSettings(extents);
                    if (label.verticalOverflow == VerticalWrapMode.Truncate)
                    {
                        float pixelsPerUnit = Mathf.Max(0.0001f, label.pixelsPerUnit);
                        float preferredHeight = label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text, settings) / pixelsPerUnit;
                        if (WouldOverflowVertically(preferredHeight, extents.y))
                        {
                            Debug.LogWarning(
                                $"[UI Accessibility] Text '{GetPath(label.transform)}' may be vertically truncated " +
                                $"(preferred {preferredHeight:0.#}, available {extents.y:0.#}).",
                                label);
                            issues++;
                        }
                    }

                    if (label.horizontalOverflow == HorizontalWrapMode.Overflow)
                    {
                        TextGenerationSettings widthSettings = label.GetGenerationSettings(new Vector2(10000f, extents.y));
                        float pixelsPerUnit = Mathf.Max(0.0001f, label.pixelsPerUnit);
                        float preferredWidth = label.cachedTextGeneratorForLayout.GetPreferredWidth(label.text, widthSettings) / pixelsPerUnit;
                        if (WouldOverflowHorizontally(preferredWidth, extents.x))
                        {
                            Debug.LogWarning(
                                $"[UI Accessibility] Text '{GetPath(label.transform)}' may extend beyond its container " +
                                $"(preferred {preferredWidth:0.#}, available {extents.x:0.#}).",
                                label);
                            issues++;
                        }
                    }
                }

                // Contrast estimation is meaningful only for currently visible labels.
                // Inactive screens are still audited for touch targets and layout overflow,
                // but their contrast belongs to a screen that is not presently rendered.
                if (!label.gameObject.activeInHierarchy) continue;

                Image background = FindOpaqueBackground(label.transform);
                if (background == null || label.color.a < 0.999f) continue;

                bool largeText = label.fontSize >= 24 ||
                    (label.fontSize >= 18 && label.fontStyle == FontStyle.Bold);
                float ratio = ContrastRatio(label.color, background.color);
                float minimum = largeText ? LargeTextContrastMinimum : NormalTextContrastMinimum;
                if (ratio + 0.001f >= minimum) continue;

                Debug.LogWarning(
                    $"[UI Accessibility] Text '{GetPath(label.transform)}' has estimated contrast " +
                    $"{ratio:0.00}:1 against ancestor Image '{GetPath(background.transform)}'; " +
                    $"foreground RGBA {FormatColor(label.color)}, background RGBA {FormatColor(background.color)}, " +
                    $"target {minimum:0.0}:1. This compares Image.color values only; verify rendered pixels visually.",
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
                // A sprite's texture can provide the actual background pixels. Image.color
                // is only a tint and cannot be used as the background luminance in that case.
                if (image != null && image.enabled && image.sprite == null && image.color.a >= 0.999f)
                    return image;
            }

            return null;
        }

        private static string FormatColor(Color color)
        {
            return $"({color.r:0.###}, {color.g:0.###}, {color.b:0.###}, {color.a:0.###})";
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
