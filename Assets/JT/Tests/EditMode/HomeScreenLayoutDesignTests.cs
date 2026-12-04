using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.TestTools;
using JT.Runtime.Flow;
using JT.Runtime.Presentation;

namespace JT.Domain.Tests
{
    public sealed class HomeScreenLayoutDesignTests
    {
        private GameObject _host;

        [SetUp]
        public void SetUp()
        {
            UiTextCatalog.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
                UnityEngine.Object.DestroyImmediate(_host);
            UiTextCatalog.Reset();
        }


        [Test]
        public void DailyCard_EventListenerExceptionDoesNotBlockLaterSubscribers()
        {
            _host = new GameObject("HomeScreenEventIsolation", typeof(RectTransform));
            HomeScreenLayout layout = _host.AddComponent<HomeScreenLayout>();
            layout.Build();

            bool laterCalled = false;
            layout.DailyPressed += () => throw new InvalidOperationException("UI callback failure");
            layout.DailyPressed += () => laterCalled = true;
            LogAssert.Expect(LogType.Exception, new Regex("UI callback failure"));

            _host.transform.Find("SafeAreaRoot/Content/DailyCard")
                .GetComponent<Button>().onClick.Invoke();

            Assert.That(laterCalled, Is.True);
        }

        [Test]
        public void DailyCard_UsesUtcDateAndReflectsPersistedCompletionProgress()
        {
            _host = new GameObject("HomeScreen", typeof(RectTransform));
            HomeScreenLayout layout = _host.AddComponent<HomeScreenLayout>();
            layout.Build();

            Transform safeArea = _host.transform.Find("SafeAreaRoot");
            Assert.That(safeArea, Is.Not.Null);
            Assert.That(safeArea.GetComponent<SafeAreaFitter>(), Is.Not.Null);

            Transform grid = _host.transform.Find("SafeAreaRoot/Content/GridOverlay");
            Assert.That(grid, Is.Not.Null);
            Assert.That(grid.childCount, Is.EqualTo(29));

            DateTime today = DateTime.UtcNow.Date;
            Text month = _host.transform.Find("SafeAreaRoot/Content/DailyCard/Date/Month").GetComponentInChildren<Text>();
            Text day = _host.transform.Find("SafeAreaRoot/Content/DailyCard/Date/Day").GetComponentInChildren<Text>();
            Assert.That(month.text, Is.EqualTo(today.ToString("MMM").ToUpperInvariant()));
            Assert.That(day.text, Is.EqualTo(today.Day.ToString()));

            layout.SetDailyProgress(today, 40, 40);
            Text progress = _host.transform.Find("SafeAreaRoot/Content/DailyCard/ProgressPill/Progress")
                .GetComponentInChildren<Text>();
            Assert.That(progress.text, Is.EqualTo("40/40"));
        }

        [Test]
        public void DailyCardAppliesDateAndCompletionProgressFromOneUtcSnapshot()
        {
            _host = new GameObject("HomeScreenDailySnapshot", typeof(RectTransform));
            HomeScreenLayout layout = _host.AddComponent<HomeScreenLayout>();
            layout.Build();

            layout.SetDailyProgress(new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc), 40, 40);
            Text month = _host.transform.Find("SafeAreaRoot/Content/DailyCard/Date/Month").GetComponentInChildren<Text>();
            Text day = _host.transform.Find("SafeAreaRoot/Content/DailyCard/Date/Day").GetComponentInChildren<Text>();
            Text progress = _host.transform.Find("SafeAreaRoot/Content/DailyCard/ProgressPill/Progress").GetComponentInChildren<Text>();
            Assert.That(month.text, Is.EqualTo("FEB"));
            Assert.That(day.text, Is.EqualTo("1"));
            Assert.That(progress.text, Is.EqualTo("40/40"));

            layout.SetDailyProgress(new DateTime(2027, 3, 1, 0, 0, 0, DateTimeKind.Utc), 0, 40);
            Assert.That(month.text, Is.EqualTo("MAR"));
            Assert.That(day.text, Is.EqualTo("1"));
            Assert.That(progress.text, Is.EqualTo("0/40"));
        }
    }
}