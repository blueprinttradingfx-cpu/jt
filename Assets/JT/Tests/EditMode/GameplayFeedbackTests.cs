using JT.Runtime.Flow;
using NUnit.Framework;
using UnityEngine;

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
            });
        }
    }
}
