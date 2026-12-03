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

        public static void RaisePiecePicked() => PiecePicked?.Invoke();
        public static void RaisePlacementHover(bool valid) => PlacementHover?.Invoke(valid);
        public static void RaisePiecePlotted(Vector3 worldPosition, bool completesLevel) =>
            PiecePlotted?.Invoke(worldPosition, completesLevel);
        public static void RaisePieceRejected() => PieceRejected?.Invoke();
        public static void RaiseHintShown() => HintShown?.Invoke();
        public static void RaiseLevelRestarted() => LevelRestarted?.Invoke();
        public static void RaiseLevelPresented() => LevelPresented?.Invoke();
        public static void RaisePlacementUndone() => PlacementUndone?.Invoke();
        public static void RaiseScreenChanged() => ScreenChanged?.Invoke();
        public static void RaiseGameOverShown() => GameOverShown?.Invoke();
        public static void RaiseUiTapped() => UiTapped?.Invoke();
    }
}
