using System;

namespace JT.Domain
{
    public sealed class PuzzleGenerationSettings
    {
        public int MinimumPieces { get; }
        public int MaximumPieces { get; }
        public int MinimumCellsPerPiece { get; }
        public int MaximumCellsPerPiece { get; }
        public int BoardWidth { get; }
        public int BoardHeight { get; }
        public int GenerationAttemptBudget { get; }
        public int SolverNodeBudget { get; }

        public PuzzleGenerationSettings(int minimumPieces = 4, int maximumPieces = 12,
            int minimumCellsPerPiece = 2, int maximumCellsPerPiece = 4,
            int boardWidth = 6, int boardHeight = 6,
            int generationAttemptBudget = 40, int solverNodeBudget = 100000)
        {
            if (minimumPieces < 1 || maximumPieces < minimumPieces)
                throw new ArgumentOutOfRangeException(nameof(minimumPieces));
            if (minimumCellsPerPiece < 1 || maximumCellsPerPiece < minimumCellsPerPiece)
                throw new ArgumentOutOfRangeException(nameof(minimumCellsPerPiece));
            if (boardWidth < maximumCellsPerPiece || boardHeight < maximumCellsPerPiece)
                throw new ArgumentOutOfRangeException(nameof(boardWidth));
            if (generationAttemptBudget < 1) throw new ArgumentOutOfRangeException(nameof(generationAttemptBudget));
            if (solverNodeBudget < 1) throw new ArgumentOutOfRangeException(nameof(solverNodeBudget));

            MinimumPieces = minimumPieces;
            MaximumPieces = maximumPieces;
            MinimumCellsPerPiece = minimumCellsPerPiece;
            MaximumCellsPerPiece = maximumCellsPerPiece;
            BoardWidth = boardWidth;
            BoardHeight = boardHeight;
            GenerationAttemptBudget = generationAttemptBudget;
            SolverNodeBudget = solverNodeBudget;
        }
    }
}
