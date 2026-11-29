using System;

namespace JT.Domain
{
    public sealed class PieceDefinition
    {
        public string Id { get; }
        public PolyominoShape Shape { get; }

        public PieceDefinition(string id, PolyominoShape shape)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Piece ID is required.", nameof(id));
            Id = id;
            Shape = shape ?? throw new ArgumentNullException(nameof(shape));
        }
    }
}
