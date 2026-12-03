using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Presentation
{
    /// <summary>
    /// Decorative floor props from the cozy design (a ball of yarn and a potted flower). They are
    /// drawn from procedural sprites, never take pointer input, and are positioned in design pixels
    /// with a top-left origin inside the given parent.
    /// </summary>
    public static class CozyProps
    {
        public static RectTransform Yarn(RectTransform parent, float x, float y, float size)
        {
            Color yarn = CozyPalette.Hex("7FCBD3"), dark = CozyPalette.Hex("4FA3AE");
            float k = size / 60f;
            RectTransform root = Rect("YarnBall", parent, x, y, size, size);
            Add(root, "Shadow", 3f * k, 54f * k, 56f * k, 8f * k,
                FaceSprites.Ellipse(56f * k, 8f * k, new Color(0.3f, 0.15f, 0.05f, 0.18f)));
            Add(root, "Body", 2f * k, 2f * k, 54f * k, 54f * k, FaceSprites.Ellipse(54f * k, 54f * k, yarn));
            Add(root, "Rim", 2f * k, 2f * k, 54f * k, 54f * k, FaceSprites.Ring(54f * k, 2.5f * k, dark));
            Rotated(root, "StrandA", 8f * k, 22f * k, 42f * k, 3f * k, -25f, dark);
            Rotated(root, "StrandB", 8f * k, 34f * k, 42f * k, 3f * k, -25f, dark);
            Rotated(root, "StrandC", 18f * k, 12f * k, 3f * k, 36f * k, 25f, dark);
            Add(root, "Tail", 44f * k, 46f * k, 14f * k, 3f * k, FaceSprites.Box(14f * k, 3f * k, 1.5f * k, dark));
            return root;
        }

        public static RectTransform Flower(RectTransform parent, float x, float y)
        {
            Color leaf = CozyPalette.Hex("5BBF6A"), leafDark = CozyPalette.Hex("3E9A4F");
            RectTransform root = Rect("PottedFlower", parent, x, y, 76f, 84f);
            const float cx = 38f, cy = 42f;
            for (int i = 0; i < 6; i++)
            {
                var go = new GameObject("Petal" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(root, false);
                var petal = (RectTransform)go.transform;
                petal.anchorMin = petal.anchorMax = new Vector2(0f, 1f);
                petal.pivot = new Vector2(0.5f, 0f);
                petal.sizeDelta = new Vector2(20f, 36f);
                petal.anchoredPosition = new Vector2(cx, -cy);
                petal.localRotation = Quaternion.Euler(0f, 0f, 180f - (i * 60f));
                var image = go.GetComponent<Image>();
                image.sprite = FaceSprites.Ellipse(20f, 36f, i % 2 == 0 ? leaf : leafDark);
                image.raycastTarget = false;
            }
            Add(root, "PotRim", cx - 17f, cy - 17f, 34f, 34f, FaceSprites.Ellipse(34f, 34f, CozyPalette.Hex("E8733A")));
            Add(root, "PotSoil", cx - 12f, cy - 12f, 24f, 24f, FaceSprites.Ellipse(24f, 24f, CozyPalette.Hex("5A3420")));
            return root;
        }

        private static RectTransform Rect(string name, RectTransform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
            return rt;
        }

        private static Image Add(RectTransform parent, string name, float x, float y, float w, float h, Sprite sprite)
        {
            RectTransform rt = Rect(name, parent, x, y, w, h);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        // Places a bar by its top-left box, then rotates it about its own centre.
        private static void Rotated(RectTransform parent, string name, float x, float y, float w, float h,
            float degrees, Color color)
        {
            Image image = Add(parent, name, x, y, w, h, FaceSprites.Box(w, h, Mathf.Min(w, h) * 0.5f, color));
            RectTransform rt = image.rectTransform;
            Vector2 centre = rt.anchoredPosition + new Vector2(w * 0.5f, -h * 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = centre;
            rt.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }
    }
}
