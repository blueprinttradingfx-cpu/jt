using System.Linq;
using JT.Domain;
using NUnit.Framework;

namespace JT.Domain.Tests
{
    public sealed class PartialHintSolverTests
    {
        // Target: a row of three cells. Pieces: a domino "d" and a monomino "m".
        private static PuzzleLevel RowLevel()
        {
            var target = new[] { new CellCoord(0, 0), new CellCoord(1, 0), new CellCoord(2, 0) };
            var domino = new PieceDefinition("d", new PolyominoShape(new[] { new CellCoord(0, 0), new CellCoord(1, 0) }));
            var mono = new PieceDefinition("m", new PolyominoShape(new[] { new CellCoord(0, 0) }));
            return new PuzzleLevel(1, 1, target, new[] { domino, mono });
        }

        [Test]
        public void EmptyBoard_GivesAPlaceHint()
        {
            PartialHint hint = PartialHintSolver.Find(RowLevel(), Enumerable.Empty<PiecePlacement>(), 1000);
            Assert.AreEqual(PartialHintKind.Place, hint.Kind);
        }

        [Test]
        public void AlternateButValidPlacement_StillGetsAPlaceHint()
        {
            // Domino on the right leaves the left cell for the monomino.
            var placed = new[] { new PiecePlacement("d", new CellCoord(1, 0)) };
            PartialHint hint = PartialHintSolver.Find(RowLevel(), placed, 1000);
            Assert.AreEqual(PartialHintKind.Place, hint.Kind);
            Assert.AreEqual("m", hint.Placement.PieceId);
            Assert.AreEqual(new CellCoord(0, 0), hint.Placement.Translation);
        }

        [Test]
        public void MonominoInTheMiddle_IsReportedAsTheBlocker()
        {
            var placed = new[] { new PiecePlacement("m", new CellCoord(1, 0)) };
            PartialHint hint = PartialHintSolver.Find(RowLevel(), placed, 1000);
            Assert.AreEqual(PartialHintKind.Blocked, hint.Kind);
            Assert.AreEqual("m", hint.Placement.PieceId);
        }

        [Test]
        public void AllPlaced_IsComplete()
        {
            var placed = new[]
            {
                new PiecePlacement("d", new CellCoord(0, 0)),
                new PiecePlacement("m", new CellCoord(2, 0))
            };
            Assert.AreEqual(PartialHintKind.Complete, PartialHintSolver.Find(RowLevel(), placed, 1000).Kind);
        }
    }
}
