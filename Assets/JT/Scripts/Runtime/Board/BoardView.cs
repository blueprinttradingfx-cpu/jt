using System.Collections.Generic;
using JT.Domain;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Presentation;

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
        [Header("Look")]
        [Tooltip("Draw the target as one fused silhouette (flat cells that cover the gaps, no grid) " +
            "in the light Jigsaw theme. Overrides the cell colours below at runtime.")]
        [SerializeField] private bool silhouetteLook = true;

        [Header("Cell presentation")]
        [SerializeField] private RectTransform cellContainer;
        [SerializeField] private Image cellPrefab;
        [SerializeField] private Sprite fallbackCellSprite;
        [SerializeField] private float cellSize = 88f;
        [SerializeField] private float cellSpacing = 8f;
        [SerializeField] private Color targetCellColor = new Color(0.13f, 0.17f, 0.39f, 1f);
        [SerializeField] private Color occupiedCellColor = new Color(0.96f, 0.68f, 0.22f, 1f);
        [SerializeField] private Color validPreviewColor = new Color(0.25f, 0.85f, 0.55f, 0.9f);
        [SerializeField] private Color invalidPreviewColor = new Color(0.95f, 0.28f, 0.35f, 0.9f);
        [SerializeField] private Color hintCellColor = new Color(1f, 0.82f, 0.25f, 0.95f);

        private readonly Dictionary<CellCoord, Image> _cells = new Dictionary<CellCoord, Image>();
        private readonly Dictionary<CellCoord, Text> _numberLabels = new Dictionary<CellCoord, Text>();
        private readonly Dictionary<CellCoord, Image> _coinMarkers = new Dictionary<CellCoord, Image>();
        private RectTransform _rectTransform;
        private RectTransform _markerContainer;
        private BoardGridLayout _gridLayout;
        private readonly HashSet<CellCoord> _previewCells = new HashSet<CellCoord>();
        private readonly HashSet<CellCoord> _occupiedCells = new HashSet<CellCoord>();

        public BoardGridLayout GridLayout => _gridLayout;
        public RectTransform RectTransform => _rectTransform;

        private void Awake()
        {
            _rectTransform = (RectTransform)transform;
        }

        public void Build(PuzzleLevel level)
        {
            if (level == null) throw new System.ArgumentNullException(nameof(level));
            BuildInternal(level, null);
        }

        public void Build(HardModeLevel level)
        {
            if (level == null) throw new System.ArgumentNullException(nameof(level));
            BuildInternal(level.BaseLevel, level);
        }

        private void BuildInternal(PuzzleLevel level, HardModeLevel hardLevel)
        {
            EnsureInitialized();
            ApplyLook();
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
            if (hardLevel != null)
                CreateMarkerContainer();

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
                float drawn = silhouetteLook ? cellSize + cellSpacing : cellSize;
                cellRect.sizeDelta = new Vector2(drawn, drawn);
                if (silhouetteLook)
                {
                    image.sprite = FaceSprites.Box(16f, 16f, 0.01f, Color.white);
                    image.type = Image.Type.Simple;
                }
                image.color = targetCellColor;
                image.raycastTarget = false;
                _cells.Add(cell, image);

                if (hardLevel != null)
                {
                    int requiredHits = hardLevel.RequiredHitsAt(cell);
                    if (hardLevel.IsNumberedCell(cell))
                        _numberLabels.Add(cell, CreateCellLabel(_markerContainer,
                            cellRect.anchoredPosition, drawn, requiredHits.ToString(), 24,
                            new Color(0.88f, 0.2f, 0.22f, 1f)));

                    if (hardLevel.IsCoinCell(cell))
                        _coinMarkers.Add(cell, CreateCoinMarker(_markerContainer,
                            cellRect.anchoredPosition, drawn));
                }
            }
        }

        public void RefreshHardState(HardModeSession session)
        {
            if (session == null) throw new System.ArgumentNullException(nameof(session));
            RefreshOccupiedCells(session.OccupiedCells);
            foreach (KeyValuePair<CellCoord, Image> pair in _coinMarkers)
                pair.Value.enabled = !session.IsCoinCollected(pair.Key);
            if (_markerContainer != null) _markerContainer.SetAsLastSibling();
        }

        private void CreateMarkerContainer()
        {
            var go = new GameObject("HardCellMarkers", typeof(RectTransform));
            go.transform.SetParent(_rectTransform, false);
            _markerContainer = (RectTransform)go.transform;
            _markerContainer.anchorMin = _markerContainer.anchorMax = new Vector2(0.5f, 0.5f);
            _markerContainer.pivot = new Vector2(0.5f, 0.5f);
            _markerContainer.sizeDelta = _rectTransform.sizeDelta;
            _markerContainer.anchoredPosition = Vector2.zero;
            _markerContainer.SetAsLastSibling();
        }

        private Text CreateCellLabel(RectTransform parent, Vector2 center, float drawn,
            string value, int size, Color color)
        {
            var go = new GameObject("NumberedTarget", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = new Vector2(drawn, drawn);
            Text label = go.GetComponent<Text>();
            label.font = UiFont.Get();
            label.text = value;
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }

        private Image CreateCoinMarker(RectTransform parent, Vector2 center, float drawn)
        {
            var go = new GameObject("CoinCell", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = center + new Vector2(drawn * 0.5f - 16f, -drawn * 0.5f + 16f);
            rect.sizeDelta = new Vector2(22f, 22f);
            Image marker = go.GetComponent<Image>();
            marker.sprite = FaceSprites.Ellipse(22f, 22f, new Color(1f, 0.72f, 0.16f, 1f));
            marker.raycastTarget = false;
            var labelObject = new GameObject("CoinMark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelObject.transform.SetParent(rect, false);
            RectTransform labelRect = (RectTransform)labelObject.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            Text label = labelObject.GetComponent<Text>();
            label.font = UiFont.Get();
            label.text = "$";
            label.fontSize = 13;
            label.fontStyle = FontStyle.Bold;
            label.color = new Color(0.45f, 0.27f, 0.02f, 1f);
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return marker;
        }

        public void ShowPreview(IEnumerable<CellCoord> previewCells, bool isValid)
        {
            ClearPreview();
            if (previewCells == null) return;
            Color previewColor = isValid ? validPreviewColor : invalidPreviewColor;
            foreach (CellCoord cell in previewCells)
            {
                if (_cells.TryGetValue(cell, out Image image))
                {
                    image.color = previewColor;
                    _previewCells.Add(cell);
                }
            }
        }

        public void ShowHint(IEnumerable<CellCoord> hintCells)
        {
            ClearPreview();
            if (hintCells == null) return;
            foreach (CellCoord cell in hintCells)
            {
                if (_cells.TryGetValue(cell, out Image image))
                {
                    image.color = hintCellColor;
                    _previewCells.Add(cell);
                }
            }
        }

        public void ClearPreview()
        {
            foreach (CellCoord cell in _previewCells)
                if (_cells.TryGetValue(cell, out Image image))
                    image.color = _occupiedCells.Contains(cell) ? occupiedCellColor : targetCellColor;
            _previewCells.Clear();
        }

        public void RefreshOccupiedCells(IEnumerable<CellCoord> occupiedCells)
        {
            _occupiedCells.Clear();
            if (occupiedCells != null)
                foreach (CellCoord cell in occupiedCells) _occupiedCells.Add(cell);

            _previewCells.Clear();
            foreach (KeyValuePair<CellCoord, Image> pair in _cells)
                pair.Value.color = _occupiedCells.Contains(pair.Key) ? occupiedCellColor : targetCellColor;
        }

        private void ApplyLook()
        {
            if (!silhouetteLook) return;
            targetCellColor = new Color(0.07f, 0.25f, 0.31f, 0.2f);
            occupiedCellColor = targetCellColor;
        }

        private Image CreateCell(CellCoord cell)
        {
            Image image;
            if (cellPrefab != null)
            {
                image = Instantiate(cellPrefab, cellContainer, false);
                image.name = $"TargetCell_{cell.X}_{cell.Y}";
            }
            else
            {
                var child = new GameObject($"TargetCell_{cell.X}_{cell.Y}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                child.transform.SetParent(cellContainer, false);
                image = child.GetComponent<Image>();
                image.sprite = fallbackCellSprite != null ? fallbackCellSprite : RoundedCellSpriteFactory.GetSprite();
                image.type = Image.Type.Simple;
            }

            return image;
        }

        private void EnsureInitialized()
        {
            if (_rectTransform == null) _rectTransform = (RectTransform)transform;
            if (cellContainer == null)
            {
                Transform existing = _rectTransform.Find("TargetCells");
                if (existing != null) cellContainer = existing as RectTransform;
                else
                {
                    var container = new GameObject("TargetCells", typeof(RectTransform));
                    container.transform.SetParent(_rectTransform, false);
                    cellContainer = container.GetComponent<RectTransform>();
                    cellContainer.anchorMin = new Vector2(0.5f, 0.5f);
                    cellContainer.anchorMax = new Vector2(0.5f, 0.5f);
                    cellContainer.pivot = new Vector2(0.5f, 0.5f);
                }
            }
            if (cellSize <= 0f) cellSize = 1f;
            if (cellSpacing < 0f) cellSpacing = 0f;
        }

        private void ClearCells()
        {
            _cells.Clear();
            _numberLabels.Clear();
            _coinMarkers.Clear();
            _previewCells.Clear();
            _occupiedCells.Clear();
            if (_markerContainer != null)
            {
                if (Application.isPlaying) Destroy(_markerContainer.gameObject);
                else DestroyImmediate(_markerContainer.gameObject);
                _markerContainer = null;
            }
            if (cellContainer == null) return;
            for (int i = cellContainer.childCount - 1; i >= 0; i--)
            {
                Transform child = cellContainer.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }
    }
}
