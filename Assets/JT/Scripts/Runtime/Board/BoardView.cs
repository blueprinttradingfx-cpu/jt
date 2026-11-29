using System.Collections.Generic;
using JT.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Board
{
    /// <summary>
    /// Renders target cells from a level definition. It does not own or validate
    /// gameplay state; PuzzleSession remains authoritative for placements.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class BoardView : MonoBehaviour
    {
        [Header("Cell presentation")]
        [SerializeField] private Image cellPrefab;
        [SerializeField] private Sprite fallbackCellSprite;
        [SerializeField] private float cellSize = 88f;
        [SerializeField] private float cellSpacing = 8f;
        [SerializeField] private Color targetCellColor = new Color(0.13f, 0.17f, 0.39f, 1f);
        [SerializeField] private Color occupiedCellColor = new Color(0.96f, 0.68f, 0.22f, 1f);\n        [SerializeField] private Color validPreviewColor = new Color(0.25f, 0.85f, 0.55f, 0.9f);\n        [SerializeField] private Color invalidPreviewColor = new Color(0.95f, 0.28f, 0.35f, 0.9f);

        private readonly Dictionary<CellCoord, Image> _cells = new Dictionary<CellCoord, Image>();
        private RectTransform _rectTransform;
        private BoardGridLayout _gridLayout;\n        private readonly HashSet<CellCoord> _previewCells = new HashSet<CellCoord>();\n        private readonly HashSet<CellCoord> _occupiedCells = new HashSet<CellCoord>();

        public BoardGridLayout GridLayout => _gridLayout;
        public RectTransform RectTransform => _rectTransform;

        private void Awake()
        {
            _rectTransform = (RectTransform)transform;
        }

        public void Build(PuzzleLevel level)
        {
            if (level == null) throw new System.ArgumentNullException(nameof(level));
            EnsureInitialized();
            ClearCells();

            CellCoord[] targetCells = level.CopyTargetCells();
            int minX = targetCells[0].X;
            int maxX = targetCells[0].X;
            int minY = targetCells[0].Y;
            int maxY = targetCells[0].Y;

            for (int i = 1; i < targetCells.Length; i++)
            {
                CellCoord cell = targetCells[i];
                if (cell.X < minX) minX = cell.X;
                if (cell.X > maxX) maxX = cell.X;
                if (cell.Y < minY) minY = cell.Y;
                if (cell.Y > maxY) maxY = cell.Y;
            }

            float pitch = cellSize + cellSpacing;
            float centerX = (minX + maxX) * 0.5f;
            float centerY = (minY + maxY) * 0.5f;
            _gridLayout = new BoardGridLayout(-centerX * pitch, -centerY * pitch, cellSize, cellSpacing);

            float width = ((maxX - minX) * pitch) + cellSize;
            float height = ((maxY - minY) * pitch) + cellSize;
            _rectTransform.sizeDelta = new Vector2(width, height);

            for (int i = 0; i < targetCells.Length; i++)
            {
                CellCoord cell = targetCells[i];
                Image image = CreateCell(cell);
                BoardPoint center = _gridLayout.GetCellCenter(cell);
                RectTransform cellRect = image.rectTransform;
                cellRect.anchorMin = new Vector2(0.5f, 0.5f);
                cellRect.anchorMax = new Vector2(0.5f, 0.5f);
                cellRect.pivot = new Vector2(0.5f, 0.5f);
                cellRect.anchoredPosition = new Vector2((float)center.X, (float)center.Y);
                cellRect.sizeDelta = new Vector2(cellSize, cellSize);
                image.color = targetCellColor;
                image.raycastTarget = false;
                _cells.Add(cell, image);
            }
        }

        public void ShowPreview(IEnumerable<CellCoord> previewCells, bool isValid)\n        {\n            ClearPreview();\n            if (previewCells == null) return;\n            Color previewColor = isValid ? validPreviewColor : invalidPreviewColor;\n            foreach (CellCoord cell in previewCells)\n            {\n                if (_cells.TryGetValue(cell, out Image image))\n                {\n                    image.color = previewColor;\n                    _previewCells.Add(cell);\n                }\n            }\n        }\n\n        public void ClearPreview()\n        {\n            foreach (CellCoord cell in _previewCells)\n                if (_cells.TryGetValue(cell, out Image image)) image.color = targetCellColor;\n            _previewCells.Clear();\n        }\n\n        public void RefreshOccupiedCells(IEnumerable<CellCoord> occupiedCells)
        {
            foreach (KeyValuePair<CellCoord, Image> pair in _cells)
                pair.Value.color = targetCellColor;

            if (occupiedCells == null) return;
            foreach (CellCoord cell in occupiedCells)
            {
                if (_cells.TryGetValue(cell, out Image image))
                    image.color = occupiedCellColor;
            }
        }

        private Image CreateCell(CellCoord cell)
        {
            Image image;
            if (cellPrefab != null)
            {
                image = Instantiate(cellPrefab, _rectTransform, false);
                image.name = $"TargetCell_{cell.X}_{cell.Y}";
            }
            else
            {
                var child = new GameObject($"TargetCell_{cell.X}_{cell.Y}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                child.transform.SetParent(_rectTransform, false);
                image = child.GetComponent<Image>();
                image.sprite = fallbackCellSprite;
                image.type = Image.Type.Simple;
            }

            return image;
        }

        private void EnsureInitialized()
        {
            if (_rectTransform == null) _rectTransform = (RectTransform)transform;
            if (cellSize <= 0f) cellSize = 1f;
            if (cellSpacing < 0f) cellSpacing = 0f;
        }

        private void ClearCells()
        {
            _cells.Clear();
            for (int i = _rectTransform.childCount - 1; i >= 0; i--)
            {
                Transform child = _rectTransform.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }
    }
}
