using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using JT.Domain;
using JT.Runtime.Flow;

namespace JT.Domain.Tests
{
    public sealed class DomainTests
    {
        [Test]
        public void CellCoord_HasValueEqualityAndStableHash()
        {
            var first = new CellCoord(2, 3);
            var second = new CellCoord(2, 3);

            Assert.AreEqual(first, second);
            Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
            Assert.IsTrue(new HashSet<CellCoord> { first }.Contains(second));
        }

        [Test]
        public void CellCoord_TryTranslateRejectsIntegerOverflow()
        {
            var coordinate = new CellCoord(int.MaxValue, int.MinValue);

            Assert.IsFalse(coordinate.TryTranslate(1, 0, out _));
            Assert.IsFalse(coordinate.TryTranslate(0, -1, out _));
            Assert.IsTrue(coordinate.TryTranslate(-1, 1, out CellCoord translated));
            Assert.AreEqual(new CellCoord(int.MaxValue - 1, int.MinValue + 1), translated);
        }

        [Test]
        public void PlacementValidator_RejectsCoordinateOverflowInsteadOfWrapping()
        {
            var piece = new PieceDefinition("edge-piece", new PolyominoShape(new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0)
            }));
            var level = new PuzzleLevel(8, 1, new[]
            {
                new CellCoord(int.MaxValue, 0),
                new CellCoord(int.MinValue, 0)
            }, new[] { piece });

            PlacementValidity result = PlacementValidator.Validate(
                level, piece, new CellCoord(int.MaxValue, 0), new HashSet<CellCoord>());

