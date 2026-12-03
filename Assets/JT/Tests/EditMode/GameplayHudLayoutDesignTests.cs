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
        public void Gameplay_UsesCozyWoodFloorWithTopAndBottomFades()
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

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Assert.That(hud.AutoPlayButton, Is.Not.Null, "The gameplay AUTO control should exist in Editor/development builds.");
            Assert.That(hud.AutoPlayButton.GetComponentInChildren<Text>().text, Is.EqualTo("AUTO"));
#endif

            Image background = backgroundObject.GetComponent<Image>();
            Assert.That(background.sprite, Is.Not.Null, "The cozy wood floor sprite should be applied.");
            Assert.That(background.type, Is.EqualTo(Image.Type.Tiled));
            Assert.That(hud.Mascot, Is.Not.Null, "The animated mascot cat should be built into the HUD.");
            Assert.That(hud.SoundButton, Is.Not.Null, "The speaker toggle should exist.");
            Assert.That(hud.UndoButton, Is.Not.Null, "The undo button should sit beside the hint button.");
            RectTransform undo = (RectTransform)hud.UndoButton.transform;
            RectTransform hint = (RectTransform)hud.HintButton.transform;
            Assert.That(undo.anchoredPosition.x + undo.sizeDelta.x, Is.LessThanOrEqualTo(hint.anchoredPosition.x));
            RectTransform noAds = (RectTransform)hud.NoAdsButton.transform;
            Assert.That(noAds.anchoredPosition.x + noAds.sizeDelta.x, Is.LessThanOrEqualTo(390f),
                "The No-Ads tab must stay inside the design width.");
            Assert.That(background.transform.Find("TopGlow"), Is.Not.Null);
            Assert.That(background.transform.Find("BottomShade"), Is.Not.Null);
        }
    }
}