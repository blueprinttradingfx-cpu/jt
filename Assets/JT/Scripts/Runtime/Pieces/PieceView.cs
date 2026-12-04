using System.Collections.Generic;
using JT.Domain;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Presentation;

namespace JT.Runtime.Pieces
{
    /// <summary>
    /// Builds a visual polyomino from immutable domain offsets. Optional face art
    /// is a child overlay on the first sorted cell and never changes shape geometry.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class PieceView : MonoBehaviour
    {
        [SerializeField] private Image cellPrefab;
        [SerializeField] private Sprite cellSprite;
        [SerializeField] private Sprite characterFaceSprite;
        [SerializeField] private float cellSize = 56f;
        [SerializeField] private float cellSpacing = 4f;
        [SerializeField] private float faceScale = 0.58f;
        [Tooltip("Draw the piece as a cat (ears, face, tail, animation). Overrides the plain block face.")]
        [SerializeField] private bool catStyle = true;

        private RectTransform _rectTransform;
        private readonly List<Image> _cellImages = new List<Image>();
        private RectTransform _faceCell;
        private Image _faceOverlay;

        public string PieceId { get; private set; }
        public PolyominoShape Shape { get; private set; }
        public Vector2 AnchorLocalPosition { get; private set; }
        public float CellPitch => cellSize + cellSpacing;


        public void Build(PieceDefinition definition, Color pieceColor, int coatIndex = 0)
        {
            if (definition == null) throw new System.ArgumentNullException(nameof(definition));
            EnsureInitialized();
            ClearChildren();
            _cellImages.Clear();
            _faceCell = null;
            _faceOverlay = null;

            PieceId = definition.Id;
            PolyominoShape shape = definition.Shape;
            Shape = shape;
            int minX = shape.Cells[0].X;
            int maxX = minX;
            int minY = shape.Cells[0].Y;
            int maxY = minY;

            for (int i = 1; i < shape.Count; i++)
            {
                CellCoord cell = shape.Cells[i];
                if (cell.X < minX) minX = cell.X;
                if (cell.X > maxX) maxX = cell.X;
                if (cell.Y < minY) minY = cell.Y;
                if (cell.Y > maxY) maxY = cell.Y;
            }

            float pitch = cellSize + cellSpacing;
            float centerX = (minX + maxX) * 0.5f;
            float centerY = (minY + maxY) * 0.5f;
            var catCells = new List<RectTransform>(shape.Count);
            var catCoords = new List<CellCoord>(shape.Count);
            AnchorLocalPosition = new Vector2(-centerX * pitch, -centerY * pitch);
            _rectTransform.sizeDelta = new Vector2(
                ((maxX - minX) * pitch) + cellSize,
                ((maxY - minY) * pitch) + cellSize);

            for (int i = 0; i < shape.Count; i++)
            {
                CellCoord cell = shape.Cells[i];
                Image image = CreateCell($"PieceCell_{cell.X}_{cell.Y}");
                RectTransform cellRect = image.rectTransform;
                cellRect.anchorMin = new Vector2(0.5f, 0.5f);
                cellRect.anchorMax = new Vector2(0.5f, 0.5f);
                cellRect.pivot = new Vector2(0.5f, 0.5f);
                cellRect.anchoredPosition = new Vector2(
                    (cell.X - centerX) * pitch,
                    (cell.Y - centerY) * pitch);
                cellRect.sizeDelta = new Vector2(cellSize, cellSize);
                ApplyFusedTile(image, shape, cell, pitch);
                image.color = pieceColor;
                image.raycastTarget = true;
                _cellImages.Add(image);
                catCells.Add(cellRect);
                catCoords.Add(cell);

                if (i == 0 && !catStyle)
                {
                    _faceCell = cellRect;
                    if (characterFaceSprite != null) AddFaceOverlay(cellRect);
                    else BlockFaceView.AddFace(cellRect, cellSize, FaceKindFor(definition.Id));
                }
            }

            if (catStyle)
            {
                CatPieceView cat = GetComponent<CatPieceView>();
                if (cat == null) cat = gameObject.AddComponent<CatPieceView>();
                cat.Setup(catCells, catCoords, pitch, coatIndex);
            }
        }

        // Flat tile covering its share of the pitch; only outer convex corners are rounded
        private static void ApplyFusedTile(Image image, PolyominoShape shape, CellCoord cell, float pitch)
        {
            bool Has(int dx, int dy)
            {
                for (int i = 0; i < shape.Count; i++)
                    if (shape.Cells[i].X == cell.X + dx && shape.Cells[i].Y == cell.Y + dy) return true;
                return false;
            }
            bool up = Has(0, 1), down = Has(0, -1), left = Has(-1, 0), right = Has(1, 0);
            image.sprite = FaceSprites.CornerBox(!up && !left, !up && !right, !down && !right, !down && !left);
            image.type = Image.Type.Simple;
            image.rectTransform.sizeDelta = new Vector2(pitch, pitch);
        }

        // Every piece always has a face; the kind is stable per piece id so it never flickers
        private static BlockFaceKind FaceKindFor(string id)
        {
            int h = 17;
            if (id != null) for (int i = 0; i < id.Length; i++) h = h * 31 + id[i];
            switch (Mathf.Abs(h) % 5)
            {
                case 0: return BlockFaceKind.Cool;
                case 1: return BlockFaceKind.Surprised;
                default: return BlockFaceKind.Happy;
            }
        }

        public void SetCharacterFace(Sprite faceSprite)
        {
            if (catStyle) return; // cat pieces draw their own animated face
            characterFaceSprite = faceSprite;
            if (faceSprite == null)
            {
                if (_faceOverlay != null)
                {
                    if (Application.isPlaying) Destroy(_faceOverlay.gameObject);
                    else DestroyImmediate(_faceOverlay.gameObject);
                    _faceOverlay = null;
                }
                return;
            }

            if (_faceCell != null) AddFaceOverlay(_faceCell);
        }

        public void SetRaycastEnabled(bool enabled)
        {
            for (int i = 0; i < _cellImages.Count; i++)
                if (_cellImages[i] != null) _cellImages[i].raycastTarget = enabled;
        }

        public void SetCellTint(Color tint)
        {
            for (int i = 0; i < _cellImages.Count; i++)
                if (_cellImages[i] != null) _cellImages[i].color = tint;
        }

        private Image CreateCell(string objectName)
        {
            if (cellPrefab != null)
            {
                Image instance = Instantiate(cellPrefab, _rectTransform, false);
                instance.name = objectName;
                return instance;
            }

            var child = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            child.transform.SetParent(_rectTransform, false);
            Image image = child.GetComponent<Image>();
            image.sprite = cellSprite != null ? cellSprite : RoundedCellSpriteFactory.GetSprite();
            image.type = Image.Type.Simple;
            return image;
        }

        private void AddFaceOverlay(RectTransform cellRect)
        {
            if (_faceOverlay != null)
            {
                _faceOverlay.sprite = characterFaceSprite;
                return;
            }

            var faceObject = new GameObject("CharacterFace", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            faceObject.transform.SetParent(cellRect, false);
            RectTransform faceRect = (RectTransform)faceObject.transform;
            faceRect.anchorMin = new Vector2(0.5f, 0.5f);
            faceRect.anchorMax = new Vector2(0.5f, 0.5f);
            faceRect.pivot = new Vector2(0.5f, 0.5f);
            faceRect.anchoredPosition = Vector2.zero;
            faceRect.sizeDelta = new Vector2(cellSize * faceScale, cellSize * faceScale);
            Image face = faceObject.GetComponent<Image>();
            _faceOverlay = face;
            face.sprite = characterFaceSprite;
            face.preserveAspect = true;
            face.raycastTarget = false;
        }

        private void EnsureInitialized()
        {
            if (_rectTransform == null) _rectTransform = (RectTransform)transform;

            // Keep the whole piece bounding box touchable even when a 6-12 piece tray
            // scales the individual polyomino cells down to fit its slots.
            Image hitArea = GetComponent<Image>();
            if (hitArea == null) hitArea = gameObject.AddComponent<Image>();
            hitArea.color = new Color(1f, 1f, 1f, 0f);
            hitArea.raycastTarget = true;

            if (cellSize <= 0f) cellSize = 1f;
            if (cellSpacing < 0f) cellSpacing = 0f;
            faceScale = Mathf.Clamp(faceScale, 0.1f, 1f);
        }

        private void ClearChildren()
        {
            for (int i = _rectTransform.childCount - 1; i >= 0; i--)
            {
                Transform child = _rectTransform.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }
    }
}
