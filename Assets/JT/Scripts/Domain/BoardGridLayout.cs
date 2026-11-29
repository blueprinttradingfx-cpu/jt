using System;

namespace JT.Domain
{
    /// <summary>
    /// Converts between continuous board-local coordinates and integer cells.
    /// The local origin is the center of cell (0, 0); positive X points right
    /// and positive Y points up. Half-cell ties round toward positive infinity.
    /// </summary>
    public sealed class BoardGridLayout
    {
        public double OriginX { get; }
        public double OriginY { get; }
        public double CellSize { get; }
        public double CellSpacing { get; }
        public double CellPitch => CellSize + CellSpacing;

        public BoardGridLayout(
            double originX,
            double originY,
            double cellSize,
            double cellSpacing)
        {
            if (IsInvalid(originX))
                throw new ArgumentOutOfRangeException(nameof(originX), "Origin must be finite.");
            if (IsInvalid(originY))
                throw new ArgumentOutOfRangeException(nameof(originY), "Origin must be finite.");
            if (IsInvalid(cellSize) || cellSize <= 0d)
                throw new ArgumentOutOfRangeException(nameof(cellSize), "Cell size must be finite and greater than zero.");
            if (IsInvalid(cellSpacing) || cellSpacing < 0d)
                throw new ArgumentOutOfRangeException(nameof(cellSpacing), "Cell spacing must be finite and non-negative.");
            if (IsInvalid(cellSize + cellSpacing))
                throw new ArgumentOutOfRangeException(nameof(cellSpacing), "Cell pitch must be finite.");

            OriginX = originX;
            OriginY = originY;
            CellSize = cellSize;
            CellSpacing = cellSpacing;
        }

        /// <summary>Returns the local-space center of the requested cell.</summary>
        public BoardPoint GetCellCenter(CellCoord cell)
        {
            double pitch = CellPitch;
            return new BoardPoint(
                OriginX + (cell.X * pitch),
                OriginY + (cell.Y * pitch));
        }

        /// <summary>
        /// Maps a local-space point to the nearest cell center.
        /// Returns false for NaN, infinity, or values outside the integer grid range.
        /// </summary>
        public bool TryLocalToCell(double localX, double localY, out CellCoord cell)
        {
            cell = default(CellCoord);
            if (IsInvalid(localX) || IsInvalid(localY))
                return false;

            double gridX = (localX - OriginX) / CellPitch;
            double gridY = (localY - OriginY) / CellPitch;
            if (!TryRoundToCell(gridX, out int x) || !TryRoundToCell(gridY, out int y))
                return false;

            cell = new CellCoord(x, y);
            return true;
        }

        private static bool TryRoundToCell(double value, out int result)
        {
            result = 0;
            if (IsInvalid(value))
                return false;

            // Explicit tie rule: floor(v + 0.5), including negative half values.
            double rounded = Math.Floor(value + 0.5d);
            if (rounded < int.MinValue || rounded > int.MaxValue)
                return false;

            result = (int)rounded;
            return true;
        }

        private static bool IsInvalid(double value) =>
            double.IsNaN(value) || double.IsInfinity(value);
    }

    /// <summary>A small Unity-independent 2D point using double precision.</summary>
    public readonly struct BoardPoint : IEquatable<BoardPoint>
    {
        public double X { get; }
        public double Y { get; }

        public BoardPoint(double x, double y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(BoardPoint other) => X.Equals(other.X) && Y.Equals(other.Y);
        public override bool Equals(object obj) => obj is BoardPoint other && Equals(other);
        public override int GetHashCode() => unchecked((X.GetHashCode() * 397) ^ Y.GetHashCode());
        public static bool operator ==(BoardPoint left, BoardPoint right) => left.Equals(right);
        public static bool operator !=(BoardPoint left, BoardPoint right) => !left.Equals(right);
        public override string ToString() => $"({X},{Y})";
    }
}
