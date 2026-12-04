using System.Collections.Generic;
using NUnit.Framework;
using JT.Domain;

namespace JT.Domain.Tests
{
    public sealed class HardModeTests
    {
        private static HardModeLevel CreateLevel(out List<PiecePlacement> witness)
        {
            var targets = new List<CellCoord>();
            var basePieces = new List<PieceDefinition>();
            witness = new List<PiecePlacement>();
            for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
            {
                var cell = new CellCoord(x, y);
                targets.Add(cell);
                string id = "base-" + x + "-" + y;
                basePieces.Add(new PieceDefinition(id, new PolyominoShape(new[] { new CellCoord(0, 0) })));
                witness.Add(new PiecePlacement(id, cell));
            }

            var baseLevel = new PuzzleLevel(99, 1, targets, basePieces);
            var required = new Dictionary<CellCoord, int>
            {
                [new CellCoord(0, 0)] = 1,
                [new CellCoord(1, 0)] = 2,
                [new CellCoord(2, 0)] = 3,
                [new CellCoord(0, 1)] = 1,
                [new CellCoord(1, 1)] = 2,
                [new CellCoord(2, 1)] = 3
            };

            var allPieces = new List<PieceDefinition>(basePieces);
            AddOverlay(allPieces, witness, new CellCoord(1, 0), 1, "overlay-a");
            AddOverlay(allPieces, witness, new CellCoord(2, 0), 2, "overlay-b");
            AddOverlay(allPieces, witness, new CellCoord(1, 1), 1, "overlay-c");
            AddOverlay(allPieces, witness, new CellCoord(2, 1), 2, "overlay-d");

            return new HardModeLevel(baseLevel, required,
                new[] { new CellCoord(0, 2), new CellCoord(1, 2), new CellCoord(2, 2) },
                allPieces);
        }

        private static void AddOverlay(List<PieceDefinition> pieces, List<PiecePlacement> witness,
            CellCoord cell, int count, string prefix)
        {
            for (int i = 0; i < count; i++)
            {
                string id = prefix + "-" + i;
                pieces.Add(new PieceDefinition(id, new PolyominoShape(new[] { new CellCoord(0, 0) })));
                witness.Add(new PiecePlacement(id, cell));
            }
        }

        [Test]
        public void GenerationProfiles_UseApprovedNormalAndHardSettings()
        {
            var normal = new PuzzleGenerationSettings();
            Assert.AreEqual(4, normal.MinimumPieces);
            Assert.AreEqual(12, normal.MaximumPieces);
            Assert.AreEqual(6, normal.BoardWidth);
            Assert.AreEqual(6, normal.BoardHeight);

            Assert.AreEqual(8, HardPuzzleGenerator.BoardWidth);
            Assert.AreEqual(8, HardPuzzleGenerator.BoardHeight);
            Assert.AreEqual(6, HardPuzzleGenerator.MinimumPieceCount);
            Assert.AreEqual(12, HardPuzzleGenerator.MaximumPieceCount);
        }

        [Test]
        public void HardSession_AllowsStackingOnlyUpToNumberedCellRequirement()
        {
            var level = CreateLevel(out _);
            var session = new HardModeSession(level);

            Assert.AreEqual(PlacementValidity.Valid, session.TryPlace("base-1-0", new CellCoord(1, 0)));
            Assert.AreEqual(1, session.GetPlacementStackDepth("base-1-0", new CellCoord(1, 0)));
            Assert.AreEqual(PlacementValidity.Valid, session.TryPlace("overlay-a-0", new CellCoord(1, 0)));
            Assert.AreEqual(2, session.GetPlacementStackDepth("overlay-a-0", new CellCoord(1, 0)));
            Assert.AreEqual(PlacementValidity.Overlap,
                session.PreviewPlacement("base-0-1", new CellCoord(1, 0)));

            Assert.AreEqual(PlacementValidity.Valid, session.TryPlace("base-2-0", new CellCoord(2, 0)));
            Assert.AreEqual(PlacementValidity.Valid, session.TryPlace("overlay-b-0", new CellCoord(2, 0)));
            Assert.AreEqual(2, session.GetPlacementStackDepth("overlay-b-0", new CellCoord(2, 0)));
            Assert.AreEqual(PlacementValidity.Valid, session.TryPlace("overlay-b-1", new CellCoord(2, 0)));
            Assert.AreEqual(3, session.GetPlacementStackDepth("overlay-b-1", new CellCoord(2, 0)));
            Assert.AreEqual(PlacementValidity.Overlap,
                session.PreviewPlacement("base-0-1", new CellCoord(2, 0)));
            Assert.AreEqual(PlacementValidity.Valid, session.TryPlace("base-0-0", new CellCoord(0, 0)));
            Assert.AreEqual(PlacementValidity.Overlap,
                session.PreviewPlacement("base-0-1", new CellCoord(0, 0)));
            Assert.AreEqual(2, session.GetHitCount(new CellCoord(1, 0)));
            Assert.AreEqual(1, session.GetHitCount(new CellCoord(0, 0)));
        }

        [Test]
        public void HardSession_CollectsAllCoinCellsAndCompletesOnExactHitCounts()
        {
            var level = CreateLevel(out List<PiecePlacement> witness);
            var session = new HardModeSession(level);

            for (int i = 0; i < witness.Count; i++)
                Assert.AreEqual(PlacementValidity.Valid,
                    session.TryPlace(witness[i].PieceId, witness[i].Translation));

            Assert.IsTrue(session.IsComplete);
            Assert.AreEqual(3, session.CollectedCoinCount);
            Assert.AreEqual(15, session.PendingBonusCoins);
        }

