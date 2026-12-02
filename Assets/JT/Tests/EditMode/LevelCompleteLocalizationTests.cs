using System.Collections.Generic;
using JT.Runtime.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace JT.Domain.Tests
{
    public sealed class LevelCompleteLocalizationTests
    {
        private GameObject _host;
        private LevelCompleteLayout _layout;

        [SetUp]
        public void SetUp()
        {
            UiTextCatalog.Reset();
            _host = new GameObject("LevelCompleteLocalizationTests", typeof(RectTransform));
            _layout = _host.AddComponent<LevelCompleteLayout>();
            _layout.Build();
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null) Object.DestroyImmediate(_host);
            UiTextCatalog.Reset();
        }

        [Test]
        public void DailyMode_RefreshesTitleAndActionFromCurrentCatalog()
        {
            _layout.SetDailyChallengeMode(true);
            UiTextCatalog.SetTranslations(new Dictionary<string, string>
            {
                { "DAILY COMPLETE!", "RETO DIARIO COMPLETADO" },
                { "Back to Daily", "VOLVER AL RETO" }
            });

            Assert.AreEqual("RETO DIARIO COMPLETADO", GetText("ResultPanel/Title"));
            Assert.AreEqual("VOLVER AL RETO", GetText("ResultPanel/NextLevelButton/NextLevelText"));
        }

        [Test]
        public void HardMode_RefreshesTitleActionAndDynamicRewardFromCurrentCatalog()
        {
            _layout.SetHardModeReward(15);
            UiTextCatalog.SetTranslations(new Dictionary<string, string>
            {
                { "HARD COMPLETE!", "MODO DIFICIL COMPLETADO" },
                { "Next Hard level", "SIGUIENTE NIVEL DIFICIL" },
                { "+25 +15", "+40 MONEDAS" }
            });

            Assert.AreEqual("MODO DIFICIL COMPLETADO", GetText("ResultPanel/Title"));
            Assert.AreEqual("SIGUIENTE NIVEL DIFICIL", GetText("ResultPanel/NextLevelButton/NextLevelText"));
            Assert.AreEqual("+40 MONEDAS", GetText("ResultPanel/Reward"));
        }

        private string GetText(string path)
        {
            return _host.transform.Find(path).GetComponent<Text>().text;
        }
    }
}
