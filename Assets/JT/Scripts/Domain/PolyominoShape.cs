using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace JT.Domain
{
    public sealed class PolyominoShape
    {
        private readonly CellCoord[] _cells;
        private readonly ReadOnlyCollection<CellCoord> _readOnlyCells;

        public IReadOnlyList<CellCoord> Cells => _readOnlyCells;
        public int Count => _cells.Length;

        public PolyominoShape(IEnumerable<CellCoord> cells)
        {
            if (cells == null) throw new ArgumentNullException(nameof(cells));

            var unique = new HashSet<CellCoord>();
            foreach (CellCoord cell in cells)
            {
                if (!unique.Add(cell))
                    throw new ArgumentException("A shape cannot contain duplicate cells.", nameof(cells));
            }

            if (unique.Count == 0)
                throw new ArgumentException("A shape must contain at least one cell.", nameof(cells));

            _cells = new CellCoord[unique.Count];
            unique.CopyTo(_cells);
            Array.Sort(_cells);
            _readOnlyCells = Array.AsReadOnly(_cells);
        }

        public PolyominoShape Normalize()
        {
            int minX = _cells[0].X;
            int minY = _cells[0].Y;

            for (int i = 1; i < _cells.Length; i++)
            {
                if (_cells[i].X < minX) minX = _cells[i].X;
                if (_cells[i].Y < minY) minY = _cells[i].Y;
            }

            var normalized = new CellCoord[_cells.Length];
            for (int i = 0; i < _cells.Length; i++)
                normalized[i] = new CellCoord(_cells[i].X - minX, _cells[i].Y - minY);

            return new PolyominoShape(normalized);
        }

        public bool Contains(CellCoord cell)
        {
            for (int i = 0; i < _cells.Length; i++)
                if (_cells[i] == cell) return true;
            return false;
        }

        public CellCoord[] CopyCells()
        {
            var copy = new CellCoord[_cells.Length];
            Array.Copy(_cells, copy, _cells.Length);
            return copy;
        }
    }
}
