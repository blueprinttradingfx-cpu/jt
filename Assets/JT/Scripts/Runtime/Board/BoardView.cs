using System.Collections.Generic;
using JT.Domain;
using JT.Runtime.Flow;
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

        [Tooltip("Lay a pink cat rug behind the target cells. Applies together with Silhouette Look.")]
        [SerializeField] private bool cozyRug = true;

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
            if (silhouetteLook && cozyRug) BuildRug(width, height, pitch);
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
                    bool up = HasTarget(targetCells, cell.X, cell.Y + 1), down = HasTarget(targetCells, cell.X, cell.Y - 1);
                    bool left = HasTarget(targetCells, cell.X - 1, cell.Y), right = HasTarget(targetCells, cell.X + 1, cell.Y);
                    if (cozyRug)
                    {
                        // Design slot: a separate rounded square with a crisp white ring.
                        image.sprite = CozySprites.Slice(8, Color.white, Color.clear, 0);
                        image.type = Image.Type.Sliced;
                        cellRect.sizeDelta = new Vector2(pitch - 4f, pitch - 4f);
                        var ringGo = new GameObject("SlotRing", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                        ringGo.transform.SetParent(cellRect, false);
                        var ringRect = (RectTransform)ringGo.transform;
                        ringRect.anchorMin = Vector2.zero;
                        ringRect.anchorMax = Vector2.one;
                        ringRect.offsetMin = ringRect.offsetMax = Vector2.zero;
                        Image ring = ringGo.GetComponent<Image>();
                        ring.sprite = CozySprites.Outlined(8, Color.clear, Color.white, 2.5f);
                        ring.type = Image.Type.Sliced;
                        ring.raycastTarget = false;
                    }
                    else
                    {
                        image.sprite = FaceSprites.CornerBox(!up && !left, !up && !right, !down && !right, !down && !left);
                        image.type = Image.Type.Simple;
                        cellRect.sizeDelta = new Vector2(pitch, pitch);
                    }
                }
                image.color = targetCellColor;
                image.raycastTarget = false;
                _cells.Add(cell, image);

                if (hardLevel != null)
                {
                    int requiredHits = hardLevel.RequiredHitsAt(cell);
                    if (hardLevel.IsNumberedCell(cell))
                        _numberLabels.Add(cell, CreateCellLabel(_markerContainer,
                            cellRect.anchoredPosition, drawn, requiredHits.ToString(), 32,
                            Color.white));

                    if (hardLevel.IsCoinCell(cell))
                        _coinMarkers.Add(cell, CreateCoinMarker(_markerContainer, cellRect.anchoredPosition));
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
            UiFont.Apply(label, null, FontStyle.Bold);
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            // White digits with a dark brown outline read on every cat colour, orange cats included.
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.29f, 0.16f, 0.1f, 1f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);
            var outline2 = go.AddComponent<Outline>();
            outline2.effectColor = new Color(0.29f, 0.16f, 0.1f, 1f);
            outline2.effectDistance = new Vector2(-2.5f, 2.5f);
            return label;
        }

        private Image CreateCoinMarker(RectTransform parent, Vector2 center)
        {
            var go = new GameObject("CoinCell", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = new Vector2(40f, 40f);
            Image marker = go.GetComponent<Image>();
            marker.sprite = FaceSprites.Ellipse(40f, 40f, new Color(1f, 0.72f, 0.16f, 1f));
            marker.raycastTarget = false;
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
                    _hintOverlays.Add(CreateHintOverlay(image));
                }
            }
        }

        // A pulsing green tile laid on each hinted cell so the target spot cannot be missed.
        private readonly List<Image> _hintOverlays = new List<Image>();

        private static Image CreateHintOverlay(Image cell)
        {
            var go = new GameObject("HintGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(cell.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            // Pieces (including ones already placed over these cells) draw above the board, so the glow
            // gets its own sorting layer to stay visible on top of them.
            Canvas root = cell.canvas != null ? cell.canvas.rootCanvas : null;
            var layer = go.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = (root != null ? root.sortingOrder : 0) + 50;
            var overlay = go.GetComponent<Image>();
            overlay.raycastTarget = false;
            overlay.color = new Color(0.2f, 0.86f, 0.45f, 0.9f);
            return overlay;
        }

        private void Update()
        {
            if (_hintOverlays.Count == 0) return;
            float pulse = UiMotionPreferences.ReduceMotion ? 1f : 0.5f + (0.5f * Mathf.Sin(Time.unscaledTime * 5f));
            for (int i = 0; i < _hintOverlays.Count; i++)
            {
                Image overlay = _hintOverlays[i];
                if (overlay == null) continue;
                overlay.color = new Color(0.2f, 0.9f, 0.48f, Mathf.Lerp(0.45f, 0.95f, pulse));
                overlay.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.82f, 1f, pulse);
            }
        }

        private void ClearHintOverlays()
        {
            for (int i = 0; i < _hintOverlays.Count; i++)
                if (_hintOverlays[i] != null) Destroy(_hintOverlays[i].gameObject);
            _hintOverlays.Clear();
        }

        public void ClearPreview()
        {
            ClearHintOverlays();
            foreach (CellCoord cell in _previewCells)
                if (_cells.TryGetValue(cell, out Image image))
                    image.color = _occupiedCells.Contains(cell) ? occupiedCellColor : targetCellColor;
            _previewCells.Clear();
        }

        public void RefreshOccupiedCells(IEnumerable<CellCoord> occupiedCells)
        {
            ClearHintOverlays();
            _occupiedCells.Clear();
            if (occupiedCells != null)
                foreach (CellCoord cell in occupiedCells) _occupiedCells.Add(cell);

            _previewCells.Clear();
            foreach (KeyValuePair<CellCoord, Image> pair in _cells)
                pair.Value.color = _occupiedCells.Contains(pair.Key) ? occupiedCellColor : targetCellColor;
        }

        private static bool HasTarget(CellCoord[] cells, int x, int y)
        {
            for (int i = 0; i < cells.Length; i++)
                if (cells[i].X == x && cells[i].Y == y) return true;
            return false;
        }

        private void ApplyLook()
        {
            if (!silhouetteLook) return;
            if (cozyRug)
            {
                // Cozy look: pale cells set into the pink rug, with soft candy preview colours.
                targetCellColor = new Color(1f, 1f, 1f, 0.14f);
                occupiedCellColor = new Color(0.94f, 0.62f, 0.43f, 0.92f);
                validPreviewColor = new Color(0.55f, 0.93f, 0.62f, 0.85f);
                invalidPreviewColor = new Color(1f, 0.45f, 0.45f, 0.85f);
                hintCellColor = new Color(0.2f, 0.86f, 0.45f, 0.95f);
                return;
            }
            targetCellColor = new Color(0.07f, 0.25f, 0.31f, 0.2f);
            occupiedCellColor = targetCellColor;
        }

        // A rounded pink rug (shadow, body and inner trim) sized to the target's bounding box.
        private void BuildRug(float width, float height, float pitch)
        {
            // Mat design: pink body with an 8px darker base, a zigzag, a 5px darker rim and a 3px
            // translucent white ring just inside it.
            float pad = pitch * 0.45f;
            var size = new Vector2(width + (pad * 2f), height + (pad * 2f));
            SetRugLayer("RugShadow", 0, new Vector2(0f, -8f), size,
                CozySprites.Slice(26, CozyPalette.Hex("B85A74"), Color.clear, 0));
            SetRugLayer("Rug", 1, Vector2.zero, size,
                CozySprites.Slice(26, CozyPalette.Hex("F6A9BC"), CozyPalette.Hex("EE86A0"), 5));
            Transform rug = _rectTransform.Find("Rug");
            if (rug != null)
            {
                if (rug.GetComponent<Mask>() == null) rug.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                Transform pattern = rug.Find("RugPattern");
                Image patternImage;
                if (pattern == null)
                {
                    var go = new GameObject("RugPattern", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    go.transform.SetParent(rug, false);
                    var prt = (RectTransform)go.transform;
                    prt.anchorMin = Vector2.zero;
                    prt.anchorMax = Vector2.one;
                    prt.offsetMin = prt.offsetMax = Vector2.zero;
                    patternImage = go.GetComponent<Image>();
                }
                else patternImage = pattern.GetComponent<Image>();
                patternImage.sprite = CozySprites.Chevron(0.2f);
                patternImage.type = Image.Type.Tiled;
                patternImage.color = Color.white;
                patternImage.raycastTarget = false;
            }
            SetRugLayer("RugTrim", 2, Vector2.zero, size - new Vector2(10f, 10f),
                CozySprites.Outlined(21, Color.clear, new Color(1f, 1f, 1f, 0.5f), 3f));
        }

        private void SetRugLayer(string layerName, int siblingIndex, Vector2 offset, Vector2 size, Sprite sprite)
        {
            Transform existing = _rectTransform.Find(layerName);
            RectTransform rect;
            Image image;
            if (existing == null)
            {
                var go = new GameObject(layerName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(_rectTransform, false);
                rect = (RectTransform)go.transform;
                image = go.GetComponent<Image>();
            }
            else
            {
                rect = (RectTransform)existing;
                image = existing.GetComponent<Image>();
            }

            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            rect.SetSiblingIndex(siblingIndex);
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.raycastTarget = false;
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
