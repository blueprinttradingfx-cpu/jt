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
