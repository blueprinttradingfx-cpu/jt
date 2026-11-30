using JT.Runtime.Flow;
using NUnit.Framework;
using UnityEngine;

namespace JT.Domain.Tests
{
    public sealed class UiAccessibilityAuditTests
    {
        private GameObject _host;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("UiAccessibilityAuditTests", typeof(RectTransform));
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null) Object.DestroyImmediate(_host);
        }

        [Test]
        public void HasMinimumTouchTarget_AcceptsExactlyFortyFourReferenceUnits()
        {
            RectTransform rect = _host.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(44f, 44f);

            Assert.IsTrue(UiAccessibilityAudit.HasMinimumTouchTarget(rect));
        }

        [Test]
        public void HasMinimumTouchTarget_RejectsUndersizedControls()
        {
            RectTransform rect = _host.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(43f, 48f);

            Assert.IsFalse(UiAccessibilityAudit.HasMinimumTouchTarget(rect));
        }

        [Test]
        public void HasMinimumTouchTarget_AccountsForParentScale()
        {
            RectTransform rect = _host.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(80f, 80f);
            rect.localScale = Vector3.one * 0.5f;

            Assert.IsFalse(UiAccessibilityAudit.HasMinimumTouchTarget(rect));
        }

        [Test]
        public void WouldOverflowVertically_DetectsTruncatedText()
        {
            Assert.IsTrue(UiAccessibilityAudit.WouldOverflowVertically(42f, 40f));
            Assert.IsFalse(UiAccessibilityAudit.WouldOverflowVertically(40f, 40f));
        }

        [Test]
        public void WouldOverflowHorizontally_DetectsTextBeyondContainer()
        {
            Assert.IsTrue(UiAccessibilityAudit.WouldOverflowHorizontally(122f, 120f));
            Assert.IsFalse(UiAccessibilityAudit.WouldOverflowHorizontally(120f, 120f));
        }

        [Test]
        public void ContrastRatio_BlackOnWhite_MeetsNormalTextRequirement()
        {
            Assert.IsTrue(UiAccessibilityAudit.MeetsTextContrast(Color.black, Color.white, false));
            Assert.AreEqual(21f, UiAccessibilityAudit.ContrastRatio(Color.black, Color.white), 0.01f);
        }

        [Test]
        public void ContrastRatio_MediumGrayOnWhite_FailsNormalButPassesLargeTextRequirement()
        {
            Color gray = new Color(0.5f, 0.5f, 0.5f, 1f);

            Assert.IsFalse(UiAccessibilityAudit.MeetsTextContrast(gray, Color.white, false));
            Assert.IsTrue(UiAccessibilityAudit.MeetsTextContrast(gray, Color.white, true));
        }
    }
}
