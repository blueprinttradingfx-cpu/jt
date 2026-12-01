using JT.Runtime.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace JT.Domain.Tests
{
    public sealed class UiButtonFeedbackTests
    {
        private GameObject _activeButton;
        private GameObject _inactiveButton;

        [SetUp]
        public void SetUp()
        {
            _activeButton = CreateButton("ActiveButton");
            _inactiveButton = CreateButton("InactiveButton");
            _inactiveButton.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            if (_activeButton != null) Object.DestroyImmediate(_activeButton);
            if (_inactiveButton != null) Object.DestroyImmediate(_inactiveButton);
        }

        [Test]
        public void AttachToAllButtons_IncludesInactiveButtons_AndDoesNotDuplicateFeedback()
        {
            UiButtonFeedback.AttachToAllButtons();

            Assert.IsNotNull(_activeButton.GetComponent<UiButtonFeedback>());
            Assert.IsNotNull(_inactiveButton.GetComponent<UiButtonFeedback>());

            UiButtonFeedback.AttachToAllButtons();

            Assert.AreEqual(1, _activeButton.GetComponents<UiButtonFeedback>().Length);
            Assert.AreEqual(1, _inactiveButton.GetComponents<UiButtonFeedback>().Length);
        }

        private static GameObject CreateButton(string name)
        {
            var button = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            return button;
        }
    }
}
