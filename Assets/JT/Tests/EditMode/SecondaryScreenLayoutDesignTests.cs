using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using JT.Runtime.Flow;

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
                Object.DestroyImmediate(_host);
        }

        private void Build(SecondaryScreenLayout.ScreenKind kind)
        {
            _host = new GameObject("SecondaryScreen", typeof(RectTransform));
            _layout = _host.AddComponent<SecondaryScreenLayout>();
            _layout.Configure(kind);
            _layout.Build();
        }

        [Test]
        public void Settings_UsesModalCardWithoutSecondaryHeader_AndCloseRaisesBack()
        {
            Build(SecondaryScreenLayout.ScreenKind.Settings);

            Transform content = _host.transform.Find("Content");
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
        public void Shop_OnlyBuildsRetainedOffers_AndUsesTwoColumnLayout()
        {
            Build(SecondaryScreenLayout.ScreenKind.Shop);

            Transform content = _host.transform.Find("Content");
            Transform hints = content.Find("Hintsx5Card");
            Transform removeAds = content.Find("RemoveadsCard");

            Assert.That(hints, Is.Not.Null);
            Assert.That(removeAds, Is.Not.Null);
            Assert.That(content.Find("SwapCard"), Is.Null);
            Assert.That(content.Find("BombCard"), Is.Null);
            Assert.That(((RectTransform)hints).anchoredPosition, Is.EqualTo(new Vector2(20f, -110f)));
            Assert.That(((RectTransform)removeAds).anchoredPosition, Is.EqualTo(new Vector2(205f, -110f)));
        }

        [Test]
        public void Daily_UsesMockupCalendarAndStreakPositionsWithoutWeekdayHeader()
        {
            Build(SecondaryScreenLayout.ScreenKind.Daily);

            Transform content = _host.transform.Find("Content");
            Assert.That(content.Find("Month"), Is.Not.Null);
            Assert.That(content.Find("Weekday0"), Is.Null);
            Assert.That(((RectTransform)content.Find("Month")).anchoredPosition.y, Is.EqualTo(-96f));
            Assert.That(((RectTransform)content.Find("StreakCard")).anchoredPosition.y, Is.EqualTo(-440f));
            Assert.That(((RectTransform)content.Find("PlayDailyButton")).anchoredPosition.y, Is.EqualTo(-640f));
        }
    }
}