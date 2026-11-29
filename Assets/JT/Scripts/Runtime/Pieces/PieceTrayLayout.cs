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
        [SerializeField, Range(0.5f, 1f)] private float minimumScale = 0.72f;

        private RectTransform _rectTransform;

        public void Arrange(IReadOnlyList<PieceView> pieces)
        {
            EnsureInitialized();
            if (pieces == null || pieces.Count == 0) return;

            float contentWidth = 0f;
            for (int i = 0; i < pieces.Count; i++)
            {
                if (pieces[i] == null) continue;
                contentWidth += pieces[i].GetComponent<RectTransform>().rect.width;
            }

            contentWidth += horizontalGap * Mathf.Max(0, pieces.Count - 1);
            float availableWidth = Mathf.Max(1f, _rectTransform.rect.width - (horizontalPadding * 2f));
            float scale = contentWidth > availableWidth ? availableWidth / contentWidth : 1f;
            scale = Mathf.Clamp(scale, minimumScale, 1f);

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
        }
    }
}