            Assert.AreEqual(PlacementValidity.OutOfTarget, result);
        }

        [Test]
        public void Shape_NormalizeTranslatesWithoutRotating()
        {
            var shape = new PolyominoShape(new[]
            {
                new CellCoord(5, 7),
                new CellCoord(6, 7),
                new CellCoord(5, 8)
            });

            PolyominoShape normalized = shape.Normalize();

            CollectionAssert.AreEquivalent(new[]
            {
                new CellCoord(0, 0),
                new CellCoord(1, 0),
                new CellCoord(0, 1)
            }, normalized.Cells);
        }

        [Test]
        public void Shape_RejectsEmptyAndDuplicateCells()
        {
            Assert.Throws<ArgumentException>(() => new PolyominoShape(new CellCoord[0]));
            Assert.Throws<ArgumentException>(() => new PolyominoShape(new[]
            {
                new CellCoord(0, 0),
                new CellCoord(0, 0)
            }));
        }

        [Test]
        public void Placement_RejectsOverlapAndCellsOutsideTarget()
        {
            var piece = new PieceDefinition("p1", new PolyominoShape(new[]
            {
                new CellCoord(0, 0),
                new CellCoord(1, 0)
            }));
            var level = new PuzzleLevel(7, 1, new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0),
                new CellCoord(0, 1), new CellCoord(1, 1)
            }, new[] { piece, new PieceDefinition("p2",
                new PolyominoShape(new[] { new CellCoord(0, 0), new CellCoord(1, 0) })) });

            Assert.AreEqual(PlacementValidity.Valid,
                PlacementValidator.Validate(level, piece, new CellCoord(0, 0), new HashSet<CellCoord>()));
            Assert.AreEqual(PlacementValidity.Overlap,
                PlacementValidator.Validate(level, piece, new CellCoord(0, 0),
                    new HashSet<CellCoord> { new CellCoord(0, 0) }));
            Assert.AreEqual(PlacementValidity.OutOfTarget,
                PlacementValidator.Validate(level, piece, new CellCoord(0, 2),
                    new HashSet<CellCoord>()));
        }

        [Test]
        public void Completion_RequiresExactCellSet()
        {
            var piece = new PieceDefinition("p1", new PolyominoShape(new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0)
            }));
            var level = new PuzzleLevel(1, 1,
                new[] { new CellCoord(0, 0), new CellCoord(1, 0) },
                new[] { piece });

            Assert.IsTrue(PlacementValidator.IsComplete(level,
                new HashSet<CellCoord> { new CellCoord(0, 0), new CellCoord(1, 0) }));
            Assert.IsFalse(PlacementValidator.IsComplete(level,
                new HashSet<CellCoord> { new CellCoord(0, 0), new CellCoord(2, 0) }));
        }

        [Test]
        public void Solver_FindsTranslationOnlySolution()
        {
            var horizontal = new PieceDefinition("horizontal", new PolyominoShape(new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0)
            }));
            var secondHorizontal = new PieceDefinition("second-horizontal", new PolyominoShape(new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0)
            }));
            var level = new PuzzleLevel(9, 1, new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0),
                new CellCoord(0, 1), new CellCoord(1, 1)
            }, new[] { horizontal, secondHorizontal });

            SolverResult result = new PuzzleSolver().Solve(level, 1000);

            Assert.AreEqual(SolverStatus.Solved, result.Status);
            Assert.AreEqual(2, result.Placements.Count);
        }

        [Test]
        public void Generator_IsDeterministicAndReturnsSolverValidatedLevel()
        {
            var settings = new PuzzleGenerationSettings(
                minimumPieces: 3, maximumPieces: 4,
                minimumCellsPerPiece: 2, maximumCellsPerPiece: 3,
                boardWidth: 8, boardHeight: 8,
                generationAttemptBudget: 80, solverNodeBudget: 100000);

            GenerationResult first = new PuzzleGenerator().Generate(123456, settings);
            GenerationResult second = new PuzzleGenerator().Generate(123456, settings);

            Assert.IsTrue(first.Success, first.FailureReason);
            Assert.IsTrue(second.Success, second.FailureReason);
            Assert.AreEqual(SolverStatus.Solved, first.Validation.Status);
            Assert.AreEqual(first.Level.TargetCellCount, second.Level.TargetCellCount);
            CollectionAssert.AreEqual(first.Level.CopyTargetCells(), second.Level.CopyTargetCells());
            Assert.AreEqual(first.Witness.Count, second.Witness.Count);
            var occupied = new HashSet<CellCoord>();
            for (int i = 0; i < first.Witness.Count; i++)
            {
                Assert.AreEqual(first.Witness[i].PieceId, second.Witness[i].PieceId);
                Assert.AreEqual(first.Witness[i].Translation, second.Witness[i].Translation);

                PieceDefinition piece = first.Level.Pieces[i];
                Assert.AreEqual(piece.Id, first.Witness[i].PieceId);
                Assert.IsTrue(PlacementValidator.TryApply(first.Level, piece,
                    first.Witness[i].Translation, occupied));
            }
            Assert.IsTrue(PlacementValidator.IsComplete(first.Level, occupied));
        }

        [Test]
        public void Generator_RecreatedWithSameSeedProducesIdenticalFullDefinitionRegardlessOfUnityRandomState()
        {
            var settings = new PuzzleGenerationSettings(
                minimumPieces: 3, maximumPieces: 5,
                minimumCellsPerPiece: 2, maximumCellsPerPiece: 4,
                boardWidth: 8, boardHeight: 8,
                generationAttemptBudget: 80, solverNodeBudget: 100000);
            UnityEngine.Random.State previousState = UnityEngine.Random.state;
            try
            {
                UnityEngine.Random.InitState(17);
                GenerationResult first = new PuzzleGenerator().Generate(20261201, settings);
                UnityEngine.Random.InitState(987654);
                GenerationResult recreated = new PuzzleGenerator().Generate(20261201, settings);

                Assert.IsTrue(first.Success, first.FailureReason);
                Assert.IsTrue(recreated.Success, recreated.FailureReason);
                AssertGeneratedDefinitionsEqual(first, recreated);
            }
            finally
            {
                UnityEngine.Random.state = previousState;
            }
        }

        [Test]
        public void Generator_WhenValidationBudgetIsInsufficientReturnsFailureWithoutPartialLevel()
        {
            var settings = new PuzzleGenerationSettings(
                minimumPieces: 3, maximumPieces: 3,
                minimumCellsPerPiece: 2, maximumCellsPerPiece: 2,
                boardWidth: 8, boardHeight: 8,
                generationAttemptBudget: 1, solverNodeBudget: 1);

            GenerationResult result = new PuzzleGenerator().Generate(24681357, settings);

            Assert.IsFalse(result.Success);
            Assert.IsNull(result.Level);
            Assert.AreEqual(0, result.Witness.Count);
            Assert.IsNotEmpty(result.FailureReason);
        }

        [Test]
        public void DailyDateSeeds_GenerateSolverValidatedPuzzlesAcrossRepresentativeCalendarDates()
        {
            string[] dates =
            {
                "2024-01-15", "2024-02-15", "2024-02-29", "2024-03-15",
                "2024-04-15", "2024-05-15", "2024-06-15", "2024-07-15",
                "2024-08-15", "2024-09-15", "2024-10-15", "2024-11-15",
                "2024-12-15", "2024-12-31", "2025-01-01", "2025-06-15",
                "2025-12-31", "2026-01-01", "2026-06-15", "2026-12-01"
            };
            var settings = new PuzzleGenerationSettings(
                minimumPieces: 3, maximumPieces: 5,
                minimumCellsPerPiece: 2, maximumCellsPerPiece: 4,
                boardWidth: 8, boardHeight: 8,
                generationAttemptBudget: 40, solverNodeBudget: 100000);
            var generator = new PuzzleGenerator();
            var observedSeeds = new HashSet<int>();

            for (int i = 0; i < dates.Length; i++)
            {
                int seed = GameProgression.GetDailySeed(dates[i]);
                Assert.IsTrue(observedSeeds.Add(seed),
                    "Distinct sampled dates must not collide: " + dates[i]);
                GenerationResult result = generator.Generate(seed, settings);

                Assert.IsTrue(result.Success,
                    "Daily generation failed for " + dates[i] + ": " + result.FailureReason);
                Assert.AreEqual(PuzzleGenerator.CurrentGeneratorVersion,
                    result.Level.GeneratorVersion, dates[i]);
                Assert.AreEqual(SolverStatus.Solved, result.Validation.Status, dates[i]);
                Assert.AreEqual(result.Level.Pieces.Count, result.Witness.Count, dates[i]);

                var occupied = new HashSet<CellCoord>();
                for (int pieceIndex = 0; pieceIndex < result.Witness.Count; pieceIndex++)
                {
                    PiecePlacement placement = result.Witness[pieceIndex];
                    PieceDefinition piece = result.Level.Pieces[pieceIndex];
                    Assert.AreEqual(piece.Id, placement.PieceId, dates[i]);
                    Assert.IsTrue(PlacementValidator.TryApply(
                        result.Level, piece, placement.Translation, occupied), dates[i]);
                }
                Assert.IsTrue(PlacementValidator.IsComplete(result.Level, occupied), dates[i]);
            }
        }

        private static void AssertGeneratedDefinitionsEqual(
            GenerationResult expected, GenerationResult actual)
        {
            Assert.AreEqual(expected.Level.Seed, actual.Level.Seed);
            Assert.AreEqual(expected.Level.GeneratorVersion, actual.Level.GeneratorVersion);
            Assert.AreEqual(expected.Level.TargetCellCount, actual.Level.TargetCellCount);
            CollectionAssert.AreEqual(expected.Level.CopyTargetCells(), actual.Level.CopyTargetCells());
            Assert.AreEqual(expected.Level.Pieces.Count, actual.Level.Pieces.Count);
            for (int i = 0; i < expected.Level.Pieces.Count; i++)
            {
                PieceDefinition expectedPiece = expected.Level.Pieces[i];
                PieceDefinition actualPiece = actual.Level.Pieces[i];
                Assert.AreEqual(expectedPiece.Id, actualPiece.Id);
                CollectionAssert.AreEqual(expectedPiece.Shape.Cells, actualPiece.Shape.Cells);
            }

            Assert.AreEqual(expected.Witness.Count, actual.Witness.Count);
            for (int i = 0; i < expected.Witness.Count; i++)
            {
                Assert.AreEqual(expected.Witness[i].PieceId, actual.Witness[i].PieceId);
                Assert.AreEqual(expected.Witness[i].Translation, actual.Witness[i].Translation);
            }
        }

        [Test]
        public void PuzzleSession_CommitsValidPlacementsAndRejectsDuplicateOrInvalidDrops()
        {
            var first = new PieceDefinition("first", new PolyominoShape(new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0)
            }));
            var second = new PieceDefinition("second", new PolyominoShape(new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0)
            }));
            var level = new PuzzleLevel(42, 1, new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0),
                new CellCoord(0, 1), new CellCoord(1, 1)
            }, new[] { first, second });
            var session = new PuzzleSession(level);

            Assert.AreEqual(PlacementValidity.OutOfTarget,
                session.TryPlace("first", new CellCoord(0, 2)));
            Assert.AreEqual(0, session.PlacedPieceCount);
            Assert.AreEqual(0, session.OccupiedCells.Count);

            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("first", new CellCoord(0, 0)));
            Assert.AreEqual(PlacementValidity.AlreadyPlaced,
                session.TryPlace("first", new CellCoord(0, 1)));
            Assert.AreEqual(PlacementValidity.Overlap,
                session.TryPlace("second", new CellCoord(0, 0)));
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("second", new CellCoord(0, 1)));

            Assert.AreEqual(2, session.PlacedPieceCount);
            Assert.AreEqual(4, session.OccupiedCells.Count);
            Assert.IsTrue(session.IsComplete);
            Assert.IsTrue(session.IsPiecePlaced("first"));
            Assert.IsFalse(session.IsPiecePlaced("missing"));
        }


        [Test]
        public void PuzzleSession_PreviewPlacementNeverMutatesCommittedState()
        {
            var first = new PieceDefinition("first", new PolyominoShape(new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0)
            }));
            var second = new PieceDefinition("second", new PolyominoShape(new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0)
            }));
            var level = new PuzzleLevel(41, 1, new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0),
                new CellCoord(0, 1), new CellCoord(1, 1)
            }, new[] { first, second });
            var session = new PuzzleSession(level);

            Assert.AreEqual(PlacementValidity.Valid,
                session.PreviewPlacement("first", new CellCoord(0, 0)));
            Assert.AreEqual(PlacementValidity.UnknownPiece,
                session.PreviewPlacement("missing", new CellCoord(0, 0)));
            Assert.AreEqual(0, session.PlacedPieceCount);
            Assert.AreEqual(0, session.OccupiedCells.Count);
            Assert.AreEqual(0, session.Placements.Count);

            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("first", new CellCoord(0, 0)));
            Assert.AreEqual(PlacementValidity.Overlap,
                session.PreviewPlacement("second", new CellCoord(0, 0)));
            Assert.AreEqual(PlacementValidity.Valid,
                session.PreviewPlacement("second", new CellCoord(0, 1)));
            Assert.AreEqual(1, session.PlacedPieceCount);
            Assert.AreEqual(2, session.OccupiedCells.Count);
        }

        [Test]
        public void PuzzleSession_ResetClearsPlacementsAndAllowsReplay()
        {
            var first = new PieceDefinition("first", new PolyominoShape(new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0)
            }));
            var second = new PieceDefinition("second", new PolyominoShape(new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0)
            }));
            var level = new PuzzleLevel(77, 1, new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0),
                new CellCoord(0, 1), new CellCoord(1, 1)
            }, new[] { first, second });
            var session = new PuzzleSession(level);

            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("first", new CellCoord(0, 0)));
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("second", new CellCoord(0, 1)));
            Assert.IsTrue(session.IsComplete);

            session.Reset();

            Assert.AreSame(level, session.Level);
            Assert.AreEqual(0, session.PlacedPieceCount);
            Assert.AreEqual(0, session.OccupiedCells.Count);
            Assert.AreEqual(0, session.Placements.Count);
            Assert.IsFalse(session.IsComplete);
            Assert.IsFalse(session.IsPiecePlaced("first"));

            // Reset is idempotent and the same pieces can be played again.
            session.Reset();
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("first", new CellCoord(0, 0)));
        }

        [Test]
        public void GenerationResult_RejectsInvalidSuccessWitness()
        {
            var piece = new PieceDefinition("piece-1", new PolyominoShape(new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0)
            }));
            var level = new PuzzleLevel(5, 1,
                new[] { new CellCoord(0, 0), new CellCoord(1, 0) },
                new[] { piece });
            var solved = new SolverResult(SolverStatus.Solved, 1,
                new List<PiecePlacement>());

            Assert.Throws<ArgumentException>(() => GenerationResult.Succeeded(
                level, new List<PiecePlacement>(), solved));
            Assert.Throws<ArgumentException>(() => GenerationResult.Succeeded(
                level, new List<PiecePlacement>
                {
                    new PiecePlacement("piece-1", new CellCoord(1, 0))
                }, solved));
            Assert.Throws<ArgumentException>(() => GenerationResult.Succeeded(
                level, new List<PiecePlacement>
                {
                    new PiecePlacement("unknown", new CellCoord(0, 0))
                }, solved));
        }

        [Test]
        public void GenerationResult_AcceptsOnlyCompleteValidWitness()
        {
            var first = new PieceDefinition("first", new PolyominoShape(new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0)
            }));
            var second = new PieceDefinition("second", new PolyominoShape(new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0)
            }));
            var level = new PuzzleLevel(6, 1,
                new[]
                {
                    new CellCoord(0, 0), new CellCoord(1, 0),
                    new CellCoord(0, 1), new CellCoord(1, 1)
                }, new[] { first, second });
            var witness = new List<PiecePlacement>
            {
                new PiecePlacement("first", new CellCoord(0, 0)),
                new PiecePlacement("second", new CellCoord(0, 1))
            };
            var solved = new SolverResult(SolverStatus.Solved, 2, witness);

            GenerationResult result = GenerationResult.Succeeded(level, witness, solved);

            Assert.IsTrue(result.Success);
            Assert.AreSame(level, result.Level);
            Assert.AreEqual(2, result.Witness.Count);
            Assert.IsNull(result.FailureReason);
        }


        [Test]
        public void BoardGridLayout_MapsCellCentersAndRoundTrips()
        {
            var layout = new BoardGridLayout(10d, -5d, 20d, 2d);

            BoardPoint center = layout.GetCellCenter(new CellCoord(2, -1));

            Assert.AreEqual(54d, center.X, 0.000001d);
            Assert.AreEqual(-27d, center.Y, 0.000001d);
            Assert.IsTrue(layout.TryLocalToCell(center.X, center.Y, out CellCoord mapped));
            Assert.AreEqual(new CellCoord(2, -1), mapped);
        }

        [Test]
        public void BoardGridLayout_HalfCellTiesRoundTowardPositiveInfinity()
        {
            var layout = new BoardGridLayout(0d, 0d, 1d, 0d);

            Assert.IsTrue(layout.TryLocalToCell(0.5d, -0.5d, out CellCoord mapped));

            Assert.AreEqual(new CellCoord(1, 0), mapped);
        }

        [Test]
        public void BoardGridLayout_RejectsNonFiniteAndOutOfRangeCoordinates()
        {
            var layout = new BoardGridLayout(0d, 0d, 1d, 0d);

            Assert.IsFalse(layout.TryLocalToCell(double.NaN, 0d, out _));
            Assert.IsFalse(layout.TryLocalToCell(0d, double.PositiveInfinity, out _));
            Assert.IsFalse(layout.TryLocalToCell((double)int.MaxValue + 2d, 0d, out _));
        }

        [Test]
        public void BoardGridLayout_RejectsInvalidDimensions()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new BoardGridLayout(0d, 0d, 0d, 0d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new BoardGridLayout(0d, 0d, 1d, -0.1d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new BoardGridLayout(double.NaN, 0d, 1d, 0d));
        }

        [Test]
        public void Solver_ReportsBudgetExhaustionSeparately()
        {
            var piece = new PieceDefinition("p1", new PolyominoShape(new[]
            {
                new CellCoord(0, 0), new CellCoord(1, 0)
            }));
            var level = new PuzzleLevel(2, 1,
                new[] { new CellCoord(0, 0), new CellCoord(1, 1) },
                new[] { piece });

            SolverResult result = new PuzzleSolver().Solve(level, 1);

            Assert.AreEqual(SolverStatus.BudgetExceeded, result.Status);
        }
    }
}
