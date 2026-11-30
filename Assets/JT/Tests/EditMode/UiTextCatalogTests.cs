using System.Collections.Generic;
using JT.Runtime.Flow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace JT.Domain.Tests
{
    public sealed class UiTextCatalogTests
    {
        private GameObject _host;
        private Text _text;

        [SetUp]
        public void SetUp()
        {
            UiTextCatalog.Reset();
            _host = new GameObject("LocalizedUiTextTests", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            _text = _host.GetComponent<Text>();
            LocalizedUiText.Bind(_text, "PLAY");
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null) Object.DestroyImmediate(_host);
            UiTextCatalog.Reset();
        }

        [Test]
        public void Resolve_WhenNoTranslation_ReturnsSourceCopy()
        {
            Assert.AreEqual("PLAY", _text.text);
            Assert.AreEqual("Unknown key", UiTextCatalog.Resolve("Unknown key"));
        }

        [Test]
        public void BoundText_RefreshesWhenTranslationsChange()
        {
            UiTextCatalog.SetTranslations(new Dictionary<string, string>
            {
                { "PLAY", "JUGAR" }
            });

            Assert.AreEqual("JUGAR", _text.text);
        }

        [Test]
        public void BoundText_CanReplaceItsSourceForDynamicStatusMessages()
        {
            LocalizedUiText.Bind(_text, "LEVEL RESTARTED");

            Assert.AreEqual("LEVEL RESTARTED", _text.text);
        }

        [Test]
        public void Reset_RestoresSourceCopyAndRefreshesActiveBindings()
        {
            UiTextCatalog.SetTranslations(new Dictionary<string, string>
            {
                { "PLAY", "JUGAR" }
            });
            Assert.AreEqual("JUGAR", _text.text);

            UiTextCatalog.Reset();

            Assert.AreEqual("PLAY", _text.text);
        }

        [Test]
        public void FormattedBinding_UsesTranslatedTemplateAndRuntimeArguments()
        {
            UiTextCatalog.SetTranslations(new Dictionary<string, string>
            {
                { "LEVEL {0}", "NIVEL {0}" }
            });

            LocalizedUiText.BindFormat(_text, "LEVEL {0}", 12);

            Assert.AreEqual("NIVEL 12", _text.text);
        }

        [Test]
        public void MalformedTranslatedTemplate_FallsBackToSourceFormat()
        {
            UiTextCatalog.SetTranslations(new Dictionary<string, string>
            {
                { "LEVEL {0}", "NIVEL {" }
            });

            LocalizedUiText.BindFormat(_text, "LEVEL {0}", 12);

            Assert.AreEqual("LEVEL 12", _text.text);
        }

        [Test]
        public void MissingOrEmptyTranslation_FallsBackToSourceCopy()
        {
            UiTextCatalog.SetTranslations(new Dictionary<string, string>
            {
                { "PLAY", string.Empty }
            });

            Assert.AreEqual("PLAY", _text.text);
        }
    }
}
