using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace JT.Domain
{
    public sealed class PuzzleLevel
    {
        private readonly HashSet<CellCoord> _targetCells;
        private readonly ReadOnlyCollection<PieceDefinition> _pieces;

        public int Seed { get; }
        public int GeneratorVersion { get; }
        public IReadOnlyCollection<CellCoord> TargetCells => new ReadOnlyCollection<CellCoord>(CopyTargetCells());
        public IReadOnlyList<PieceDefinition> Pieces => _pieces;
        public int TargetCellCount => _targetCells.Count;

        public PuzzleLevel(int seed, int generatorVersion,
            IEnumerable<CellCoord> targetCells, IEnumerable<PieceDefinition> pieces)
        {
            if (targetCells == null) throw new ArgumentNullException(nameof(targetCells));
            if (pieces == null) throw new ArgumentNullException(nameof(pieces));
            if (generatorVersion <= 0) throw new ArgumentOutOfRangeException(nameof(generatorVersion));

            _targetCells = new HashSet<CellCoord>(targetCells);
            if (_targetCells.Count == 0)
                throw new ArgumentException("Target must contain at least one cell.", nameof(targetCells));

            var pieceList = new List<PieceDefinition>(pieces);
            if (pieceList.Count == 0)
                throw new ArgumentException("A level must contain at least one piece.", nameof(pieces));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            int pieceCellCount = 0;
            for (int i = 0; i < pieceList.Count; i++)
            {
                if (pieceList[i] == null)
                    throw new ArgumentException("Piece definitions cannot contain null.", nameof(pieces));
                if (!ids.Add(pieceList[i].Id))
                    throw new ArgumentException("Piece IDs must be unique.", nameof(pieces));
                pieceCellCount += pieceList[i].Shape.Count;
            }

            if (pieceCellCount != _targetCells.Count)
                throw new ArgumentException("Total piece area must equal target area.", nameof(pieces));

            Seed = seed;
            GeneratorVersion = generatorVersion;
            _pieces = pieceList.AsReadOnly();
        }

        public bool IsTargetCell(CellCoord cell) => _targetCells.Contains(cell);

        public CellCoord[] CopyTargetCells()
        {
            var copy = new CellCoord[_targetCells.Count];
            _targetCells.CopyTo(copy);
            Array.Sort(copy);
            return copy;
        }
    }
}
