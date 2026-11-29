namespace JT.Domain
{
    public readonly struct PiecePlacement
    {
        public string PieceId { get; }
        public CellCoord Translation { get; }

        public PiecePlacement(string pieceId, CellCoord translation)
        {
            PieceId = pieceId;
            Translation = translation;
        }
    }
}
