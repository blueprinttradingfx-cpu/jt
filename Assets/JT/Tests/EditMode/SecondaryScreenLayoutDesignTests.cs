using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Flow;
using JT.Runtime.Presentation;

namespace JT.Domain.Tests
{
    public sealed class SecondaryScreenLayoutDesignTests
    {
        private GameObject _host;
        private SecondaryScreenLayout _layout;

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
                UnityEngine.Object.DestroyImmediate(_host);
        }

        private void Build(SecondaryScreenLayout.ScreenKind kind)
        {
            _host = new GameObject("SecondaryScreen", typeof(RectTransform));
            _layout = _host.AddComponent<SecondaryScreenLayout>();
            _layout.Configure(kind);
            _layout.Build();
            Transform safeArea = _host.transform.Find("SafeAreaRoot");
            Assert.That(safeArea, Is.Not.Null);
            Assert.That(safeArea.GetComponent<SafeAreaFitter>(), Is.Not.Null);
        }

        [Test]
        public void Settings_UsesModalCardWithoutSecondaryHeader_AndCloseRaisesBack()
        {
            Build(SecondaryScreenLayout.ScreenKind.Settings);

            Transform content = _host.transform.Find("SafeAreaRoot/Content");
            Assert.That(content, Is.Not.Null);
            Assert.That(content.Find("BackButton"), Is.Null);
            Assert.That(content.Find("CurrencyChip"), Is.Null);
            Assert.That(content.Find("SettingsCard/Language"), Is.Not.Null);
            Assert.That(content.Find("SettingsCard/LanguageValue"), Is.Not.Null);

            bool closed = false;
            _layout.BackPressed += () => closed = true;
            Button close = content.Find("SettingsCard/CloseButton").GetComponent<Button>();
            Assert.That(close, Is.Not.Null);
            close.onClick.Invoke();
            Assert.That(closed, Is.True);
        }

        [Test]
        public void Settings_ShowsAndClearsPreferenceSaveFailureStatus()
        {
            Build(SecondaryScreenLayout.ScreenKind.Settings);

            Transform status = _host.transform.Find(
                "SafeAreaRoot/Content/SettingsCard/SettingsStatus");
            Assert.That(status, Is.Not.Null);
            Text label = status.GetComponent<Text>();
            Assert.That(label, Is.Not.Null);
            Assert.That(label.text, Is.Empty);

            _layout.SetAudioSettingsStatus("Couldn't save settings. Try again.");
            Assert.That(label.text, Is.EqualTo("Couldn't save settings. Try again."));

            _layout.SetAudioSettingsStatus(string.Empty);
            Assert.That(label.text, Is.Empty);
        }

