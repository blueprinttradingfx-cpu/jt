using System;
using UnityEngine;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Presentation-only event hub for gameplay moments. Game logic raises these after it has
    /// already decided the outcome; listeners (sound, mascot, effects) never change game state.
    /// Subscribe in OnEnable and unsubscribe in OnDisable.
    /// </summary>
    public static class GameplayFeedback
    {
        // Unity can enter Play Mode without a domain reload. Clear static listeners
        // from the previous session before scene objects subscribe again.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForSubsystemRegistration()
        {
            PiecePicked = null;
            PlacementHover = null;
            PiecePlotted = null;
            PieceRejected = null;
            HintShown = null;
            LevelRestarted = null;
            LevelPresented = null;
            PlacementUndone = null;
            ScreenChanged = null;
            GameOverShown = null;
            UiTapped = null;
        }

        /// <summary>A piece was lifted from the tray.</summary>
        public static event Action PiecePicked;

        /// <summary>While dragging, the preview over the board changed to valid (true) or invalid (false).</summary>
        public static event Action<bool> PlacementHover;

        /// <summary>A piece was committed to the board. Arguments: piece world position, whether it finished the level.</summary>
        public static event Action<Vector3, bool> PiecePlotted;

        /// <summary>A dropped piece was rejected and returned to the tray.</summary>
        public static event Action PieceRejected;

        /// <summary>A hint was shown.</summary>
        public static event Action HintShown;

        /// <summary>The player restarted the current level.</summary>
        public static event Action LevelRestarted;

        /// <summary>A level or restarted level has been laid out on the board.</summary>
        public static event Action LevelPresented;

        /// <summary>The last placed piece was taken back to the tray.</summary>
        public static event Action PlacementUndone;

        /// <summary>The player moved to another screen or opened a dialog.</summary>
        public static event Action ScreenChanged;

        /// <summary>The Game Over dialog opened.</summary>
        public static event Action GameOverShown;

        /// <summary>A UI button was pressed.</summary>
        public static event Action UiTapped;

        /// <summary>A rating star popped in on the result panel (zero-based index).</summary>
        public static event Action<int> StarAwarded;

        /// <summary>The result panel's coin reward was shown.</summary>
        public static event Action CoinsGained;

        /// <summary>A shop purchase was confirmed.</summary>
        public static event Action PurchaseConfirmed;

        /// <summary>A Settings switch changed; the argument is its new state.</summary>
        public static event Action<bool> SettingToggled;

        /// <summary>The Hard level warning dialog appeared.</summary>
        public static event Action HardWarned;

        public static void RaiseStarAwarded(int index) => InvokeSafely(StarAwarded, index);
        public static void RaiseCoinsGained() => InvokeSafely(CoinsGained);
        public static void RaisePurchaseConfirmed() => InvokeSafely(PurchaseConfirmed);
        public static void RaiseSettingToggled(bool on) => InvokeSafely(SettingToggled, on);
        public static void RaiseHardWarned() => InvokeSafely(HardWarned);

        public static void RaisePiecePicked() => InvokeSafely(PiecePicked);
        public static void RaisePlacementHover(bool valid) => InvokeSafely(PlacementHover, valid);
        public static void RaisePiecePlotted(Vector3 worldPosition, bool completesLevel) =>
            InvokeSafely(PiecePlotted, worldPosition, completesLevel);
        public static void RaisePieceRejected() => InvokeSafely(PieceRejected);
        public static void RaiseHintShown() => InvokeSafely(HintShown);
        public static void RaiseLevelRestarted() => InvokeSafely(LevelRestarted);
        public static void RaiseLevelPresented() => InvokeSafely(LevelPresented);
        public static void RaisePlacementUndone() => InvokeSafely(PlacementUndone);
        public static void RaiseScreenChanged() => InvokeSafely(ScreenChanged);
        public static void RaiseGameOverShown() => InvokeSafely(GameOverShown);
        public static void RaiseUiTapped() => InvokeSafely(UiTapped);

        private static void InvokeSafely(Action handlers)
        {
            if (handlers == null) return;
            foreach (Delegate callback in handlers.GetInvocationList())
            {
                try { ((Action)callback)(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }

        private static void InvokeSafely<T>(Action<T> handlers, T value)
        {
            if (handlers == null) return;
            foreach (Delegate callback in handlers.GetInvocationList())
            {
                try { ((Action<T>)callback)(value); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }

        private static void InvokeSafely<T1, T2>(Action<T1, T2> handlers, T1 first, T2 second)
        {
            if (handlers == null) return;
            foreach (Delegate callback in handlers.GetInvocationList())
            {
                try { ((Action<T1, T2>)callback)(first, second); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }
    }
}
