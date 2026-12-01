using JT.Runtime.Flow;
using NUnit.Framework;
using UnityEngine;

namespace JT.Domain.Tests
{
    public sealed class UiTransitionTests
    {
        private GameObject _host;

        [SetUp]
        public void SetUp()
        {
            UiMotionPreferences.ReduceMotion = true;
            _host = new GameObject("UiTransitionTests", typeof(RectTransform), typeof(CanvasGroup));
        }

        [TearDown]
        public void TearDown()
        {
            UiMotionPreferences.ReduceMotion = false;
            if (_host != null) Object.DestroyImmediate(_host);
        }

        [Test]
        public void SetVisible_WhenReducedMotionEnabled_AppliesVisibleStateImmediately()
        {
            CanvasGroup group = _host.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            CanvasGroupTransition transition = _host.AddComponent<CanvasGroupTransition>();

            transition.SetVisible(true);

            Assert.AreEqual(1f, group.alpha);
            Assert.IsTrue(group.interactable);
            Assert.IsTrue(group.blocksRaycasts);
        }

        [Test]
        public void SetVisible_WhenReducedMotionEnabled_DoesNotStartTransition()
        {
            CanvasGroupTransition transition = _host.AddComponent<CanvasGroupTransition>();

            transition.SetVisible(true);

            Assert.IsFalse(transition.IsTransitioning);
        }

        [Test]
        public void SetHidden_WhenReducedMotionEnabled_DisablesInputImmediately()
        {
            CanvasGroup group = _host.GetComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
            CanvasGroupTransition transition = _host.AddComponent<CanvasGroupTransition>();

            transition.SetVisible(false);

            Assert.AreEqual(0f, group.alpha);
            Assert.IsFalse(group.interactable);
            Assert.IsFalse(group.blocksRaycasts);
        }
    }
}
