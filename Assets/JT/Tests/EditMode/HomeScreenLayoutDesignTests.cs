using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Flow;
using JT.Runtime.Presentation;

namespace JT.Domain.Tests
{
    public sealed class HomeScreenLayoutDesignTests
    {
        private GameObject _host;

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
                UnityEngine.Object.DestroyImmediate(_host);
        }


        [Test]
        public void HardModeButton_RaisesDedicatedNavigationEvent()
        {
            _host = new GameObject("HomeScreen", typeof(RectTransform));
            HomeScreenLayout layout = _host.AddComponent<HomeScreenLayout>();
            bool pressed = false;
            layout.HardPressed += () => pressed = true;

            Transform hardButton = _host.transform.Find("SafeAreaRoot/Content/HardButton");
            Assert.That(hardButton, Is.Not.Null);
            Assert.That(hardButton.GetComponent<Button>(), Is.Not.Null);
            hardButton.GetComponent<Button>().onClick.Invoke();

            Assert.That(pressed, Is.True);
        }

        [Test]
        public void DailyCard_UsesUtcDateAndReflectsPersistedCompletionProgress()
        {
            _host = new GameObject("HomeScreen", typeof(RectTransform));
            HomeScreenLayout layout = _host.AddComponent<HomeScreenLayout>();

            Transform safeArea = _host.transform.Find("SafeAreaRoot");
            Assert.That(safeArea, Is.Not.Null);
            Assert.That(safeArea.GetComponent<SafeAreaFitter>(), Is.Not.Null);

            Transform grid = _host.transform.Find("GridOverlay");
            Assert.That(grid, Is.Not.Null);
            Assert.That(grid.childCount, Is.EqualTo(29));

            DateTime today = DateTime.UtcNow.Date;
            Text month = _host.transform.Find("SafeAreaRoot/Content/DailyCard/Date/Month").GetComponentInChildren<Text>();
            Text day = _host.transform.Find("SafeAreaRoot/Content/DailyCard/Date/Day").GetComponentInChildren<Text>();
            Assert.That(month.text, Is.EqualTo(today.ToString("MMM").ToUpperInvariant()));
            Assert.That(day.text, Is.EqualTo(today.Day.ToString()));

            layout.SetDailyProgress(40, 40);
            Text progress = _host.transform.Find("SafeAreaRoot/Content/DailyCard/ProgressPill/Progress")
                .GetComponentInChildren<Text>();
            Assert.That(progress.text, Is.EqualTo("40/40"));
        }
    }
}