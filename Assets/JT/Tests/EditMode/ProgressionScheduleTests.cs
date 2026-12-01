using NUnit.Framework;
using JT.Runtime.Flow;

namespace JT.Domain.Tests
{
    public sealed class ProgressionScheduleTests
    {
        [TestCase(1, false)]
        [TestCase(9, false)]
        [TestCase(10, true)]
        [TestCase(19, false)]
        [TestCase(20, true)]
        [TestCase(29, false)]
        [TestCase(30, true)]
        [TestCase(31, false)]
        [TestCase(0, false)]
        [TestCase(-10, false)]
        public void HardMode_IsScheduledOnlyOnEveryTenthLevel(int levelNumber, bool expected)
        {
            Assert.AreEqual(expected, PuzzleGameFlow.IsHardProgressionLevel(levelNumber));
        }
    }
}
