using JT.Runtime.Flow;
using System.Reflection;
using NUnit.Framework;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace JT.Domain.Tests
{
    public sealed class GameplayFeedbackTests
    {
        [Test]
        public void PlacementHover_ReportsValidity()
        {
            bool? seen = null;
            System.Action<bool> handler = valid => seen = valid;
            GameplayFeedback.PlacementHover += handler;
            try
            {
                GameplayFeedback.RaisePlacementHover(true);
                Assert.AreEqual(true, seen);
                GameplayFeedback.RaisePlacementHover(false);
                Assert.AreEqual(false, seen);
            }
            finally
            {
                GameplayFeedback.PlacementHover -= handler;
            }
        }

        [Test]
        public void PiecePlotted_CarriesPositionAndCompletion()
        {
            Vector3 position = Vector3.zero;
            bool completes = false;
            System.Action<Vector3, bool> handler = (p, c) => { position = p; completes = c; };
            GameplayFeedback.PiecePlotted += handler;
            try
            {
                GameplayFeedback.RaisePiecePlotted(new Vector3(1f, 2f, 3f), true);
                Assert.AreEqual(new Vector3(1f, 2f, 3f), position);
                Assert.IsTrue(completes);
            }
            finally
            {
                GameplayFeedback.PiecePlotted -= handler;
            }
        }

        [Test]
        public void PlacementUndone_NotifiesSubscribers()
        {
            int calls = 0;
            System.Action handler = () => calls++;
            GameplayFeedback.PlacementUndone += handler;
            try { GameplayFeedback.RaisePlacementUndone(); }
            finally { GameplayFeedback.PlacementUndone -= handler; }
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void ScreenChanged_And_GameOverShown_NotifySubscribers()
        {
            int screens = 0, gameOvers = 0;
            System.Action a = () => screens++;
            System.Action b = () => gameOvers++;
            GameplayFeedback.ScreenChanged += a;
            GameplayFeedback.GameOverShown += b;
            try
            {
                GameplayFeedback.RaiseScreenChanged();
                GameplayFeedback.RaiseGameOverShown();
            }
            finally
            {
                GameplayFeedback.ScreenChanged -= a;
                GameplayFeedback.GameOverShown -= b;
            }
            Assert.AreEqual(1, screens);
            Assert.AreEqual(1, gameOvers);
        }

        [Test]
        public void PlacementHover_ListenerExceptionDoesNotBlockOtherPresentationListeners()
        {
            bool laterListenerCalled = false;
            System.Action<bool> throwing = valid =>
                throw new System.InvalidOperationException("presentation listener failed");
            System.Action<bool> later = valid => laterListenerCalled = valid;
            GameplayFeedback.PlacementHover += throwing;
            GameplayFeedback.PlacementHover += later;
            try
            {
                LogAssert.Expect(LogType.Exception,
                    new Regex("^(System\\.)?InvalidOperationException: presentation listener failed"));
                Assert.DoesNotThrow(() => GameplayFeedback.RaisePlacementHover(true));
                Assert.IsTrue(laterListenerCalled,
                    "A failing presentation listener must not prevent later listeners from running.");
            }
            finally
            {
                GameplayFeedback.PlacementHover -= throwing;
                GameplayFeedback.PlacementHover -= later;
            }
        }

        [Test]
        public void SubsystemRegistration_ClearsStaticPresentationListeners()
        {
            int calls = 0;
            System.Action handler = () => calls++;
            GameplayFeedback.UiTapped += handler;

            MethodInfo reset = typeof(GameplayFeedback).GetMethod(
                "ResetForSubsystemRegistration", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(reset);
            reset.Invoke(null, null);

            GameplayFeedback.RaiseUiTapped();
            Assert.AreEqual(0, calls,
                "Static presentation listeners from a previous Play Mode session must not survive subsystem registration.");
        }

        [Test]
        public void Raising_WithNoSubscribers_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
            {
                GameplayFeedback.RaisePiecePicked();
                GameplayFeedback.RaisePieceRejected();
                GameplayFeedback.RaiseHintShown();
                GameplayFeedback.RaiseLevelRestarted();
                GameplayFeedback.RaiseLevelPresented();
                GameplayFeedback.RaiseUiTapped();
                GameplayFeedback.RaisePlacementUndone();
                GameplayFeedback.RaiseScreenChanged();
                GameplayFeedback.RaiseGameOverShown();
            });
        }
    }
}
