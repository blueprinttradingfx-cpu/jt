using JT.Runtime.Flow;
using NUnit.Framework;

namespace JT.Domain.Tests
{
    public sealed class HapticFeedbackTests
    {
        [Test]
        public void ShouldVibrate_RequiresEnabledPreference()
        {
            Assert.IsFalse(HapticFeedback.ShouldVibrate(false, true, true));
        }

        [Test]
        public void ShouldVibrate_RequiresMobilePlatform()
        {
            Assert.IsFalse(HapticFeedback.ShouldVibrate(true, false, true));
        }

        [Test]
        public void ShouldVibrate_RequiresVibrationCapability()
        {
            Assert.IsFalse(HapticFeedback.ShouldVibrate(true, true, false));
        }

        [Test]
        public void ShouldVibrate_AllConditionsEnabled()
        {
            Assert.IsTrue(HapticFeedback.ShouldVibrate(true, true, true));
        }
    }
}