        [Test]
        public void NormalSession_RemovePlacementReleasesItsCells()
        {
            var level = CreateLevel(out _).BaseLevel;
            var session = new PuzzleSession(level);

            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("base-0-0", new CellCoord(0, 0)));
            Assert.AreEqual(1, session.OccupiedCells.Count);
            Assert.IsTrue(session.RemovePlacement("base-0-0"));
            Assert.AreEqual(0, session.OccupiedCells.Count);
            Assert.IsFalse(session.IsPiecePlaced("base-0-0"));
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("base-0-0", new CellCoord(1, 1)));
        }

        [Test]
        public void HardSession_RemovePlacementRecalculatesHitsAndCoins()
        {
            var level = CreateLevel(out List<PiecePlacement> witness);
            var session = new HardModeSession(level);

            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("base-1-0", new CellCoord(1, 0)));
            Assert.AreEqual(PlacementValidity.Valid,
                session.TryPlace("overlay-a-0", new CellCoord(1, 0)));
            Assert.AreEqual(2, session.GetHitCount(new CellCoord(1, 0)));

            Assert.IsTrue(session.RemovePlacement("overlay-a-0"));
            Assert.AreEqual(1, session.GetHitCount(new CellCoord(1, 0)));
            Assert.AreEqual(PlacementValidity.Valid,
                session.PreviewPlacement("overlay-a-0", new CellCoord(1, 0)));
            session.Reset();

            for (int i = 0; i < witness.Count; i++)
                if (witness[i].PieceId != "base-0-2")
                    Assert.AreEqual(PlacementValidity.Valid,
                        session.TryPlace(witness[i].PieceId, witness[i].Translation));

            Assert.AreEqual(3, session.CollectedCoinCount);
            Assert.IsTrue(session.RemovePlacement("base-0-2"));
            Assert.AreEqual(2, session.CollectedCoinCount);
            Assert.IsFalse(session.IsCoinCollected(new CellCoord(0, 2)));
        }

        [Test]
        public void HardGenerationResult_ValidatesConstructiveWitnessAndResetClearsCoins()
        {
            var level = CreateLevel(out List<PiecePlacement> witness);
            HardGenerationResult result = HardGenerationResult.Succeeded(level, witness);
            Assert.IsTrue(result.Success);

            var session = new HardModeSession(level);
            for (int i = 0; i < witness.Count; i++)
                Assert.AreEqual(PlacementValidity.Valid, session.TryPlace(witness[i].PieceId, witness[i].Translation));

            session.Reset();
            Assert.IsFalse(session.IsComplete);
            Assert.AreEqual(0, session.CollectedCoinCount);
            Assert.AreEqual(0, session.PendingBonusCoins);
            Assert.AreEqual(0, session.PlacedPieceCount);
        }

        [Test]
        public void HardGenerator_IsDeterministicAndProducesAValidHardWitness()
        {
            var settings = new PuzzleGenerationSettings(
                minimumPieces: 4, maximumPieces: 12,
                minimumCellsPerPiece: 2, maximumCellsPerPiece: 4,
                boardWidth: 6, boardHeight: 6,
                generationAttemptBudget: 100, solverNodeBudget: 100000);

            HardGenerationResult first = new HardPuzzleGenerator().Generate(73129, settings);
            HardGenerationResult second = new HardPuzzleGenerator().Generate(73129, settings);

            Assert.IsTrue(first.Success, first.FailureReason);
            Assert.IsTrue(second.Success, second.FailureReason);
            Assert.AreEqual(first.Level.Pieces.Count, first.Witness.Count);
            Assert.AreEqual(first.Level.Pieces.Count, second.Level.Pieces.Count);
            Assert.AreEqual(6, first.Level.NumberedCells.Count);
            Assert.AreEqual(3, first.Level.CoinCells.Count);
            Assert.That(first.Level.Pieces.Count, Is.InRange(6, 12));
            foreach (PieceDefinition piece in first.Level.Pieces)
            {
                Assert.That(piece.Id, Does.StartWith("piece-"));
                Assert.That(piece.Shape.Count, Is.InRange(2, 4));
            }
            CollectionAssert.Contains(first.Level.NumberedCells.Values, 1);
            CollectionAssert.Contains(first.Level.NumberedCells.Values, 2);
            CollectionAssert.Contains(first.Level.NumberedCells.Values, 3);
            foreach (KeyValuePair<CellCoord, int> numberedCell in first.Level.NumberedCells)
                Assert.AreEqual(numberedCell.Value, second.Level.RequiredHitsAt(numberedCell.Key));
            CollectionAssert.AreEqual(first.Level.CopyTargetCells(), second.Level.CopyTargetCells());
            CollectionAssert.AreEqual(first.Level.CoinCells, second.Level.CoinCells);
            var session = new HardModeSession(first.Level);
            for (int i = 0; i < first.Witness.Count; i++)
                Assert.AreEqual(PlacementValidity.Valid,
                    session.TryPlace(first.Witness[i].PieceId, first.Witness[i].Translation));
            Assert.IsTrue(session.IsComplete);
        }
    }
}