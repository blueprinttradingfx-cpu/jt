using System;
using System.Collections.Generic;

namespace JT.Domain
{
    public sealed class PuzzleSolver
    {
        public SolverResult Solve(PuzzleLevel level, int nodeBudget)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (nodeBudget <= 0) throw new ArgumentOutOfRangeException(nameof(nodeBudget));

            CellCoord[] targetCells = level.CopyTargetCells();
            var target = new HashSet<CellCoord>(targetCells);
            var occupied = new HashSet<CellCoord>();
            var placements = new PiecePlacement[level.Pieces.Count];
            int explored = 0;
            bool budgetExceeded = false;

            bool Search(int pieceIndex)
            {
                if (pieceIndex == level.Pieces.Count)
                    return occupied.Count == target.Count;

                PieceDefinition piece = level.Pieces[pieceIndex];
                var triedTranslations = new HashSet<CellCoord>();

                for (int targetIndex = 0; targetIndex < targetCells.Length; targetIndex++)
                {
                    CellCoord anchor = targetCells[targetIndex];
                    for (int shapeIndex = 0; shapeIndex < piece.Shape.Count; shapeIndex++)
                    {
                        CellCoord translation = anchor - piece.Shape.Cells[shapeIndex];
                        if (!triedTranslations.Add(translation)) continue;

                        if (explored >= nodeBudget)
                        {
                            budgetExceeded = true;
                            return false;
                        }
                        explored++;

                        bool valid = true;
                        for (int cellIndex = 0; cellIndex < piece.Shape.Count; cellIndex++)
                        {
                            CellCoord destination = piece.Shape.Cells[cellIndex] + translation;
                            if (!target.Contains(destination) || occupied.Contains(destination))
                            {
                                valid = false;
                                break;
                            }
                        }
                        if (!valid) continue;

                        for (int cellIndex = 0; cellIndex < piece.Shape.Count; cellIndex++)
                            occupied.Add(piece.Shape.Cells[cellIndex] + translation);

                        placements[pieceIndex] = new PiecePlacement(piece.Id, translation);
                        if (Search(pieceIndex + 1)) return true;

                        for (int cellIndex = 0; cellIndex < piece.Shape.Count; cellIndex++)
                            occupied.Remove(piece.Shape.Cells[cellIndex] + translation);

                        if (budgetExceeded) return false;
                    }
                }

                return false;
            }

            bool solved = Search(0);
            if (solved)
                return new SolverResult(SolverStatus.Solved, explored, new List<PiecePlacement>(placements));
            return new SolverResult(budgetExceeded ? SolverStatus.BudgetExceeded : SolverStatus.Unsolvable,
                explored, null);
        }
    }
}
