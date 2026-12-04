using System;
using System.Reflection;
using NUnit.Framework;
using JT.Runtime.Flow;

namespace JT.Domain.Tests
{
    public sealed class ProgressionScheduleTests
    {
        [Test]
        public void DailyChallenge_OnlyCompletesForItsCurrentUtcDate()
        {
            DateTime utcNow = new DateTime(2026, 12, 5, 0, 1, 0, DateTimeKind.Utc);

            Assert.IsTrue(PuzzleGameFlow.IsDailyChallengeCurrentUtcDate(
                true, "2026-12-05", utcNow));
            Assert.IsFalse(PuzzleGameFlow.IsDailyChallengeCurrentUtcDate(
                true, "2026-12-04", utcNow));
            Assert.IsFalse(PuzzleGameFlow.IsDailyChallengeCurrentUtcDate(
                false, "2026-12-05", utcNow));
            Assert.IsFalse(PuzzleGameFlow.IsDailyChallengeCurrentUtcDate(
                true, string.Empty, utcNow));
        }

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
