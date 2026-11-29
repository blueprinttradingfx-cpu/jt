using System;

namespace JT.Domain
{
    public readonly struct CellCoord : IEquatable<CellCoord>, IComparable<CellCoord>
    {
        public int X { get; }
        public int Y { get; }

        public CellCoord(int x, int y)
        {
            X = x;
            Y = y;
        }

        public CellCoord Translate(int x, int y) => new CellCoord(X + x, Y + y);

        /// <summary>
        /// Attempts a translation without allowing signed integer overflow to wrap
        /// a coordinate to the opposite side of the grid.
        /// </summary>
        public bool TryTranslate(int x, int y, out CellCoord translated)
        {
            long translatedX = (long)X + x;
            long translatedY = (long)Y + y;
            if (translatedX < int.MinValue || translatedX > int.MaxValue ||
                translatedY < int.MinValue || translatedY > int.MaxValue)
            {
                translated = default(CellCoord);
                return false;
            }

            translated = new CellCoord((int)translatedX, (int)translatedY);
            return true;
        }

        public bool Equals(CellCoord other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is CellCoord other && Equals(other);
        public override int GetHashCode() => unchecked((X * 397) ^ Y);

        public int CompareTo(CellCoord other)
        {
            int yComparison = Y.CompareTo(other.Y);
            return yComparison != 0 ? yComparison : X.CompareTo(other.X);
        }

        public static bool operator ==(CellCoord left, CellCoord right) => left.Equals(right);
        public static bool operator !=(CellCoord left, CellCoord right) => !left.Equals(right);
        public static CellCoord operator +(CellCoord left, CellCoord right) =>
            new CellCoord(left.X + right.X, left.Y + right.Y);
        public static CellCoord operator -(CellCoord left, CellCoord right) =>
            new CellCoord(left.X - right.X, left.Y - right.Y);

        public override string ToString() => $"({X},{Y})";
    }
}
