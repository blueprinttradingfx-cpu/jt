using JT.Runtime.Flow;
using NUnit.Framework;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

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
        public void LogReport_FindsUndersizedButtonWithinCanvasHierarchy()
        {
            var canvasObject = new GameObject("AuditCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(_host.transform, false);

            var buttonObject = new GameObject("UndersizedButton", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(canvasObject.transform, false);
            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.sizeDelta = new Vector2(40f, 40f);

            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };

            LogAssert.Expect(LogType.Warning, new Regex(
                @"\[UI Accessibility\] Button '.*AuditCanvas/UndersizedButton.*40\.00 x 40\.00"));
            Assert.AreEqual(1, UiAccessibilityAudit.LogReport(canvasObject.transform));
        }

        [Test]
        public void LogReport_IncludesUndersizedButtonsOnInactiveScreens()
        {
            var canvasObject = new GameObject("InactiveAuditCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(_host.transform, false);

            var buttonObject = new GameObject("InactiveUndersizedButton", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(canvasObject.transform, false);
            buttonObject.GetComponent<RectTransform>().sizeDelta = new Vector2(40f, 40f);

            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };

            canvasObject.SetActive(false);
            LogAssert.Expect(LogType.Warning, new Regex(
                @"\[UI Accessibility\] Button '.*InactiveAuditCanvas/InactiveUndersizedButton.*40\.00 x 40\.00"));
            Assert.AreEqual(1, UiAccessibilityAudit.LogReport(canvasObject.transform));
        }

        [Test]
        public void LogReport_AcceptsButtonWithTransparentMinimumHitArea()
        {
            var canvasObject = new GameObject("HitAreaCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(_host.transform, false);
            var buttonObject = new GameObject("SmallVisualButton", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(canvasObject.transform, false);
            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.sizeDelta = new Vector2(32f, 30f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };

            // The EditMode runner does not guarantee Awake for ordinary MonoBehaviours.
            // Exercise the same explicit installer used after runtime layout generation.
            UiButtonFeedback.AttachToAllButtons();

            Transform hitArea = buttonObject.transform.Find("AccessibilityHitArea");
            Assert.IsNotNull(hitArea, "The installer must create the transparent hit area.");
            RectTransform hitRect = hitArea.GetComponent<RectTransform>();
            Image hitImage = hitRect.GetComponent<Image>();
            Assert.That(hitRect.rect.width * hitRect.lossyScale.x, Is.GreaterThanOrEqualTo(45f));
            Assert.That(hitRect.rect.height * hitRect.lossyScale.y, Is.GreaterThanOrEqualTo(45f));
            Assert.IsTrue(hitImage.raycastTarget);
            Assert.AreEqual(0f, hitImage.color.a, 0.001f);
            Assert.AreSame(hitRect, UiAccessibilityAudit.GetEffectiveHitTarget(button, buttonRect));

            Assert.AreEqual(0, UiAccessibilityAudit.LogReport(canvasObject.transform));
        }

        [Test]
        public void AttachToAllButtons_InitializesHitAreaOnInactiveScreens()
        {
            var canvasObject = new GameObject("InactiveHitAreaCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(_host.transform, false);
            var buttonObject = new GameObject("InactiveSmallButton", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(canvasObject.transform, false);
            buttonObject.GetComponent<RectTransform>().sizeDelta = new Vector2(35f, 35f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };

            canvasObject.SetActive(false);
            UiButtonFeedback.AttachToAllButtons();

            RectTransform hitRect = buttonObject.transform.Find("AccessibilityHitArea").GetComponent<RectTransform>();
            Assert.That(hitRect.rect.width * hitRect.lossyScale.x, Is.GreaterThanOrEqualTo(45f));
            Assert.That(hitRect.rect.height * hitRect.lossyScale.y, Is.GreaterThanOrEqualTo(45f));
            Assert.AreEqual(0, UiAccessibilityAudit.LogReport(canvasObject.transform));
        }

        [Test]
        public void LogReport_DoesNotEstimateContrastForInactiveScreenLabels()
        {
            var canvasObject = new GameObject("InactiveContrastCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(_host.transform, false);
            var background = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            background.transform.SetParent(canvasObject.transform, false);
            background.GetComponent<Image>().color = Color.white;
            var labelObject = new GameObject("HiddenLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelObject.transform.SetParent(background.transform, false);
            RectTransform rect = labelObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(200f, 50f);
            Text label = labelObject.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = "Hidden";
            label.color = Color.white;

            canvasObject.SetActive(false);
            LogAssert.Expect(LogType.Log, new Regex(@"Audit complete: 0 buttons, 1 text labels, 0 findings"));
            Assert.AreEqual(0, UiAccessibilityAudit.LogReport(canvasObject.transform));
        }

        [Test]
        public void LogReport_DoesNotEstimateContrastFromSpriteTintAlone()
        {
            var canvasObject = new GameObject("SpriteContrastCanvas", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(_host.transform, false);
            var background = new GameObject("SpriteBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            background.transform.SetParent(canvasObject.transform, false);
            var texture = new Texture2D(2, 2);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
            Image image = background.GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;

            var labelObject = new GameObject("SpriteLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelObject.transform.SetParent(background.transform, false);
            labelObject.GetComponent<RectTransform>().sizeDelta = new Vector2(200f, 50f);
            Text label = labelObject.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = "Sprite";
            label.color = Color.white;

            LogAssert.Expect(LogType.Log, new Regex(@"Audit complete: 0 buttons, 1 text labels, 0 findings"));
            Assert.AreEqual(0, UiAccessibilityAudit.LogReport(canvasObject.transform));
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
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
