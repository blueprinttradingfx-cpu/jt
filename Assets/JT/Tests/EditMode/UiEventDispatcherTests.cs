using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using JT.Runtime.Presentation;

namespace JT.Domain.Tests
{
    public sealed class UiEventDispatcherTests
    {
        private GameObject _context;

        [SetUp]
        public void SetUp()
        {
            _context = new GameObject("UiEventDispatcherTestContext");
        }

        [TearDown]
        public void TearDown()
        {
            if (_context != null)
                UnityEngine.Object.DestroyImmediate(_context);
        }

        [Test]
        public void Raise_WithNoSubscribers_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => UiEventDispatcher.Raise(null, _context));
        }


        [Test]
        public void RaiseTyped_ListenerExceptionDoesNotBlockLaterSubscribers()
        {
            string laterValue = null;
            Action<string> throwing = value =>
                throw new InvalidOperationException("typed UI observer failed");
            Action<string> later = value => laterValue = value;

            LogAssert.Expect(LogType.Exception, new Regex("typed UI observer failed"));

            UiEventDispatcher.Raise(throwing + later, "leaderboard ready", _context);

            Assert.AreEqual("leaderboard ready", laterValue);
        }

        [Test]
        public void Raise_ListenerExceptionDoesNotBlockLaterSubscribers()
        {
            int laterCalls = 0;
            Action throwing = () => throw new InvalidOperationException("UI observer failed");
            Action later = () => laterCalls++;

            LogAssert.Expect(LogType.Exception, new Regex("UI observer failed"));

            UiEventDispatcher.Raise(throwing + later, _context);

            Assert.AreEqual(1, laterCalls,
                "A failing UI observer must not prevent later subscribers from receiving the event.");
        }
    }
}
