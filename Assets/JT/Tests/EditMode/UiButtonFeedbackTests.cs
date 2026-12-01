using System.Reflection;
using JT.Runtime.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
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
            UiMotionPreferences.ReduceMotion = false;
            _activeButton = CreateButton("ActiveButton");
            _inactiveButton = CreateButton("InactiveButton");
            _inactiveButton.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            UiMotionPreferences.ReduceMotion = false;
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

        [Test]
        public void PointerDown_OnInteractableButton_UsesPressedScale()
        {
            UiButtonFeedback feedback = _activeButton.AddComponent<UiButtonFeedback>();

            feedback.OnPointerDown(null);
            InvokeUpdate(feedback);

            Assert.AreEqual(0.96f, GetTargetScale(feedback), 0.0001f);
        }

        [Test]
        public void PointerDown_OnNonInteractableButton_DoesNotUsePressedScale()
        {
            _activeButton.GetComponent<Button>().interactable = false;
            UiButtonFeedback feedback = _activeButton.AddComponent<UiButtonFeedback>();

            feedback.OnPointerDown(null);
            InvokeUpdate(feedback);

            Assert.AreEqual(1f, GetTargetScale(feedback), 0.0001f);
        }

        [Test]
        public void ReduceMotion_SuppressesPointerScale()
        {
            UiButtonFeedback feedback = _activeButton.AddComponent<UiButtonFeedback>();
            feedback.OnPointerDown(null);
            UiMotionPreferences.ReduceMotion = true;
            InvokeUpdate(feedback);

            Assert.AreEqual(1f, GetTargetScale(feedback), 0.0001f);
        }

        private static void InvokeUpdate(UiButtonFeedback feedback)
        {
            typeof(UiButtonFeedback).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(feedback, null);
        }

        private static float GetTargetScale(UiButtonFeedback feedback)
        {
            return (float)typeof(UiButtonFeedback).GetField("_targetScale",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(feedback);
        }

        private static GameObject CreateButton(string name)
        {
            return new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        }
    }
}
