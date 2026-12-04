using System.Collections.Generic;
using JT.Runtime.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Pieces
{
    /// <summary>
    /// Arranges up to twelve piece views in one centered row or two balanced rows,
    /// fitting the available tray width/height while preserving piece proportions.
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

            // Keep the tray readable as stage piece counts grow: up to six pieces per row.
            // For an odd count, the first row gets one more slot and each row is centered.
            int rowCount = validPieceCount > 6 ? 2 : 1;
            int firstRowCount = Mathf.CeilToInt(validPieceCount / (float)rowCount);
            float availableWidth = Mathf.Max(1f, _rectTransform.rect.width - (horizontalPadding * 2f));
            float availableHeight = Mathf.Max(1f, _rectTransform.rect.height - (verticalPadding * 2f));
            float rowGap = rowCount > 1 ? cushionGap : 0f;
            float rowHeight = Mathf.Max(1f, (availableHeight - (rowGap * (rowCount - 1))) / rowCount);
            float innerHeight = Mathf.Max(1f, rowHeight - (cushionInset * 2f));
            float heightScale = maximumPieceHeight > 0f ? innerHeight / maximumPieceHeight : 1f;

            // Translucent warm tile that lets the wood show through (design: rgba(255,244,222,.55)
            // with a soft brown lip), so the cat pieces stand apart from their drawers.
            Sprite cushionSprite = CozySprites.Slice(22, new Color(1f, 0.957f, 0.871f, 0.55f),
                new Color(0.588f, 0.314f, 0.078f, 0.3f), 3);

            int pieceIndex = 0;
            int slot = 0;
            for (int row = 0; row < rowCount; row++)
            {
                int piecesInRow = row == 0 ? firstRowCount : validPieceCount - firstRowCount;
                if (piecesInRow <= 0) continue;

                float tileWidth = Mathf.Max(1f,
                    (availableWidth - (cushionGap * (piecesInRow - 1))) / piecesInRow);
                float innerWidth = Mathf.Max(1f, tileWidth - (cushionInset * 2f));
                float widthScale = maximumPieceWidth > 0f ? innerWidth / maximumPieceWidth : 1f;
                float scale = Mathf.Max(0.01f, Mathf.Min(1f, widthScale, heightScale));
                float totalWidth = (tileWidth * piecesInRow) + (cushionGap * (piecesInRow - 1));
                float cursorX = -totalWidth * 0.5f;
                float centerY = rowCount == 1
                    ? 0f
                    : (availableHeight * 0.5f) - (rowHeight * 0.5f) -
                      (row * (rowHeight + rowGap));

                for (int column = 0; column < piecesInRow && pieceIndex < pieces.Count; column++)
                {
                    PieceView piece = pieces[pieceIndex++];
                    if (piece == null) continue;

                    float centerX = cursorX + (tileWidth * 0.5f);
                    CreateCushion(slot, cushionSprite, centerX, centerY, tileWidth, rowHeight);

                    RectTransform pieceRect = piece.GetComponent<RectTransform>();
                    pieceRect.SetParent(_rectTransform, false);
                    pieceRect.anchorMin = new Vector2(0.5f, 0.5f);
                    pieceRect.anchorMax = new Vector2(0.5f, 0.5f);
                    pieceRect.pivot = new Vector2(0.5f, 0.5f);
                    pieceRect.localScale = Vector3.one * scale;
                    pieceRect.anchoredPosition = new Vector2(centerX, centerY);
                    cursorX += tileWidth + cushionGap;
                    slot++;
                }
            }

            // Cushions sit behind every cat.
            for (int i = 0; i < _cushions.Count; i++)
                _cushions[i].SetSiblingIndex(i);
        }

        private void CreateCushion(int slot, Sprite sprite, float centerX, float centerY, float width, float height)
        {
            var go = new GameObject(CushionPrefix + slot, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(_rectTransform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(centerX, centerY);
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
