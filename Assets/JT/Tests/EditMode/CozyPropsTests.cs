using JT.Runtime.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace JT.Tests.EditMode
{
    public sealed class CozyPropsTests
    {
        private GameObject _root;

        [SetUp]
        public void SetUp() { _root = new GameObject("Root", typeof(RectTransform)); }

        [TearDown]
        public void TearDown() { Object.DestroyImmediate(_root); }

        [Test]
        public void Yarn_And_Flower_AreDecorativeOnly()
        {
            var parent = (RectTransform)_root.transform;
            RectTransform yarn = CozyProps.Yarn(parent, 10f, 20f, 60f);
            RectTransform flower = CozyProps.Flower(parent, 300f, 10f);

            Assert.That(yarn.sizeDelta, Is.EqualTo(new Vector2(60f, 60f)));
            Assert.That(flower.childCount, Is.GreaterThanOrEqualTo(8), "Six petals plus the pot.");
            foreach (Image image in _root.GetComponentsInChildren<Image>())
                Assert.IsFalse(image.raycastTarget, image.name + " must not block taps.");
        }
    }
}
