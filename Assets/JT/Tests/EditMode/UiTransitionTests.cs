using System.Reflection;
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
        public void SubsystemRegistration_ResetsReducedMotionSessionFlag()
        {
            UiMotionPreferences.ReduceMotion = true;
            MethodInfo reset = typeof(UiMotionPreferences).GetMethod(
                "ResetForSubsystemRegistration", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(reset);

            reset.Invoke(null, null);

            Assert.IsFalse(UiMotionPreferences.ReduceMotion);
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
        public void PrimaryScreenNavigation_RemainsLockedUntilFadeCheckCompletes()
        {
            CanvasGroup home = _host.GetComponent<CanvasGroup>();
            GameObject dailyObject = new GameObject("DailyScreen", typeof(RectTransform), typeof(CanvasGroup));
            dailyObject.transform.SetParent(_host.transform, false);
            CanvasGroup daily = dailyObject.GetComponent<CanvasGroup>();

            GameObject controllerObject = new GameObject("ScreenFlowController");
            controllerObject.transform.SetParent(_host.transform, false);
            controllerObject.SetActive(false); // Keep Awake from creating a scene camera in this isolated EditMode test.
            ScreenFlowController controller = controllerObject.AddComponent<ScreenFlowController>();
            SetField(controller, "homeScreen", home);
            SetField(controller, "dailyScreen", daily);
            SetField(controller, "_initialized", true);
            SetField(controller, "_currentScreen", ScreenFlowController.PrimaryScreen.Home);

            controller.ShowDaily();

            Assert.IsTrue(controller.IsTransitioning,
                "Navigation should remain locked while the primary-screen transition is active.");

            controller.ShowRanks();
            Assert.AreEqual(ScreenFlowController.PrimaryScreen.Daily, controller.CurrentScreen,
                "A second primary-screen request must be ignored while the first transition is active.");

            InvokeLateUpdate(controller);

            Assert.IsFalse(controller.IsTransitioning,
                "The next transition check should release the lock when reduced motion settles immediately.");
        }

        [Test]
        public void ResumeGameplay_DoesNotDismissPauseWhileTransitionIsActive()
        {
            GameObject controllerObject = new GameObject("ScreenFlowController");
            controllerObject.transform.SetParent(_host.transform, false);
            controllerObject.SetActive(false);
            ScreenFlowController controller = controllerObject.AddComponent<ScreenFlowController>();
            SetField(controller, "_currentModal", ScreenFlowController.ModalScreen.Pause);
            SetField(controller, "_transitioning", true);

            controller.ResumeGameplay();

            Assert.AreEqual(ScreenFlowController.ModalScreen.Pause, controller.CurrentModal,
                "A Resume action must not mutate the modal stack while its transition is active.");
            Assert.IsTrue(controller.IsTransitioning);
        }

        [Test]
        public void CompletionModal_CanOpenAsPartOfLockedGameplayNavigation()
        {
            GameObject modalObject = new GameObject("CompleteModal", typeof(RectTransform), typeof(CanvasGroup));
            modalObject.transform.SetParent(_host.transform, false);

            GameObject controllerObject = new GameObject("ScreenFlowController");
            controllerObject.transform.SetParent(_host.transform, false);
            controllerObject.SetActive(false);
            ScreenFlowController controller = controllerObject.AddComponent<ScreenFlowController>();
            SetField(controller, "completeModal", modalObject.GetComponent<CanvasGroup>());
            SetField(controller, "_transitioning", true);

            MethodInfo openModal = typeof(ScreenFlowController).GetMethod("OpenModal",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(openModal);
            openModal.Invoke(controller, new object[]
            {
                ScreenFlowController.ModalScreen.LevelComplete,
                true
            });

            Assert.AreEqual(ScreenFlowController.ModalScreen.LevelComplete, controller.CurrentModal,
                "The completion result must be allowed to appear as part of the coordinated Gameplay navigation.");
            Assert.IsTrue(controller.IsTransitioning,
                "The navigation lock must remain active while the primary screen and result modal settle.");
        }

        private static void SetField<T>(object target, string name, T value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Expected private field " + name);
            field.SetValue(target, value);
        }

        private static void InvokeLateUpdate(ScreenFlowController controller)
        {
            MethodInfo method = typeof(ScreenFlowController).GetMethod("LateUpdate",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method);
            method.Invoke(controller, null);
        }

        [Test]
        public void DisableDuringFade_SettlesCanvasGroupAtRequestedVisibility()
        {
            CanvasGroup group = _host.GetComponent<CanvasGroup>();
            group.alpha = 0.42f;
            CanvasGroupTransition transition = _host.AddComponent<CanvasGroupTransition>();
            SetField(transition, "_group", group);
            SetField(transition, "_hasTarget", true);
            SetField(transition, "_targetVisible", true);

            MethodInfo onDisable = typeof(CanvasGroupTransition).GetMethod(
                "OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(onDisable);
            onDisable.Invoke(transition, null);

            Assert.AreEqual(1f, group.alpha,
                "A disabled screen must not retain an intermediate fade alpha.");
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
