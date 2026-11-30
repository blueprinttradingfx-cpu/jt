using System;
using System.Collections.Generic;
using JT.Domain;
using JT.Runtime.Board;
using JT.Runtime.Pieces;
using UnityEngine;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Creates the board and tray views for an already-generated level session.
    /// Generation and session state remain outside the presentation layer.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PuzzleLevelPresenter : MonoBehaviour
    {
        [Header("Required scene references")]
        [SerializeField] private BoardView boardView;
        [SerializeField] private BoardCoordinateAdapter coordinateAdapter;
        [SerializeField] private BoardViewportFitter boardViewportFitter;
        [SerializeField] private PieceTrayLayout trayLayout;
        [SerializeField] private RectTransform trayRoot;
        [SerializeField] private PieceView piecePrefab;
        [SerializeField] private Canvas canvas;

        [Header("Original piece palette")]
        [SerializeField] private Color[] pieceColors =
        {
            new Color(1f, 0.48f, 0.16f, 1f),
            new Color(0.28f, 0.57f, 0.96f, 1f),
            new Color(0.24f, 0.82f, 0.52f, 1f),
            new Color(0.96f, 0.38f, 0.68f, 1f)
        };
        [SerializeField] private Sprite[] characterFaces;
        [SerializeField] private Color hintPieceColor = new Color(1f, 0.84f, 0.28f, 1f);

        private readonly List<PieceView> _activePieces = new List<PieceView>();
        private PuzzleSession _session;
        private PieceView _hintedPiece;

        public event Action PlacementCommitted;
        public event Action LevelCompleted;

        public void Present(PuzzleSession session)
        {
            if (session == null) throw new System.ArgumentNullException(nameof(session));
            ValidateReferences();

            ClearHint();
            ClearPreviousPieces();
            _session = session;
            boardView.Build(session.Level);
            Canvas.ForceUpdateCanvases();
            if (boardViewportFitter != null) boardViewportFitter.Fit();
            coordinateAdapter.SetBoard(boardView);

            var trayPieces = new List<PieceView>(session.Level.Pieces.Count);
            for (int i = 0; i < session.Level.Pieces.Count; i++)
            {
                PieceDefinition definition = session.Level.Pieces[i];
                PieceView view = Instantiate(piecePrefab, trayRoot, false);
                view.name = $"Piece_{definition.Id}";
                view.Build(definition, ColorFor(i));

                if (characterFaces != null && characterFaces.Length > 0)
                    view.SetCharacterFace(characterFaces[i % characterFaces.Length]);

                PieceDragController drag = view.GetComponent<PieceDragController>();
                if (drag == null) drag = view.gameObject.AddComponent<PieceDragController>();
                drag.Configure(_session, boardView, coordinateAdapter, trayRoot, canvas);
                drag.PlacementCommitted += HandlePlacementCommitted;

                _activePieces.Add(view);
                trayPieces.Add(view);
            }

            trayLayout.Arrange(trayPieces);
            boardView.RefreshOccupiedCells(session.OccupiedCells);
        }

        public void ShowHint(PiecePlacement placement)
        {
            ClearHint();
            for (int i = 0; i < _activePieces.Count; i++)
            {
                PieceView piece = _activePieces[i];
                if (piece == null || piece.PieceId != placement.PieceId) continue;
                _hintedPiece = piece;
                _hintedPiece.SetCellTint(hintPieceColor);

                var cells = new List<CellCoord>(piece.Shape.Count);
                for (int cellIndex = 0; cellIndex < piece.Shape.Count; cellIndex++)
                    cells.Add(piece.Shape.Cells[cellIndex] + placement.Translation);
                boardView.ShowHint(cells);
                return;
            }
        }

        public void ClearHint()
        {
            if (_hintedPiece != null)
            {
                int index = _activePieces.IndexOf(_hintedPiece);
                if (index >= 0) _hintedPiece.SetCellTint(ColorFor(index));
                _hintedPiece = null;
            }
            if (boardView != null) boardView.ClearPreview();
        }

        private void HandlePlacementCommitted()
        {
            ClearHint();
            PlacementCommitted?.Invoke();
            if (_session != null && _session.IsComplete)
                LevelCompleted?.Invoke();
        }

        public void SetInteractionEnabled(bool enabled)
        {
            for (int i = 0; i < _activePieces.Count; i++)
            {
                if (_activePieces[i] == null) continue;
                PieceDragController drag = _activePieces[i].GetComponent<PieceDragController>();
                if (drag != null) drag.enabled = enabled;
            }
        }

        public void RefreshBoardState()
        {
            if (_session != null)
                boardView.RefreshOccupiedCells(_session.OccupiedCells);
        }

        /// <summary>Reorders only unplaced tray pieces; committed board pieces are untouched.</summary>
        public bool ShuffleUnplacedTray()
        {
            if (_session == null || trayLayout == null) return false;
            var unplaced = new List<PieceView>();
            for (int i = 0; i < _activePieces.Count; i++)
            {
                PieceView piece = _activePieces[i];
                if (piece != null && !_session.IsPiecePlaced(piece.PieceId))
                    unplaced.Add(piece);
            }
            if (unplaced.Count < 2) return false;

            var original = new List<PieceView>(unplaced);
            for (int i = unplaced.Count - 1; i > 0; i--)
            {
                int swapIndex = UnityEngine.Random.Range(0, i + 1);
                PieceView temporary = unplaced[i];
                unplaced[i] = unplaced[swapIndex];
                unplaced[swapIndex] = temporary;
            }

            bool changed = false;
            for (int i = 0; i < unplaced.Count; i++)
                if (unplaced[i] != original[i]) { changed = true; break; }
            if (!changed)
            {
                PieceView first = unplaced[0];
                unplaced.RemoveAt(0);
                unplaced.Add(first);
            }

            trayLayout.Arrange(unplaced);
            return true;
        }


        private Color ColorFor(int index)
        {
            if (pieceColors == null || pieceColors.Length == 0) return Color.white;
            return pieceColors[index % pieceColors.Length];
        }

        private void ValidateReferences()
        {
            if (boardView == null) throw new System.InvalidOperationException("BoardView is required.");
            if (coordinateAdapter == null) throw new System.InvalidOperationException("BoardCoordinateAdapter is required.");
            if (trayLayout == null) throw new System.InvalidOperationException("PieceTrayLayout is required.");
            if (trayRoot == null) throw new System.InvalidOperationException("Piece tray RectTransform is required.");
            if (piecePrefab == null) throw new System.InvalidOperationException("PieceView prefab is required.");
            if (canvas == null) throw new System.InvalidOperationException("Canvas is required.");
        }

        private void ClearPreviousPieces()
        {
            for (int i = 0; i < _activePieces.Count; i++)
            {
                if (_activePieces[i] == null) continue;
                if (Application.isPlaying) Destroy(_activePieces[i].gameObject);
                else DestroyImmediate(_activePieces[i].gameObject);
            }
            _activePieces.Clear();


        }
    }
}
