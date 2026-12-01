using System;
using System.Collections.Generic;

namespace JT.Domain
{
    public sealed class PuzzleGenerator
    {
        // Bump when generation output can change. Daily seed namespace/settings must
        // be bumped in lockstep to invalidate incompatible saved Daily snapshots.
        public const int CurrentGeneratorVersion = 1;
        private const int PlacementAttemptsPerPiece = 160;

        public GenerationResult Generate(int seed, PuzzleGenerationSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            var random = new DeterministicRandom(seed);
            var solver = new PuzzleSolver();

            for (int generationAttempt = 0;
                generationAttempt < settings.GenerationAttemptBudget;
                generationAttempt++)
            {
                int pieceCount = settings.MinimumPieces +
                    random.NextInt(settings.MaximumPieces - settings.MinimumPieces + 1);
                var pieces = new List<PieceDefinition>(pieceCount);
                var witness = new List<PiecePlacement>(pieceCount);
                var target = new HashSet<CellCoord>();
                bool failed = false;

                for (int pieceIndex = 0; pieceIndex < pieceCount; pieceIndex++)
                {
                    int desiredCells = settings.MinimumCellsPerPiece +
                        random.NextInt(settings.MaximumCellsPerPiece - settings.MinimumCellsPerPiece + 1);
                    PolyominoShape shape = CreateRandomShape(desiredCells, ref random).Normalize();
                    if (!FitsBoard(shape, settings.BoardWidth, settings.BoardHeight))
                    {
                        failed = true;
                        break;
                    }

                    CellCoord translation;
                    if (pieceIndex == 0)
                    {
                        translation = new CellCoord(0, 0);
                    }
                    else if (!TryFindTouchingPlacement(shape, target, settings, ref random, out translation))
                    {
                        failed = true;
                        break;
                    }

                    var piece = new PieceDefinition("piece-" + pieceIndex, shape);
                    pieces.Add(piece);
                    witness.Add(new PiecePlacement(piece.Id, translation));

                    for (int cellIndex = 0; cellIndex < shape.Count; cellIndex++)
                        target.Add(shape.Cells[cellIndex] + translation);
                }

                if (failed) continue;

                var level = new PuzzleLevel(seed, CurrentGeneratorVersion, target, pieces);
                SolverResult validation = solver.Solve(level, settings.SolverNodeBudget);
                if (validation.Status == SolverStatus.Solved)
                    return GenerationResult.Succeeded(level, witness, validation);
            }

            return GenerationResult.Failed(
                "Generation attempt budget exhausted before a solver-validated level was found.");
        }

        private static PolyominoShape CreateRandomShape(int cellCount, ref DeterministicRandom random)
        {
            var cells = new List<CellCoord> { new CellCoord(0, 0) };
            var occupied = new HashSet<CellCoord>(cells);
            while (cells.Count < cellCount)
            {
                bool added = false;
                for (int attempt = 0; attempt < 64 && !added; attempt++)
                {
                    CellCoord parent = cells[random.NextInt(cells.Count)];
                    CellCoord candidate = parent + RandomDirection(ref random);
                    if (occupied.Add(candidate))
                    {
                        cells.Add(candidate);
                        added = true;
                    }
                }

                if (added) continue;

                for (int i = 0; i < cells.Count && !added; i++)
                {
                    for (int direction = 0; direction < 4; direction++)
                    {
                        CellCoord candidate = cells[i] + DirectionAt(direction);
                        if (occupied.Add(candidate))
                        {
                            cells.Add(candidate);
                            added = true;
                            break;
                        }
                    }
                }
            }

            return new PolyominoShape(cells);
        }

        private static CellCoord RandomDirection(ref DeterministicRandom random) =>
            DirectionAt(random.NextInt(4));

        private static CellCoord DirectionAt(int direction)
        {
            switch (direction)
            {
                case 0: return new CellCoord(1, 0);
                case 1: return new CellCoord(-1, 0);
                case 2: return new CellCoord(0, 1);
                default: return new CellCoord(0, -1);
            }
        }

        private static bool FitsBoard(PolyominoShape shape, int width, int height)
        {
            int maxX = 0;
            int maxY = 0;
            for (int i = 0; i < shape.Count; i++)
            {
                if (shape.Cells[i].X > maxX) maxX = shape.Cells[i].X;
                if (shape.Cells[i].Y > maxY) maxY = shape.Cells[i].Y;
            }
            return maxX < width && maxY < height;
        }

        private static bool TryFindTouchingPlacement(PolyominoShape shape,
            HashSet<CellCoord> target, PuzzleGenerationSettings settings,
            ref DeterministicRandom random, out CellCoord translation)
        {
            for (int attempt = 0; attempt < PlacementAttemptsPerPiece; attempt++)
            {
                int maxX = 0;
                int maxY = 0;
                for (int i = 0; i < shape.Count; i++)
                {
                    if (shape.Cells[i].X > maxX) maxX = shape.Cells[i].X;
                    if (shape.Cells[i].Y > maxY) maxY = shape.Cells[i].Y;
                }

                var candidateTranslation = new CellCoord(
                    random.NextInt(settings.BoardWidth - maxX),
                    random.NextInt(settings.BoardHeight - maxY));

                bool overlaps = false;
                bool touches = false;
                for (int i = 0; i < shape.Count; i++)
                {
                    CellCoord cell = shape.Cells[i] + candidateTranslation;
                    if (target.Contains(cell))
                    {
                        overlaps = true;
                        break;
                    }

                    if (target.Contains(cell + new CellCoord(1, 0)) ||
                        target.Contains(cell + new CellCoord(-1, 0)) ||
                        target.Contains(cell + new CellCoord(0, 1)) ||
                        target.Contains(cell + new CellCoord(0, -1)))
                        touches = true;
                }

                if (!overlaps && touches)
                {
                    translation = candidateTranslation;
                    return true;
                }
            }

            translation = default(CellCoord);
            return false;
        }
    }
}
