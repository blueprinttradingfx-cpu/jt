using System;
using System.Collections.Generic;
using JT.Domain;
using JT.Runtime.Board;
using JT.Runtime.Pieces;
using JT.Runtime.Presentation;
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
        [Tooltip("Colour pieces with the cozy cat coats (orange, brown, gray, black, calico, cream) instead of the colours below.")]
        [SerializeField] private bool useCozyCats = true;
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
        private readonly List<PieceDragController> _placementOrder = new List<PieceDragController>();
        private PuzzleSession _session;
        private HardModeSession _hardSession;
        private PieceView _hintedPiece;

        public event Action PlacementCommitted;
        public event Action PlacementRemoved;
        public event Action LevelCompleted;

        public void Present(PuzzleSession session)
        {
            if (session == null) throw new System.ArgumentNullException(nameof(session));
            ValidateReferences();

            ClearHint();
            ClearPreviousPieces();
            _session = session;
            _hardSession = null;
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
                view.Build(definition, ColorFor(i), i);

                if (characterFaces != null && characterFaces.Length > 0)
                    view.SetCharacterFace(characterFaces[i % characterFaces.Length]);

                PieceDragController drag = view.GetComponent<PieceDragController>();
                if (drag == null) drag = view.gameObject.AddComponent<PieceDragController>();
                drag.Configure(_session, boardView, coordinateAdapter, trayRoot, canvas);
                drag.PlacementCommitted += HandlePlacementCommitted;
                drag.PlacementRemoved += HandlePlacementRemoved;
                drag.Committed += HandlePieceCommitted;

                _activePieces.Add(view);
                trayPieces.Add(view);
            }

            trayLayout.Arrange(trayPieces);
            for (int i = 0; i < trayPieces.Count; i++)
            {
                PieceDragController drag = trayPieces[i] != null
                    ? trayPieces[i].GetComponent<PieceDragController>()
                    : null;
                if (drag != null) drag.CaptureTrayOrigin();
            }
            RestoreSavedPieceViews(session.Placements);
            boardView.RefreshOccupiedCells(session.OccupiedCells);
            GameplayFeedback.RaiseLevelPresented();
        }

        public void Present(HardModeSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            ValidateReferences();

            ClearHint();
            ClearPreviousPieces();
            _session = null;
            _hardSession = session;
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
                view.Build(definition, ColorFor(i), i);

                if (characterFaces != null && characterFaces.Length > 0)
                    view.SetCharacterFace(characterFaces[i % characterFaces.Length]);

                PieceDragController drag = view.GetComponent<PieceDragController>();
                if (drag == null) drag = view.gameObject.AddComponent<PieceDragController>();
                drag.Configure(_hardSession, boardView, coordinateAdapter, trayRoot, canvas);
                drag.PlacementCommitted += HandlePlacementCommitted;
                drag.PlacementRemoved += HandlePlacementRemoved;
                drag.Committed += HandlePieceCommitted;

                _activePieces.Add(view);
                trayPieces.Add(view);
            }

            trayLayout.Arrange(trayPieces);
            for (int i = 0; i < trayPieces.Count; i++)
            {
                PieceDragController drag = trayPieces[i] != null
                    ? trayPieces[i].GetComponent<PieceDragController>()
                    : null;
                if (drag != null) drag.CaptureTrayOrigin();
            }
            RestoreSavedPieceViews(session.Placements);
            boardView.RefreshHardState(session);
            GameplayFeedback.RaiseLevelPresented();
        }

        private void RestoreSavedPieceViews(IReadOnlyCollection<PiecePlacement> placements)
        {
            if (placements == null || placements.Count == 0) return;

            foreach (PiecePlacement placement in placements)
            {
                for (int pieceIndex = 0; pieceIndex < _activePieces.Count; pieceIndex++)
                {
                    PieceView piece = _activePieces[pieceIndex];
                    if (piece == null || piece.PieceId != placement.PieceId) continue;

                    PieceDragController drag = piece.GetComponent<PieceDragController>();
                    if (drag != null && drag.RestoreExistingPlacement(placement))
                        _placementOrder.Add(drag);
                    break;
                }
            }
        }

        /// <summary>Auto-places one validated witness placement using its live PieceDragController.</summary>
        public bool TryAutoPlace(PiecePlacement placement, out PlacementValidity validity)
        {
            validity = PlacementValidity.OutOfTarget;
            for (int i = 0; i < _activePieces.Count; i++)
            {
                PieceView piece = _activePieces[i];
                if (piece == null || piece.PieceId != placement.PieceId) continue;
                PieceDragController drag = piece.GetComponent<PieceDragController>();
                return drag != null && drag.TryAutoPlace(placement.Translation, out validity);
            }
            return false;
        }
        public bool CanShowHint(PiecePlacement placement)
        {
            for (int i = 0; i < _activePieces.Count; i++)
            {
                PieceView piece = _activePieces[i];
                if (piece != null && piece.PieceId == placement.PieceId)
                    return piece.Shape != null && piece.Shape.Count > 0 && boardView != null;
            }
            return false;
        }

        /// <summary>The board cells a piece would cover at the given placement, or null if the piece is unknown.</summary>
        public List<CellCoord> CellsFor(PiecePlacement placement)
        {
            for (int i = 0; i < _activePieces.Count; i++)
            {
                PieceView piece = _activePieces[i];
                if (piece == null || piece.PieceId != placement.PieceId || piece.Shape == null) continue;
                var cells = new List<CellCoord>(piece.Shape.Count);
                for (int c = 0; c < piece.Shape.Count; c++)
                    cells.Add(piece.Shape.Cells[c] + placement.Translation);
                return cells;
            }
            return null;
        }

        /// <summary>Highlights a piece that is already on the board in the wrong place.</summary>
        public bool ShowMisplacedHint(PiecePlacement placed)
        {
            List<CellCoord> cells = CellsFor(placed);
            if (cells == null || boardView == null) return false;
            ClearHint();
            for (int i = 0; i < _activePieces.Count; i++)
            {
                PieceView piece = _activePieces[i];
                if (piece == null || piece.PieceId != placed.PieceId) continue;
                _alertCat = piece.GetComponent<JT.Runtime.Presentation.CatPieceView>();
                if (_alertCat != null) _alertCat.SetAlert(true);
                break;
            }
            boardView.ShowHint(cells);
            GameplayFeedback.RaiseHintShown();
            return true;
        }

        private JT.Runtime.Presentation.CatPieceView _alertCat;

        public bool ShowHint(PiecePlacement placement)
        {
            if (!CanShowHint(placement)) return false;
            ClearHint();
            for (int i = 0; i < _activePieces.Count; i++)
            {
                PieceView piece = _activePieces[i];
                if (piece == null || piece.PieceId != placement.PieceId) continue;
                _hintedPiece = piece;
                _hintedPiece.SetCellTint(useCozyCats ? new Color(0.24f, 0.86f, 0.5f, 1f) : hintPieceColor);
                var cells = new List<CellCoord>(piece.Shape.Count);
                for (int cellIndex = 0; cellIndex < piece.Shape.Count; cellIndex++)
                    cells.Add(piece.Shape.Cells[cellIndex] + placement.Translation);
                boardView.ShowHint(cells);
                GameplayFeedback.RaiseHintShown();
                return true;
            }
            return false;
        }

        public void ClearHint()
        {
            if (_alertCat != null) { _alertCat.SetAlert(false); _alertCat = null; }
            if (_hintedPiece != null)
            {
                int index = _activePieces.IndexOf(_hintedPiece);
                if (index >= 0) _hintedPiece.SetCellTint(ColorFor(index));
                _hintedPiece = null;
            }
            if (boardView != null) boardView.ClearPreview();
        }

        private void HandlePieceCommitted(PieceDragController drag)
        {
            if (drag != null) _placementOrder.Remove(drag);
            if (drag != null) _placementOrder.Add(drag);
        }

        private bool LevelComplete =>
            (_session != null && _session.IsComplete) || (_hardSession != null && _hardSession.IsComplete);

        /// <summary>True when a piece placed this round can be taken back.</summary>
        public bool CanUndo => _placementOrder.Count > 0 && !LevelComplete;

        /// <summary>Takes the most recently placed cat back to its tray tile and rolls the session back.</summary>
        public bool UndoLastPlacement()
        {
            if (!CanUndo) return false;
            PieceDragController drag = _placementOrder[_placementOrder.Count - 1];
            if (drag == null) { _placementOrder.RemoveAt(_placementOrder.Count - 1); return false; }
            string undoneId = drag.PieceId;

            ClearHint();
            if (!drag.UndoPlacement()) return false;
            _placementOrder.RemoveAt(_placementOrder.Count - 1);

            // The domain sessions have no remove, so rebuild them without the undone piece.
            if (_hardSession != null)
            {
                var keep = new List<PiecePlacement>(_hardSession.Placements);
                _hardSession.Reset();
                for (int i = 0; i < keep.Count; i++)
                    if (keep[i].PieceId != undoneId) _hardSession.TryPlace(keep[i].PieceId, keep[i].Translation);
            }
            else if (_session != null)
            {
                var keep = new List<PiecePlacement>(_session.Placements);
                _session.Reset();
                for (int i = 0; i < keep.Count; i++)
                    if (keep[i].PieceId != undoneId) _session.TryPlace(keep[i].PieceId, keep[i].Translation);
            }

            RefreshBoardState();
            GameplayFeedback.RaisePlacementUndone();
            return true;
        }

        private void HandlePlacementRemoved()
        {
            ClearHint();
            GameplayFeedback.RaisePlacementUndone();
            RaisePlacementRemoved();
        }

        private void HandlePlacementCommitted()
        {
            ClearHint();
            RaisePlacementCommitted();
            if ((_session != null && _session.IsComplete) ||
                (_hardSession != null && _hardSession.IsComplete))
                RaiseLevelCompleted();
        }

        private void RaisePlacementCommitted()
        {
            InvokeListeners(PlacementCommitted);
        }

        private void RaisePlacementRemoved()
        {
            InvokeListeners(PlacementRemoved);
        }

        private void RaiseLevelCompleted()
        {
            InvokeListeners(LevelCompleted);
        }

        private void InvokeListeners(Action listeners)
        {
            if (listeners == null) return;
            foreach (Action listener in listeners.GetInvocationList())
            {
                try
                {
                    listener();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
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
            if (_hardSession != null)
                boardView.RefreshHardState(_hardSession);
            else if (_session != null)
                boardView.RefreshOccupiedCells(_session.OccupiedCells);
        }

        private Color ColorFor(int index)
        {
            if (useCozyCats) return CozyPalette.Fur(index).Body;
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
            _placementOrder.Clear();


        }
    }
}
