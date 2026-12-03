using System.Collections.Generic;
using JT.Runtime.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Pieces
{
    /// <summary>
    /// Arranges piece views in one centered row, fitting the available width while
    /// preserving each piece's proportions and a minimum touch-friendly gap.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class PieceTrayLayout : MonoBehaviour
    {
        [SerializeField] private float horizontalGap = 22f;
        [SerializeField] private float horizontalPadding = 12f;
        [SerializeField] private float verticalPadding = 8f;

        [SerializeField] private float cushionGap = 8f;
        [SerializeField] private float cushionInset = 6f;

        private const string CushionPrefix = "Cushion_";
        private readonly List<Transform> _cushions = new List<Transform>();
        private RectTransform _rectTransform;

        public void Arrange(IReadOnlyList<PieceView> pieces)
        {
            EnsureInitialized();
            ClearCushions();
            if (pieces == null || pieces.Count == 0) return;

            int validPieceCount = 0;
            float maximumPieceWidth = 0f;
            float maximumPieceHeight = 0f;
            for (int i = 0; i < pieces.Count; i++)
            {
                if (pieces[i] == null) continue;
                RectTransform pieceRect = pieces[i].GetComponent<RectTransform>();
                maximumPieceWidth = Mathf.Max(maximumPieceWidth, pieceRect.rect.width);
                maximumPieceHeight = Mathf.Max(maximumPieceHeight, pieceRect.rect.height);
                validPieceCount++;
            }

            if (validPieceCount == 0) return;

            // One equal cushion per cat. The slots never move, so a placed cat leaves its tile
            // empty and undo returns it to the same tile.
            float availableWidth = Mathf.Max(1f, _rectTransform.rect.width - (horizontalPadding * 2f));
            float availableHeight = Mathf.Max(1f, _rectTransform.rect.height - (verticalPadding * 2f));
            float tileWidth = Mathf.Max(1f, (availableWidth - (cushionGap * (validPieceCount - 1))) / validPieceCount);
            float tileHeight = availableHeight;
            float innerWidth = Mathf.Max(1f, tileWidth - (cushionInset * 2f));
            float innerHeight = Mathf.Max(1f, tileHeight - (cushionInset * 2f));
            float widthScale = maximumPieceWidth > 0f ? innerWidth / maximumPieceWidth : 1f;
            float heightScale = maximumPieceHeight > 0f ? innerHeight / maximumPieceHeight : 1f;
            float scale = Mathf.Max(0.01f, Mathf.Min(1f, widthScale, heightScale));

            float totalWidth = (tileWidth * validPieceCount) + (cushionGap * (validPieceCount - 1));
            float cursorX = -totalWidth * 0.5f;
            Sprite cushionSprite = CozySprites.Slice(18, new Color(1f, 0.96f, 0.9f, 0.95f),
                CozyPalette.Hex("E8D2AA"), 3);

            int slot = 0;
            for (int i = 0; i < pieces.Count; i++)
            {
                PieceView piece = pieces[i];
                if (piece == null) continue;

                float centerX = cursorX + (tileWidth * 0.5f);
                CreateCushion(slot, cushionSprite, centerX, tileWidth, tileHeight);

                RectTransform pieceRect = piece.GetComponent<RectTransform>();
                pieceRect.SetParent(_rectTransform, false);
                pieceRect.anchorMin = new Vector2(0.5f, 0.5f);
                pieceRect.anchorMax = new Vector2(0.5f, 0.5f);
                pieceRect.pivot = new Vector2(0.5f, 0.5f);
                pieceRect.localScale = Vector3.one * scale;
                pieceRect.anchoredPosition = new Vector2(centerX, 0f);
                cursorX += tileWidth + cushionGap;
                slot++;
            }

            // Cushions sit behind every cat.
            for (int i = 0; i < _cushions.Count; i++)
                _cushions[i].SetSiblingIndex(i);
        }

        private void CreateCushion(int slot, Sprite sprite, float centerX, float width, float height)
        {
            var go = new GameObject(CushionPrefix + slot, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(_rectTransform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(centerX, 0f);
            _cushions.Add(rect);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
        }

        private void ClearCushions()
        {
            _cushions.Clear();
            for (int i = _rectTransform.childCount - 1; i >= 0; i--)
            {
                Transform child = _rectTransform.GetChild(i);
                if (!child.name.StartsWith(CushionPrefix)) continue;
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }

        private void EnsureInitialized()
        {
            if (_rectTransform == null) _rectTransform = (RectTransform)transform;
            if (horizontalGap < 0f) horizontalGap = 0f;
            if (horizontalPadding < 0f) horizontalPadding = 0f;
            if (verticalPadding < 0f) verticalPadding = 0f;
        }
    }
}
