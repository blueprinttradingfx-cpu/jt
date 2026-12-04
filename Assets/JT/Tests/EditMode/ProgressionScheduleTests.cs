using System.Reflection;
using NUnit.Framework;
using JT.Runtime.Flow;

namespace JT.Domain.Tests
{
    public sealed class ProgressionScheduleTests
    {
        [TestCase(false, false, false)]
        [TestCase(false, true, false)]
        [TestCase(true, true, false)]
        [TestCase(true, false, true)]
        public void HardCatchUp_RetriesExactNormalRestoreOnlyAfterProfileTransition(
            bool restorePending, bool profileIsHard, bool expected)
        {
            MethodInfo retryGate = typeof(PuzzleGameFlow).GetMethod(
                "ShouldRetryRestoredHardCatchUpNormal",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(retryGate);
            Assert.AreEqual(expected, retryGate.Invoke(null,
                new object[] { restorePending, profileIsHard }));
        }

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
