using System;
using System.Collections.Generic;

namespace JT.Domain
{
    public enum PlacementValidity
    {
        Valid,
        UnknownPiece,
        AlreadyPlaced,
        OutOfTarget,
        Overlap
    }

    public static class PlacementValidator
    {
        public static PlacementValidity Validate(PuzzleLevel level, PieceDefinition piece,
            CellCoord translation, ISet<CellCoord> occupied)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (piece == null) throw new ArgumentNullException(nameof(piece));
            if (occupied == null) throw new ArgumentNullException(nameof(occupied));

            bool found = false;
            for (int i = 0; i < level.Pieces.Count; i++)
                if (ReferenceEquals(level.Pieces[i], piece)) { found = true; break; }
            if (!found) return PlacementValidity.UnknownPiece;

            for (int i = 0; i < piece.Shape.Cells.Count; i++)
            {
                if (!piece.Shape.Cells[i].TryTranslate(translation.X, translation.Y, out CellCoord destination))
                    return PlacementValidity.OutOfTarget;
                if (!level.IsTargetCell(destination)) return PlacementValidity.OutOfTarget;
                if (occupied.Contains(destination)) return PlacementValidity.Overlap;
            }

            return PlacementValidity.Valid;
        }

        public static bool IsComplete(PuzzleLevel level, ISet<CellCoord> occupied)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (occupied == null) throw new ArgumentNullException(nameof(occupied));
            if (occupied.Count != level.TargetCellCount) return false;

            CellCoord[] target = level.CopyTargetCells();
            for (int i = 0; i < target.Length; i++)
                if (!occupied.Contains(target[i])) return false;
            return true;
        }

        public static bool TryApply(PuzzleLevel level, PieceDefinition piece,
            CellCoord translation, ISet<CellCoord> occupied)
        {
            if (Validate(level, piece, translation, occupied) != PlacementValidity.Valid)
                return false;

            for (int i = 0; i < piece.Shape.Cells.Count; i++)
                occupied.Add(piece.Shape.Cells[i] + translation);
            return true;
        }
    }
}
