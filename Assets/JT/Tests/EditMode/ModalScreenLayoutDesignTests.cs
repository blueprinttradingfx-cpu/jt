using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.TestTools;
using JT.Runtime.Flow;

namespace JT.Domain.Tests
{
    public sealed class ModalScreenLayoutDesignTests
    {
        private GameObject _host;

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
                Object.DestroyImmediate(_host);
        }

        private static void ThrowUiObserver()
        {
            throw new InvalidOperationException("UI callback failure");
        }

        private void CreateHost(string name)
        {
            _host = new GameObject(name, typeof(RectTransform));
        }

        [Test]
        public void LevelComplete_BuildsResultPanelStarsRewardAndNextAction()
        {
            CreateHost("LevelComplete");
            LevelCompleteLayout layout = _host.AddComponent<LevelCompleteLayout>();
            layout.Build();

            Transform panel = _host.transform.Find("ResultPanel");
            Assert.That(panel, Is.Not.Null);
            Assert.That(_host.transform.Find("Dim"), Is.Not.Null);
            Assert.That(panel.Find("Railey"), Is.Not.Null);
            Assert.That(panel.Find("Star0"), Is.Not.Null);
            Assert.That(panel.Find("Star1"), Is.Not.Null);
            Assert.That(panel.Find("Star2"), Is.Not.Null);
            Assert.That(panel.Find("Reward"), Is.Not.Null);
            Color panelColor = panel.GetComponent<Image>().color;
            Assert.That(UiAccessibilityAudit.MeetsTextContrast(
                panel.Find("Title").GetComponent<Text>().color, panelColor, true), Is.True);
            Assert.That(UiAccessibilityAudit.MeetsTextContrast(
                panel.Find("Reward").GetComponent<Text>().color, panelColor, true), Is.True);

            bool nextPressed = false;
            layout.NextLevelPressed += ThrowUiObserver;
            layout.NextLevelPressed += () => nextPressed = true;
            LogAssert.Expect(LogType.Exception, new Regex("UI callback failure"));
            panel.Find("NextLevelButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(nextPressed, Is.True);

            layout.SetDailyChallengeMode(true);
            Assert.That(panel.Find("Title").GetComponent<Text>().text, Is.EqualTo("DAILY COMPLETE!"));
            Assert.That(panel.Find("NextLevelButton/NextLevelText").GetComponent<Text>().text,
                Is.EqualTo("Back to Daily"));
            Assert.That(panel.Find("Reward").GetComponent<Text>().text, Is.EqualTo("+25"));

            layout.SetHardModeReward(15);
            Assert.That(panel.Find("Title").GetComponent<Text>().text, Is.EqualTo("HARD COMPLETE!"));
            Assert.That(panel.Find("NextLevelButton/NextLevelText").GetComponent<Text>().text,
                Is.EqualTo("Next Hard level"));
            Assert.That(panel.Find("Reward").GetComponent<Text>().text, Is.EqualTo("+25 +15"));
        }

        [Test]
        public void DailyCompletionAction_ReturnsToCalendarOnlyAfterDurableDailyCompletion()
        {
            Assert.That(ScreenFlowController.ShouldReturnToDailyCalendar(true, true), Is.True);
            Assert.That(ScreenFlowController.ShouldReturnToDailyCalendar(true, false), Is.False);
            Assert.That(ScreenFlowController.ShouldReturnToDailyCalendar(false, true), Is.False);
            Assert.That(ScreenFlowController.ShouldReturnToDailyCalendar(false, false), Is.False);
        }

        [Test]
        public void HardDialog_UsesApprovedCopyAndRaisesConfirmAction()
        {
            CreateHost("HardDialog");
            HardDialogLayout layout = _host.AddComponent<HardDialogLayout>();
            layout.Build();

            Transform panel = _host.transform.Find("Content/HardPanel");
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.Find("Railey"), Is.Not.Null);
            Assert.That(panel.Find("Title").GetComponent<Text>().text, Is.EqualTo("HARD LEVEL"));
            Assert.That(panel.Find("Message").GetComponent<Text>().text,
                Does.Contain("Numbered tiles"));
            Assert.That(UiAccessibilityAudit.MeetsTextContrast(
                panel.Find("ConfirmButton/Label").GetComponent<Text>().color,
                panel.Find("ConfirmButton").GetComponent<Image>().color, false), Is.True);

            layout.SetMessage("Updated Hard instructions");
            Assert.That(panel.Find("Message").GetComponent<Text>().text,
                Is.EqualTo("Updated Hard instructions"));

            bool confirmed = false;
            layout.ConfirmPressed += ThrowUiObserver;
            layout.ConfirmPressed += () => confirmed = true;
            LogAssert.Expect(LogType.Exception, new Regex("UI callback failure"));
            panel.Find("ConfirmButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(confirmed, Is.True);
        }

        [Test]
        public void GameOver_UsesRetryAndHomeActionsWithoutInventedScoreRows()
        {
            CreateHost("GameOver");
            GameOverLayout layout = _host.AddComponent<GameOverLayout>();
            layout.Build();

            Transform panel = _host.transform.Find("Content/GameOverPanel");
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.Find("Railey"), Is.Not.Null);
            Assert.That(panel.Find("Title").GetComponent<Text>().text, Is.EqualTo("GAME OVER"));
            Assert.That(panel.Find("Message").GetComponent<Text>().text,
                Is.EqualTo("No room left for your cats"));
            Assert.That(panel.Find("Score"), Is.Null);
            Assert.That(panel.Find("BestScore"), Is.Null);

            layout.SetMessage("No valid placements remain");
            Assert.That(panel.Find("Message").GetComponent<Text>().text,
                Is.EqualTo("No valid placements remain"));

            bool retry = false;
            bool home = false;
            layout.RetryPressed += ThrowUiObserver;
            layout.RetryPressed += () => retry = true;
            layout.HomePressed += () => home = true;
            LogAssert.Expect(LogType.Exception, new Regex("UI callback failure"));
            panel.Find("RetryButton").GetComponent<Button>().onClick.Invoke();
            panel.Find("HomeButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(retry, Is.True);
            Assert.That(home, Is.True);
        }

        [Test]
        public void RemoveAds_ExplainsUnavailableStoreAndDoesNotExposeFakePurchase()
        {
            CreateHost("RemoveAds");
            RemoveAdsLayout layout = _host.AddComponent<RemoveAdsLayout>();
            layout.Build();

            Transform panel = _host.transform.Find("Content/RemoveAdsPanel");
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.Find("Title").GetComponent<Text>().text, Is.EqualTo("REMOVE ADS"));
            Assert.That(panel.Find("PurchaseUnavailable").GetComponentInChildren<Text>().text,
                Is.EqualTo("STORE NOT CONNECTED"));
            Assert.That(panel.Find("PurchaseUnavailable").GetComponent<Button>(), Is.Null);
            Assert.That(panel.Find("RestoreUnavailable").GetComponent<Text>().text,
                Does.Contain("unavailable"));

            bool closed = false;
            layout.ClosePressed += ThrowUiObserver;
            layout.ClosePressed += () => closed = true;
            LogAssert.Expect(LogType.Exception, new Regex("UI callback failure"));
            _host.transform.Find("Content/CloseButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(closed, Is.True);
        }

        [Test]
        public void Pause_ProvidesResumeRestartAndHomeActions()
        {
            CreateHost("Pause");
            PauseScreenLayout layout = _host.AddComponent<PauseScreenLayout>();
            layout.Build();

            bool resumed = false;
            bool restarted = false;
            bool returnedHome = false;
            layout.ResumePressed += ThrowUiObserver;
            layout.ResumePressed += () => resumed = true;
            layout.RestartPressed += () => restarted = true;
            layout.HomePressed += () => returnedHome = true;

            LogAssert.Expect(LogType.Exception, new Regex("UI callback failure"));
            _host.transform.Find("Content/ResumeButton").GetComponent<Button>().onClick.Invoke();
            _host.transform.Find("Content/RestartButton").GetComponent<Button>().onClick.Invoke();
            _host.transform.Find("Content/HomeButton").GetComponent<Button>().onClick.Invoke();

            Assert.That(resumed, Is.True);
            Assert.That(restarted, Is.True);
            Assert.That(returnedHome, Is.True);
            Assert.That(_host.transform.Find("Content/PausePanel"), Is.Not.Null);
            Assert.That(_host.transform.Find("Dimmer"), Is.Not.Null);
        }
    }
}
