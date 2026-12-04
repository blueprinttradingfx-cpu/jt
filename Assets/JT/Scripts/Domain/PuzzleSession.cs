using System;
using System.Collections.Generic;

namespace JT.Domain
{
    /// <summary>
    /// Owns the committed state for one play-through of a generated level.
    /// Contains no Unity dependencies and is the authoritative placement state.
    /// </summary>
    public sealed class PuzzleSession
    {
        private readonly PuzzleLevel _level;
        private readonly Dictionary<string, PiecePlacement> _placements;
        private readonly HashSet<CellCoord> _occupiedCells;

        public PuzzleLevel Level => _level;
        public int PlacedPieceCount => _placements.Count;
        public bool IsComplete => PlacementValidator.IsComplete(_level, _occupiedCells);

        public IReadOnlyCollection<CellCoord> OccupiedCells
        {
            get
            {
                var copy = new CellCoord[_occupiedCells.Count];
                _occupiedCells.CopyTo(copy);
                Array.Sort(copy);
                return Array.AsReadOnly(copy);
            }
        }

        public IReadOnlyCollection<PiecePlacement> Placements
        {
            get
            {
                var copy = new List<PiecePlacement>(_placements.Values);
                copy.Sort((left, right) => string.CompareOrdinal(left.PieceId, right.PieceId));
                return copy.AsReadOnly();
            }
        }

        public PuzzleSession(PuzzleLevel level)
        {
            _level = level ?? throw new ArgumentNullException(nameof(level));
            _placements = new Dictionary<string, PiecePlacement>(StringComparer.Ordinal);
            _occupiedCells = new HashSet<CellCoord>();
        }

        /// <summary>
        /// Clears committed placements while retaining the same level definition.
        /// Safe to call on an already-empty session.
        /// </summary>
        public void Reset()
        {
            _placements.Clear();
            _occupiedCells.Clear();
        }

        public bool IsPiecePlaced(string pieceId)
        {
            if (pieceId == null) return false;
            return _placements.ContainsKey(pieceId);
        }

        public bool TryGetPlacement(string pieceId, out PiecePlacement placement)
        {
            if (string.IsNullOrEmpty(pieceId))
            {
                placement = default(PiecePlacement);
                return false;
            }
            return _placements.TryGetValue(pieceId, out placement);
        }

        /// <summary>Removes a committed piece so it can be repositioned.</summary>
        public bool RemovePlacement(string pieceId)
        {
            if (string.IsNullOrEmpty(pieceId) || !_placements.TryGetValue(pieceId, out PiecePlacement placement))
                return false;

            PieceDefinition piece = FindPiece(pieceId);
            if (piece == null) return false;
            for (int i = 0; i < piece.Shape.Count; i++)
                _occupiedCells.Remove(piece.Shape.Cells[i] + placement.Translation);

            _placements.Remove(pieceId);
            return true;
        }

        public bool TryGetPlacement(string pieceId, out PiecePlacement placement)
        {
            if (pieceId == null)
            {
                placement = default(PiecePlacement);
                return false;
            }

            return _placements.TryGetValue(pieceId, out placement);
        }

        /// <summary>
        /// Validates a prospective placement without changing committed session state.
        /// Use this for drag previews; TryPlace repeats validation at commit time.
        /// </summary>
        public PlacementValidity PreviewPlacement(string pieceId, CellCoord translation)
        {
            PieceDefinition piece = FindPiece(pieceId);
            if (piece == null) return PlacementValidity.UnknownPiece;
            if (_placements.ContainsKey(piece.Id)) return PlacementValidity.AlreadyPlaced;

            return PlacementValidator.Validate(_level, piece, translation, _occupiedCells);
        }

        public PlacementValidity TryPlace(string pieceId, CellCoord translation)
        {
            PlacementValidity validity = PreviewPlacement(pieceId, translation);
            if (validity != PlacementValidity.Valid) return validity;

            PieceDefinition piece = FindPiece(pieceId);
            // Validation completes before either collection is mutated.
            for (int i = 0; i < piece.Shape.Count; i++)
                _occupiedCells.Add(piece.Shape.Cells[i] + translation);

            _placements.Add(piece.Id, new PiecePlacement(piece.Id, translation));
            return PlacementValidity.Valid;
        }

        private PieceDefinition FindPiece(string pieceId)
        {
            if (string.IsNullOrEmpty(pieceId)) return null;

            for (int i = 0; i < _level.Pieces.Count; i++)
            {
                PieceDefinition piece = _level.Pieces[i];
                if (string.Equals(piece.Id, pieceId, StringComparison.Ordinal))
                    return piece;
            }

            return null;
        }
    }
}
