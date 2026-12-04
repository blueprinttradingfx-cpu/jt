using System;
using System.Collections.Generic;

namespace JT.Domain
{
    public enum PartialHintKind
    {
        /// <summary>Every piece is already placed.</summary>
        Complete,
        /// <summary>The current placements can still be completed; <see cref="PartialHint.Placement"/> is the next move.</summary>
        Place,
        /// <summary>The current placements cannot be completed; <see cref="PartialHint.Placement"/> is a placed piece in the way.</summary>
        Blocked,
        /// <summary>Neither answer was found within the node budget.</summary>
        Unknown
    }

    public readonly struct PartialHint
    {
        public PartialHintKind Kind { get; }
        public PiecePlacement Placement { get; }

        public PartialHint(PartialHintKind kind, PiecePlacement placement)
        {
            Kind = kind;
            Placement = placement;
        }
    }

    /// <summary>
    /// Hints computed from the board as it is now, not from the generator's witness: a correct hint for any
    /// partial placement, and the piece to move when the placements cannot be completed. Plain C#.
    /// </summary>
    public static class PartialHintSolver
    {
        public static PartialHint Find(PuzzleLevel level, IEnumerable<PiecePlacement> placed, int nodeBudget)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (placed == null) throw new ArgumentNullException(nameof(placed));

            var placedList = new List<PiecePlacement>(placed);
            var defs = new Dictionary<string, PieceDefinition>(StringComparer.Ordinal);
            for (int i = 0; i < level.Pieces.Count; i++) defs[level.Pieces[i].Id] = level.Pieces[i];

            if (placedList.Count >= level.Pieces.Count) return new PartialHint(PartialHintKind.Complete, default);

            bool budgetHit;
            PiecePlacement next;
            if (TrySolveRest(level, defs, placedList, -1, nodeBudget, out next, out budgetHit))
                return new PartialHint(PartialHintKind.Place, next);

            if (budgetHit) return new PartialHint(PartialHintKind.Unknown, default);

            // Blocked: find a placed piece whose removal makes the rest solvable.
            for (int skip = placedList.Count - 1; skip >= 0; skip--)
            {
                if (TrySolveRest(level, defs, placedList, skip, nodeBudget, out _, out _))
                    return new PartialHint(PartialHintKind.Blocked, placedList[skip]);
            }

            return new PartialHint(PartialHintKind.Unknown, default);
        }

        // Solves the target minus every placed piece except `skipIndex` (-1 keeps all of them).
        private static bool TrySolveRest(PuzzleLevel level, Dictionary<string, PieceDefinition> defs,
            List<PiecePlacement> placed, int skipIndex, int nodeBudget, out PiecePlacement next, out bool budgetHit)
        {
            next = default;
            budgetHit = false;

            var remaining = new HashSet<CellCoord>(level.CopyTargetCells());
            var fixedIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < placed.Count; i++)
            {
                if (i == skipIndex) continue;
                if (!defs.TryGetValue(placed[i].PieceId, out PieceDefinition def)) return false;
                fixedIds.Add(def.Id);
                for (int c = 0; c < def.Shape.Count; c++)
                {
                    // A placed piece off the target or on another piece can never be part of a solution.
                    if (!remaining.Remove(def.Shape.Cells[c] + placed[i].Translation)) return false;
                }
            }

            var open = new List<PieceDefinition>();
            for (int i = 0; i < level.Pieces.Count; i++)
                if (!fixedIds.Contains(level.Pieces[i].Id)) open.Add(level.Pieces[i]);
            if (open.Count == 0 || remaining.Count == 0) return false;

            PuzzleLevel sub;
            try { sub = new PuzzleLevel(level.Seed, level.GeneratorVersion, remaining, open); }
            catch (ArgumentException) { return false; }

            SolverResult result = new PuzzleSolver().Solve(sub, nodeBudget);
            budgetHit = result.Status == SolverStatus.BudgetExceeded;
            if (!result.IsSolved || result.Placements.Count == 0) return false;
            next = result.Placements[0];
            return true;
        }
    }
}
