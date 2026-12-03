using JT.Runtime.Presentation;
using NUnit.Framework;

namespace JT.Domain.Tests
{
    public sealed class CozyPaletteTests
    {
        [Test]
        public void Fur_WrapsAroundAndNeverReturnsTransparentCoats()
        {
            for (int i = -3; i < CozyPalette.CoatCount * 2; i++)
                Assert.That(CozyPalette.Fur(i).Body.a, Is.EqualTo(1f));

            Assert.AreEqual(CozyPalette.Fur(0).Body, CozyPalette.Fur(CozyPalette.CoatCount).Body);
        }

        [Test]
        public void Hex_ParsesSixDigitColours()
        {
            Assert.AreEqual("FF8A3D", UnityEngine.ColorUtility.ToHtmlStringRGB(CozyPalette.Hex("FF8A3D")));
        }
    }
}
