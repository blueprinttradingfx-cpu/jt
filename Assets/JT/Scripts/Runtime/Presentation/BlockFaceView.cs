using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Presentation
{
    public enum BlockFaceKind { Happy, Surprised, Angry, Cool }

    /// <summary>
    /// Builds a single block character (rounded cell with a face) for icons and decoration,
    /// as in the Shop cards and the Daily streak card of ai/design/level-mode-screens.
    /// Decorative only: it carries no game state. Not verified in Unity.
    /// </summary>
    public static class BlockFaceView
    {
        private static readonly Color Ink = Hex("14141C");

        /// <summary>Creates the block at a top-left position in design px (y down) inside parent.</summary>
        public static RectTransform Build(RectTransform parent, string name, float x, float y, float size,
            Color color, BlockFaceKind kind)
        {
            RectTransform root = NewRect(name, parent);
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = new Vector2(x, -y);
            root.sizeDelta = new Vector2(size, size);

            Image body = root.gameObject.AddComponent<Image>();
            body.sprite = RoundedCellSpriteFactory.GetSprite();
            body.type = Image.Type.Sliced;
            body.color = color;
            body.raycastTarget = false;

            AddFace(root, size, kind);
            return root;
        }

        /// <summary>Adds only the face parts (no body) to a cell rect of the given size.</summary>
        public static void AddFace(RectTransform root, float size, BlockFaceKind kind)
        {
            float s = size;
            Sprite dotEye = FaceSprites.Eye(s * 0.13f, s * 0.17f, Ink);
            switch (kind)
            {
                case BlockFaceKind.Happy:
                    Part(root, "EyeL", s * 0.31f, s * 0.38f, s * 0.13f, s * 0.17f, dotEye);
                    Part(root, "EyeR", s * 0.69f, s * 0.38f, s * 0.13f, s * 0.17f, dotEye);
                    Part(root, "Mouth", s * 0.5f, s * 0.62f, s * 0.42f, s * 0.2f,
                        FaceSprites.Smile(s * 0.42f, s * 0.2f, Mathf.Max(2f, s * 0.05f), Ink));
                    break;
                case BlockFaceKind.Surprised:
                    Sprite white = FaceSprites.Ellipse(s * 0.22f, s * 0.22f, Color.white);
                    Sprite pupil = FaceSprites.Eye(s * 0.11f, s * 0.11f, Ink);
                    Part(root, "EyeL", s * 0.3f, s * 0.36f, s * 0.22f, s * 0.22f, white);
                    Part(root, "EyeR", s * 0.7f, s * 0.36f, s * 0.22f, s * 0.22f, white);
                    Part(root, "PupilL", s * 0.3f, s * 0.36f, s * 0.11f, s * 0.11f, pupil);
                    Part(root, "PupilR", s * 0.7f, s * 0.36f, s * 0.11f, s * 0.11f, pupil);
                    Part(root, "Mouth", s * 0.5f, s * 0.66f, s * 0.1f, s * 0.14f,
                        FaceSprites.Eye(s * 0.1f, s * 0.14f, Ink));
                    Sprite blush = FaceSprites.Ellipse(s * 0.12f, s * 0.1f, new Color(1f, 0.5f, 0.6f, 0.5f));
                    Part(root, "CheekL", s * 0.16f, s * 0.62f, s * 0.12f, s * 0.1f, blush);
                    Part(root, "CheekR", s * 0.84f, s * 0.62f, s * 0.12f, s * 0.1f, blush);
                    break;
                case BlockFaceKind.Angry:
                    Part(root, "EyeL", s * 0.32f, s * 0.44f, s * 0.13f, s * 0.17f, dotEye);
                    Part(root, "EyeR", s * 0.68f, s * 0.44f, s * 0.13f, s * 0.17f, dotEye);
                    Sprite brow = FaceSprites.Box(s * 0.24f, Mathf.Max(3f, s * 0.06f), s * 0.03f, Ink);
                    Part(root, "BrowL", s * 0.31f, s * 0.3f, s * 0.24f, Mathf.Max(3f, s * 0.06f), brow, 18f);
                    Part(root, "BrowR", s * 0.69f, s * 0.3f, s * 0.24f, Mathf.Max(3f, s * 0.06f), brow, -18f);
                    Part(root, "Mouth", s * 0.5f, s * 0.7f, s * 0.3f, s * 0.12f,
                        FaceSprites.Arch(s * 0.3f, s * 0.12f, Mathf.Max(2f, s * 0.05f), Ink));
                    break;
                case BlockFaceKind.Cool:
                    Sprite lens = FaceSprites.Box(s * 0.3f, s * 0.2f, s * 0.06f, Ink);
                    Part(root, "LensL", s * 0.3f, s * 0.4f, s * 0.3f, s * 0.2f, lens);
                    Part(root, "LensR", s * 0.7f, s * 0.4f, s * 0.3f, s * 0.2f, lens);
                    Part(root, "Bridge", s * 0.5f, s * 0.38f, s * 0.12f, Mathf.Max(2f, s * 0.04f),
                        FaceSprites.Box(s * 0.12f, Mathf.Max(2f, s * 0.04f), 1f, Ink));
                    Part(root, "Mouth", s * 0.5f, s * 0.68f, s * 0.42f, s * 0.2f,
                        FaceSprites.Smile(s * 0.42f, s * 0.2f, Mathf.Max(2f, s * 0.05f), Ink));
                    break;
            }
        }

        // Centre-placed child, centre given in design px from the parent's top-left
        private static void Part(RectTransform parent, string name, float cx, float cy, float w, float h,
            Sprite sprite, float rotationDegrees = 0f)
        {
            RectTransform rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(cx, -cy);
            rt.localRotation = Quaternion.Euler(0f, 0f, rotationDegrees);
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
        }

        private static RectTransform NewRect(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }
    }
}
