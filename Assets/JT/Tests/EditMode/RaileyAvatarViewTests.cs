using System;
using System.Text.RegularExpressions;
using System.Reflection;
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
        public void Disable_RestoresTransientHopPose()
        {
            _host = new GameObject("RaileyAvatarDisable", typeof(RectTransform));
            RaileyAvatarView avatar = _host.AddComponent<RaileyAvatarView>();
            var rigObject = new GameObject("Rig", typeof(RectTransform));
            rigObject.transform.SetParent(_host.transform, false);
            RectTransform rig = rigObject.GetComponent<RectTransform>();
            rig.anchoredPosition = new Vector2(18f, 27f);
            rig.localScale = Vector3.one * 1.12f;

            typeof(RaileyAvatarView).GetField("_rig",
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(avatar, rig);
            typeof(RaileyAvatarView).GetField("_hopping",
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(avatar, true);

            typeof(RaileyAvatarView).GetMethod("OnDisable",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(avatar, null);

            Assert.AreEqual(Vector2.zero, rig.anchoredPosition);
            Assert.AreEqual(Vector3.one, rig.localScale);
            Assert.IsFalse((bool)typeof(RaileyAvatarView).GetField("_hopping",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(avatar));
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
