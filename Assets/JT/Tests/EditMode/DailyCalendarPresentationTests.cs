using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Flow;

namespace JT.Domain.Tests
{
    public sealed class DailyCalendarPresentationTests
    {
        private GameObject _host;
        private SecondaryScreenLayout _layout;

        [SetUp]
        public void SetUp()
        {
            UiTextCatalog.Reset();
            _host = new GameObject("DailyCalendarPresentationTests", typeof(RectTransform));
            _layout = _host.AddComponent<SecondaryScreenLayout>();
            _layout.Configure(SecondaryScreenLayout.ScreenKind.Daily);
            _layout.Build();
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null) UnityEngine.Object.DestroyImmediate(_host);
            UiTextCatalog.Reset();
        }

        [Test]
        public void CompletedDatesMarkCalendarAndDisablePlayToday()
        {
            _layout.SetDailyChallengeState(
                new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc),
                3,
                new[] { "2026-12-01", "2026-12-02" },
                true);

            Transform content = _host.transform.Find("SafeAreaRoot/Content");
            Assert.That(content.Find("StreakMessage").GetComponent<RectTransform>().rect.height, Is.EqualTo(40f));
            Assert.That((Color32)content.Find("Day1").GetComponent<Image>().color, Is.EqualTo(new Color32(55, 214, 122, 255)));
            Assert.That((Color32)content.Find("Day2").GetComponent<Image>().color, Is.EqualTo(new Color32(55, 214, 122, 255)));
            Assert.That((Color32)content.Find("Day3").GetComponent<Image>().color, Is.EqualTo(new Color32(255, 251, 242, 255)),
                "The day after the completed current date is a future calendar day.");

            Button play = content.Find("PlayDailyButton").GetComponent<Button>();
            Assert.That(play.interactable, Is.False);
            Assert.That(content.Find("PlayDailyButton/Label").GetComponent<Text>().text, Is.EqualTo("COMPLETED"));
            Assert.That(content.Find("StreakMessage").GetComponent<Text>().text,
                Is.EqualTo("3 days in a row — well done!"));
        }

        [Test]
        public void IncompleteTodayKeepsPlayAvailableAndPromptsToMaintainStreak()
        {
            _layout.SetDailyChallengeState(
                new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc),
                2,
                new[] { "2026-12-01", "2026-12-02" },
                false);

            Transform content = _host.transform.Find("SafeAreaRoot/Content");
            Button play = content.Find("PlayDailyButton").GetComponent<Button>();
            Assert.That(play.interactable, Is.True);
            Assert.That(content.Find("PlayDailyButton/Label").GetComponent<Text>().text, Is.EqualTo("PLAY TODAY"));
            Assert.That(content.Find("StreakMessage").GetComponent<Text>().text,
                Is.EqualTo("2 days in a row — play today to keep it going!"));
        }

        [Test]
        public void ChangingMonthRebuildsCalendarAndHidesDatesOutsideNewMonth()
        {
            _layout.SetDailyChallengeState(
                new DateTime(2027, 1, 31, 0, 0, 0, DateTimeKind.Utc),
                1,
                new[] { "2027-01-31" },
                true);

            _layout.SetDailyChallengeState(
                new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                1,
                new[] { "2027-02-01" },
                true);

            Transform content = _host.transform.Find("SafeAreaRoot/Content");
            Assert.That(content.Find("Month").GetComponent<Text>().text,
                Is.EqualTo(DailyCalendarDateUtility.FormatUtcMonthLabel(new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc))));
            Assert.That(content.Find("Day28").gameObject.activeSelf, Is.True);
            Assert.That(content.Find("Day29").gameObject.activeSelf, Is.False);
            Assert.That(content.Find("Day30").gameObject.activeSelf, Is.False);
            Assert.That(content.Find("Day31").gameObject.activeSelf, Is.False);
            Assert.That((Color32)content.Find("Day1").GetComponent<Image>().color, Is.EqualTo(new Color32(55, 214, 122, 255)));
        }
    }
}
