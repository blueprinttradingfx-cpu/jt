using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using JT.Runtime.Presentation;

namespace JT.Domain.Tests
{
    public sealed class RaileyAvatarViewTests
    {
        private GameObject _host;

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
                UnityEngine.Object.DestroyImmediate(_host);
        }

        [Test]
        public void Tap_ListenerExceptionDoesNotBlockLaterSubscribers()
        {
            _host = new GameObject("RaileyAvatarEventIsolation", typeof(RectTransform));
            RaileyAvatarView avatar = _host.AddComponent<RaileyAvatarView>();
            bool laterCalled = false;
            avatar.Tapped += () => throw new InvalidOperationException("UI callback failure");
            avatar.Tapped += () => laterCalled = true;
            LogAssert.Expect(LogType.Exception, new Regex("UI callback failure"));

            avatar.OnPointerClick(new PointerEventData(null));

            Assert.That(laterCalled, Is.True);
        }
    }
}