        [Test]
        public void ShopConfirmation_UsesFullScreenDimmerAndCanBeDismissed()
        {
            Build(SecondaryScreenLayout.ScreenKind.Shop);
            _layout.ShowShopConfirmation(PowerUpKind.Hint, 150, 5);

            Transform overlay = _host.transform.Find("ShopPurchaseConfirmation");
            Assert.That(overlay, Is.Not.Null);
            Assert.That(overlay.Find("SafeAreaRoot/Content/Dialog"), Is.Not.Null);

            RectTransform backdrop = overlay.GetComponent<RectTransform>();
            Assert.That(backdrop.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(backdrop.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(_layout.TryCloseShopConfirmation(), Is.True);
            Assert.That(_host.transform.Find("ShopPurchaseConfirmation"), Is.Null);
            Assert.That(_layout.TryCloseShopConfirmation(), Is.False);
        }

        [Test]
        public void Ranks_ExposesNativeTodayAndAllTimeLeaderboardActions()
        {
            Build(SecondaryScreenLayout.ScreenKind.Ranks);

            Transform content = _host.transform.Find("SafeAreaRoot/Content");
            Assert.That(content.Find("RankTabs/TodayButton"), Is.Not.Null);
            Assert.That(content.Find("RankTabs/AllTimeButton"), Is.Not.Null);
            Assert.That(content.Find("Heading").GetComponent<Text>().text,
                Is.EqualTo("Global Leaderboards"));
            Assert.That(content.Find("Message").GetComponent<Text>().text,
                Does.Contain("highest normal level completed"));
            Assert.That(content.Find("Message").GetComponent<Text>().text,
                Does.Contain("Google Play Games rankings"));
            Assert.That(content.Find("NoFakeScores").GetComponent<Text>().text,
                Does.Contain("Google Play Games"));

            Text allTimeLabel = content.Find("RankTabs/AllTimeButton/Label").GetComponent<Text>();
            Image allTimeFace = content.Find("RankTabs/AllTimeButton").GetComponent<Image>();
            Assert.That(UiAccessibilityAudit.MeetsTextContrast(allTimeLabel.color, allTimeFace.color, false), Is.True,
                "The unselected All Time tab must retain readable dark text on its pale face.");
            Text activeNavLabel = content.Find("NavRANKS/Text").GetComponent<Text>();
            Image activeNavFace = content.Find("NavRANKS").GetComponent<Image>();
            Assert.That(UiAccessibilityAudit.MeetsTextContrast(activeNavLabel.color, activeNavFace.color, false), Is.True,
                "The active navigation label must meet normal-text contrast.");

            LeaderboardPeriod selected = LeaderboardPeriod.Today;
            int selectionCount = 0;
            _layout.LeaderboardSelected += period =>
            {
                selected = period;
                selectionCount++;
            };

            content.Find("RankTabs/TodayButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(selected, Is.EqualTo(LeaderboardPeriod.Today));
            content.Find("RankTabs/AllTimeButton").GetComponent<Button>().onClick.Invoke();
            Assert.That(selected, Is.EqualTo(LeaderboardPeriod.AllTime));
            Assert.That(selectionCount, Is.EqualTo(2));
            Assert.That(content.Find("RankTabs/AllTimeButton").GetComponent<Image>().color,
                Is.EqualTo(new Color(152f / 255f, 89f / 255f, 44f / 255f, 1f)));
            Assert.That(content.Find("RankTabs/AllTimeButton/Label").GetComponent<Text>().color,
                Is.EqualTo(new Color(1f, 251f / 255f, 242f / 255f, 1f)));
            Assert.That(UiAccessibilityAudit.MeetsTextContrast(
                content.Find("RankTabs/AllTimeButton/Label").GetComponent<Text>().color,
                content.Find("RankTabs/AllTimeButton").GetComponent<Image>().color, false), Is.True);

            _layout.SetLeaderboardStatus("Test status");
            Assert.That(content.Find("LeaderboardStatus").GetComponent<Text>().text,
                Is.EqualTo("Test status"));
        }

        [Test]
        public void Shop_OnlyBuildsHintOffer_CenteredWithoutRemovedOffers()
        {
            Build(SecondaryScreenLayout.ScreenKind.Shop);

            Transform content = _host.transform.Find("SafeAreaRoot/Content");
            Transform hints = content.Find("Hintsx5Card");

            Assert.That(hints, Is.Not.Null);
            Assert.That(content.Find("RemoveadsCard"), Is.Null);
            Assert.That(content.Find("SwapCard"), Is.Null);
            Assert.That(content.Find("BombCard"), Is.Null);
            Assert.That(((RectTransform)hints).anchoredPosition, Is.EqualTo(new Vector2(112f, -110f)));
            Assert.That(hints.Find("Name").GetComponent<Text>().text, Is.EqualTo("Hints ×5"));
            Assert.That(hints.Find("Action/Text").GetComponent<Text>().text,
                Is.EqualTo(GameProgression.HintPackCost.ToString("N0")));
        }

        [Test]
        public void Daily_RebuildsCalendarWhenUtcMonthChanges()
        {
            Build(SecondaryScreenLayout.ScreenKind.Daily);

            FieldInfo dateField = typeof(SecondaryScreenLayout).GetField(
                "_dailyUtcDate", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo update = typeof(SecondaryScreenLayout).GetMethod(
                "Update", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(dateField, Is.Not.Null);
            Assert.That(update, Is.Not.Null);

            DateTime today = DateTime.UtcNow.Date;
            dateField.SetValue(_layout, today.AddMonths(-1));
            update.Invoke(_layout, null);

            int expectedDays = DateTime.DaysInMonth(today.Year, today.Month);
            Transform content = _host.transform.Find("SafeAreaRoot/Content");
            for (int day = 1; day <= 31; day++)
            {
                Transform tile = content.Find("Day" + day);
                if (day <= expectedDays)
                {
                    Assert.That(tile, Is.Not.Null, "Current calendar day " + day + " must exist.");
                    Assert.That(tile.gameObject.activeSelf, Is.True);
                }
                else if (tile != null)
                {
                    Assert.That(tile.gameObject.activeSelf, Is.False,
                        "A stale day tile must be hidden after a shorter month begins.");
                }
            }
        }

        [Test]
        public void Daily_UsesMockupCalendarAndStreakPositionsWithoutWeekdayHeader()
        {
            Build(SecondaryScreenLayout.ScreenKind.Daily);

            Transform content = _host.transform.Find("SafeAreaRoot/Content");
            Assert.That(content.Find("Month"), Is.Not.Null);
            Assert.That(content.Find("Weekday0"), Is.Null);
            Assert.That(((RectTransform)content.Find("Month")).anchoredPosition.y, Is.EqualTo(-96f));
            Assert.That(((RectTransform)content.Find("StreakCard")).anchoredPosition.y, Is.EqualTo(-440f));
            Assert.That(((RectTransform)content.Find("PlayDailyButton")).anchoredPosition.y, Is.EqualTo(-640f));
        }
    }
}