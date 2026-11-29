using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace JT.Domain
{
    public sealed class GenerationResult
    {
        private readonly ReadOnlyCollection<PiecePlacement> _witness;

        public bool Success { get; }
        public PuzzleLevel Level { get; }
        public IReadOnlyList<PiecePlacement> Witness => _witness;
        public string FailureReason { get; }
        public SolverResult Validation { get; }

        private GenerationResult(bool success, PuzzleLevel level,
            IList<PiecePlacement> witness, string failureReason, SolverResult validation)
        {
            Success = success;
            Level = level;
            _witness = (witness == null ? new List<PiecePlacement>() :
                new List<PiecePlacement>(witness)).AsReadOnly();
            FailureReason = failureReason;
            Validation = validation;
        }

        public static GenerationResult Succeeded(PuzzleLevel level,
            IList<PiecePlacement> witness, SolverResult validation)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (witness == null) throw new ArgumentNullException(nameof(witness));
            if (validation == null) throw new ArgumentNullException(nameof(validation));
            if (validation.Status != SolverStatus.Solved)
                throw new ArgumentException("Successful generation requires a solved validation result.", nameof(validation));
            if (witness.Count != level.Pieces.Count)
                throw new ArgumentException("Witness must contain exactly one placement per piece.", nameof(witness));

            var occupied = new HashSet<CellCoord>();
            var placedIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < witness.Count; i++)
            {
                PiecePlacement placement = witness[i];
                if (string.IsNullOrEmpty(placement.PieceId) || !placedIds.Add(placement.PieceId))
                    throw new ArgumentException("Witness piece IDs must be present and unique.", nameof(witness));

                PieceDefinition piece = FindPiece(level, placement.PieceId);
                if (piece == null || !PlacementValidator.TryApply(
                    level, piece, placement.Translation, occupied))
                    throw new ArgumentException("Witness contains an unknown or invalid placement.", nameof(witness));
            }

            if (placedIds.Count != level.Pieces.Count ||
                !PlacementValidator.IsComplete(level, occupied))
                throw new ArgumentException("Witness must cover the target exactly once.", nameof(witness));

            return new GenerationResult(true, level, witness, null, validation);
        }

        public static GenerationResult Failed(string reason, SolverResult validation = null)
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("A failure reason is required.", nameof(reason));
            if (validation != null && validation.Status == SolverStatus.Solved)
                throw new ArgumentException("A failed result cannot contain solved validation.", nameof(validation));
            return new GenerationResult(false, null, null, reason, validation);
        }

        private static PieceDefinition FindPiece(PuzzleLevel level, string pieceId)
        {
            for (int i = 0; i < level.Pieces.Count; i++)
                if (string.Equals(level.Pieces[i].Id, pieceId, StringComparison.Ordinal))
                    return level.Pieces[i];
            return null;
        }
    }
}
