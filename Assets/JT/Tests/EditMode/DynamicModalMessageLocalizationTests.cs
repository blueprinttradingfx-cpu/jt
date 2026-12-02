using System.Collections.Generic;
using JT.Runtime.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace JT.Domain.Tests
{
    public sealed class DynamicModalMessageLocalizationTests
    {
        private GameObject _gameOverHost;
        private GameObject _hardHost;
        private GameOverLayout _gameOver;
        private HardDialogLayout _hard;

        [SetUp]
        public void SetUp()
        {
            UiTextCatalog.Reset();
            _gameOverHost = new GameObject("GameOverLocalizationTests", typeof(RectTransform));
            _hardHost = new GameObject("HardDialogLocalizationTests", typeof(RectTransform));
            _gameOver = _gameOverHost.AddComponent<GameOverLayout>();
            _gameOver.Build();
            _hard = _hardHost.AddComponent<HardDialogLayout>();
            _hard.Build();
        }

        [TearDown]
        public void TearDown()
        {
            if (_gameOverHost != null) Object.DestroyImmediate(_gameOverHost);
            if (_hardHost != null) Object.DestroyImmediate(_hardHost);
            UiTextCatalog.Reset();
        }

        [Test]
        public void GameOverMessage_RefreshesFromCurrentCatalog()
        {
            _gameOver.SetMessage("No moves left.");
            UiTextCatalog.SetTranslations(new Dictionary<string, string>
            {
                { "No moves left.", "No quedan movimientos." }
            });

            Assert.AreEqual("No quedan movimientos.", GetText(_gameOverHost, "Content/GameOverPanel/Message"));
        }

        [Test]
        public void HardDialogMessage_RefreshesFromCurrentCatalog()
        {
            _hard.SetMessage("This one is tricky!");
            UiTextCatalog.SetTranslations(new Dictionary<string, string>
            {
                { "This one is tricky!", "Este nivel es dificil." }
            });

            Assert.AreEqual("Este nivel es dificil.", GetText(_hardHost, "Content/HardPanel/Message"));
        }

        private static string GetText(GameObject host, string path)
        {
            return host.transform.Find(path).GetComponent<Text>().text;
        }
    }
}
