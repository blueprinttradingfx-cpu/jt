using System.Collections.Generic;
using UnityEngine;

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

        private RectTransform _rectTransform;

        public void Arrange(IReadOnlyList<PieceView> pieces)
        {
            EnsureInitialized();
            if (pieces == null || pieces.Count == 0) return;

            float contentWidth = 0f;
            float maximumPieceHeight = 0f;
            int validPieceCount = 0;
            for (int i = 0; i < pieces.Count; i++)
            {
                if (pieces[i] == null) continue;
                RectTransform pieceRect = pieces[i].GetComponent<RectTransform>();
                contentWidth += pieceRect.rect.width;
                maximumPieceHeight = Mathf.Max(maximumPieceHeight, pieceRect.rect.height);
                validPieceCount++;
            }

            if (validPieceCount == 0) return;

            contentWidth += horizontalGap * Mathf.Max(0, validPieceCount - 1);
            float availableWidth = Mathf.Max(1f, _rectTransform.rect.width - (horizontalPadding * 2f));
            float availableHeight = Mathf.Max(1f, _rectTransform.rect.height - (verticalPadding * 2f));
            float widthScale = contentWidth > 0f ? availableWidth / contentWidth : 1f;
            float heightScale = maximumPieceHeight > 0f ? availableHeight / maximumPieceHeight : 1f;
            float scale = Mathf.Max(0.01f, Mathf.Min(1f, widthScale, heightScale));

            float scaledWidth = contentWidth * scale;
            float cursorX = -scaledWidth * 0.5f;

            for (int i = 0; i < pieces.Count; i++)
            {
                PieceView piece = pieces[i];
                if (piece == null) continue;

                RectTransform pieceRect = piece.GetComponent<RectTransform>();
                float width = pieceRect.rect.width * scale;
                pieceRect.SetParent(_rectTransform, false);
                pieceRect.anchorMin = new Vector2(0.5f, 0.5f);
                pieceRect.anchorMax = new Vector2(0.5f, 0.5f);
                pieceRect.pivot = new Vector2(0.5f, 0.5f);
                pieceRect.localScale = Vector3.one * scale;
                pieceRect.anchoredPosition = new Vector2(cursorX + (width * 0.5f), 0f);
                cursorX += width + (horizontalGap * scale);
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
