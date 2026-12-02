using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Flow;

namespace JT.Domain.Tests
{
    public sealed class GameplayHudLayoutDesignTests
    {
        private GameObject _screen;

        [TearDown]
        public void TearDown()
        {
            if (_screen != null)
                UnityEngine.Object.DestroyImmediate(_screen);
        }

        [Test]
        public void Gameplay_UsesLightAquaBackgroundWithTopAndBottomFades()
        {
            _screen = new GameObject("GameplayScreen", typeof(RectTransform));
            var backgroundObject = new GameObject("GameplayBackground",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            backgroundObject.transform.SetParent(_screen.transform, false);
            RectTransform backgroundRect = backgroundObject.GetComponent<RectTransform>();
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;

            var safeArea = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeArea.transform.SetParent(_screen.transform, false);
            var hudRoot = new GameObject("RaileyHud", typeof(RectTransform));
            hudRoot.transform.SetParent(safeArea.transform, false);
            GameplayHudLayout hud = hudRoot.AddComponent<GameplayHudLayout>();
            hud.Build();

            Image background = backgroundObject.GetComponent<Image>();
            Assert.That(ColorUtility.ToHtmlStringRGB(background.color), Is.EqualTo("C6EFEE"));
            Assert.That(background.transform.Find("TopGlow"), Is.Not.Null);
            Assert.That(background.transform.Find("BottomShade"), Is.Not.Null);
        }
    }
}