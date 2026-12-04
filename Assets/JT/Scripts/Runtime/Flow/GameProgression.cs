using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using JT.Domain;
using UnityEngine;

namespace JT.Runtime.Flow
{
    public enum PowerUpKind { Hint }

    /// <summary>
    /// Local player profile and save-game service. Writes a versioned JSON snapshot
    /// under persistentDataPath and keeps a backup so interrupted writes are recoverable.
    /// Cloud sync and platform purchases are intentionally separate future adapters.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameProgression : MonoBehaviour
    {
        public const int DefaultHintCost = 50;
        public const int DefaultLevelReward = 25;
        public const int DefaultDailyReward = 25;
        public const int HintPackCost = 150;
        public const int HintPackQuantity = 5;

        [Serializable]
        private sealed class SaveData
        {
            public int schemaVersion = 1;
            public int currentLevelNumber = 1;
            public int currentSeed = 11011;
            public int coins = 655;
            public int hints = 1;
            public int completedLevels;
            public int experience;
            public int lastRewardedLevelNumber;
            public int lastRewardedHardLevelNumber;
            public bool currentLevelCompleted;
            public bool currentLevelIsHard;
            public bool isHardCatchUp;
            public bool hasSuspendedNormalProgression;
            public int suspendedLevelNumber;
            public int suspendedSeed;
            public bool suspendedLevelCompleted;
            public SavedPlacement[] suspendedPlacements = new SavedPlacement[0];
            public bool soundEnabled = true;
            public bool musicEnabled = true;
            public bool vibrationEnabled = true;
            public SavedPlacement[] activePlacements = new SavedPlacement[0];
            public SavedPlacement[] hardActivePlacements = new SavedPlacement[0];
            public string dailyActiveDateKey = string.Empty;
            public int dailyActiveSeed;
            public SavedPlacement[] dailyActivePlacements = new SavedPlacement[0];
            public string[] completedDailyDates = new string[0];
            public string lastDailyCompletedDate = string.Empty;
        }

        [Serializable]
        private sealed class SavedPlacement
        {
            public string pieceId;
            public int x;
            public int y;
        }

        // A puzzle level contains a small, finite set of unique pieces. Reject malformed
        // snapshots before constructing domain placements; level-specific bounds and piece
        // membership are checked again by PuzzleSession.TryPlace during restoration.
        private const int MaxSavedPlacements = 64;

        private static bool IsValidPlacementSnapshot(SavedPlacement[] snapshot)
        {
            if (snapshot == null || snapshot.Length > MaxSavedPlacements) return false;
            var pieceIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < snapshot.Length; i++)
            {
                SavedPlacement item = snapshot[i];
                if (item == null || string.IsNullOrWhiteSpace(item.pieceId) ||
                    item.pieceId.Length > 128 || item.x < 0 || item.y < 0 ||
                    !pieceIds.Add(item.pieceId))
                    return false;
            }
            return true;
        }

        private const string SaveFileName = "jt-profile-v1.json";
        private const string BackupFileName = "jt-profile-v1.backup.json";

        private SaveData _data;
        private string _savePath;
        private bool _initialized;
        private bool _loadedFromBackup;
        private bool _saveBlocked;
        private bool _persistenceReady;

        public event Action Changed;
        public event Action<int> NormalLevelCompleted;

        /// <summary>True only after initialization has produced a durable profile snapshot.</summary>
        public bool IsPersistenceReady => _persistenceReady;

        public int CurrentLevelNumber => _data != null ? _data.currentLevelNumber : 1;
        public int CurrentSeed => _data != null ? _data.currentSeed : 11011;
        public bool CurrentLevelIsHard => _data != null && _data.currentLevelIsHard;
        public bool CurrentHardIsCatchUp => _data != null && _data.currentLevelIsHard && _data.isHardCatchUp;
        public bool HasCoherentDailyMetadata
        {
            get
            {
                return HasCoherentDailyCompletionHistory() && HasCoherentDailySnapshot();
            }
        }

        public bool HasCoherentProgressionMetadata
        {
            get
            {
                if (_data == null) return false;
                bool hasCatchUpMetadata = _data.isHardCatchUp ||
                    _data.hasSuspendedNormalProgression || HasSuspendedProgressionMetadata();
                if (hasCatchUpMetadata && !HasValidSuspendedCatchUpState())
                    return false;

                // A completed active session must have its matching reward watermark.
                if (_data.currentLevelCompleted)
                {
                    if (_data.currentLevelIsHard)
                    {
                        if (_data.lastRewardedHardLevelNumber < _data.currentLevelNumber)
                            return false;
                    }
                    else if (_data.lastRewardedLevelNumber < _data.currentLevelNumber)
                        return false;
                }

                return _data.lastRewardedHardLevelNumber == 0 ||
                    _data.lastRewardedHardLevelNumber % 10 == 0;
            }
        }
        public int Coins => _data != null ? _data.coins : 0;
        public int Hints => _data != null ? _data.hints : 0;
        public int CompletedLevels => _data != null ? _data.completedLevels : 0;
        public int Experience => _data != null ? _data.experience : 0;
        public int NextHardLevelNumber => _data == null ? 10 :
            (_data.lastRewardedHardLevelNumber >= int.MaxValue ? int.MaxValue :
                Mathf.Max(10, _data.lastRewardedHardLevelNumber + 1));
        public bool IsCurrentLevelCompleted(int levelNumber, int seed) => _data != null &&
            _data.currentLevelNumber == levelNumber && _data.currentSeed == seed && _data.currentLevelCompleted;
        public bool SoundEnabled => _data == null || _data.soundEnabled;
        public bool MusicEnabled => _data == null || _data.musicEnabled;
        public bool VibrationEnabled => _data == null || _data.vibrationEnabled;
        public int DailyStreak => HasCoherentDailyCompletionHistory()
            ? CalculateDailyStreak(DateTime.UtcNow.Date) : 0;

        private void Awake()
        {
            Load();
            GameAudioService audioService = GetComponent<GameAudioService>();
            if (audioService == null) audioService = gameObject.AddComponent<GameAudioService>();
            audioService.SetPreferences(SoundEnabled, MusicEnabled);
            // Procedural sound effects and music; skipped outside Play mode so EditMode tests stay silent.
            if (Application.isPlaying && GetComponent<JT.Runtime.Audio.SoundDirector>() == null)
                gameObject.AddComponent<JT.Runtime.Audio.SoundDirector>();
        }

        public void Initialize(int defaultLevel, int defaultSeed)
        {
            if (!_initialized) Load();
            bool hasCatchUpMetadata = _data.isHardCatchUp ||
                _data.hasSuspendedNormalProgression || HasSuspendedProgressionMetadata();
            // Do not synthesize replacement identity values for a profile whose
            // suspended/catch-up metadata needs explicit recovery.
            if (!hasCatchUpMetadata)
            {
                if (_data.currentLevelNumber < 1)
                    _data.currentLevelNumber = Mathf.Max(1, defaultLevel);
                if (_data.currentSeed == 0)
                    _data.currentSeed = defaultSeed;
            }
            _persistenceReady = Save();
        }

        public bool CanUseHint(int coinCost = DefaultHintCost)
        {
            return Hints > 0 || Coins >= Mathf.Max(0, coinCost);
        }

        public bool TryConsumeHint(int coinCost = DefaultHintCost)
        {
            if (_data == null) return false;
            bool usedFreeHint = _data.hints > 0;
            int previousHints = _data.hints;
            int previousCoins = _data.coins;
            if (usedFreeHint)
                _data.hints--;
            else
            {
                int cost = Mathf.Max(0, coinCost);
                if (_data.coins < cost) return false;
                _data.coins -= cost;
            }

            if (SaveAndNotify()) return true;
            _data.hints = previousHints;
            _data.coins = previousCoins;
            return false;
        }

        public void GrantHints(int amount)
        {
            if (amount <= 0 || _data == null) return;
            int previousHints = _data.hints;
            _data.hints = SafeAdd(_data.hints, amount);
            if (!SaveAndNotify())
                _data.hints = previousHints;
        }

        /// <summary>Atomically deducts coins and grants a supported power-up in one saved profile mutation.</summary>
        public bool TryPurchasePowerUp(PowerUpKind kind, int coinCost, int quantity = 1)
        {
            if (_data == null || coinCost < 0 || quantity <= 0 || _data.coins < coinCost)
                return false;

            int currentCount;
            switch (kind)
            {
                case PowerUpKind.Hint: currentCount = _data.hints; break;
                default:
                    return false;
            }

            // Reject rather than charging coins when the inventory cannot represent the full grant.
            if (currentCount < 0 || currentCount > int.MaxValue - quantity)
                return false;

            int previousCoins = _data.coins;
            switch (kind)
            {
                case PowerUpKind.Hint: _data.hints = currentCount + quantity; break;
                default: return false;
            }

            _data.coins -= coinCost;
            if (SaveAndNotify()) return true;

            _data.coins = previousCoins;
            _data.hints = currentCount;
            return false;
        }

        public bool TryConsumePowerUp(PowerUpKind kind)
        {
            if (_data == null) return false;
            int previousCount;
            switch (kind)
            {
                case PowerUpKind.Hint:
                    if (_data.hints <= 0) return false;
                    previousCount = _data.hints;
                    _data.hints--;
                    break;
                default: return false;
            }
            if (SaveAndNotify()) return true;
            _data.hints = previousCount;
            return false;
        }

        public bool TrySpendCoins(int amount)
        {
            int cost = Mathf.Max(0, amount);
            if (_data == null || _data.coins < cost) return false;
            int previousCoins = _data.coins;
            _data.coins -= cost;
            if (SaveAndNotify()) return true;
            _data.coins = previousCoins;
            return false;
        }

        public void GrantCoins(int amount)
        {
            if (amount <= 0 || _data == null) return;
            int previousCoins = _data.coins;
            _data.coins = SafeAdd(_data.coins, amount);
            if (!SaveAndNotify())
                _data.coins = previousCoins;
        }

        public bool SetAudioSettings(bool sound, bool music, bool vibration)
        {
            if (_data == null || !_persistenceReady) return false;
            if (_data.soundEnabled == sound && _data.musicEnabled == music &&
                _data.vibrationEnabled == vibration) return true;

            bool previousSound = _data.soundEnabled;
            bool previousMusic = _data.musicEnabled;
            bool previousVibration = _data.vibrationEnabled;
            _data.soundEnabled = sound;
            _data.musicEnabled = music;
            _data.vibrationEnabled = vibration;

            if (!SaveAndNotify())
            {
                // Settings are user-visible state: never leave an unsaved preference
                // active in memory or applied to audio after a failed profile write.
                _data.soundEnabled = previousSound;
                _data.musicEnabled = previousMusic;
                _data.vibrationEnabled = previousVibration;
                GameAudioService failedSaveAudioService = GameAudioService.Instance;
                if (failedSaveAudioService != null)
                    failedSaveAudioService.SetPreferences(previousSound, previousMusic);
                return false;
            }

            GameAudioService audioService = GameAudioService.Instance;
            if (audioService != null) audioService.SetPreferences(sound, music);
            return true;
        }

        public bool SetActiveLevel(int levelNumber, int seed, bool clearPlacements)
        {
            // Only the dedicated suspended-progression restore may consume this snapshot.
            if (_data == null || (_data.currentLevelIsHard && !_data.currentLevelCompleted) ||
                _data.isHardCatchUp || _data.hasSuspendedNormalProgression ||
                HasSuspendedProgressionMetadata())
                return false;
            int previousLevelNumber = _data.currentLevelNumber;
            int previousSeed = _data.currentSeed;
            bool previousLevelIsHard = _data.currentLevelIsHard;
            bool previousHardCatchUp = _data.isHardCatchUp;
            bool previousHasSuspended = _data.hasSuspendedNormalProgression;
            int previousSuspendedLevel = _data.suspendedLevelNumber;
            int previousSuspendedSeed = _data.suspendedSeed;
            bool previousSuspendedCompleted = _data.suspendedLevelCompleted;
            SavedPlacement[] previousSuspendedPlacements = _data.suspendedPlacements;
            SavedPlacement[] previousPlacements = _data.activePlacements;
            SavedPlacement[] previousHardPlacements = _data.hardActivePlacements;
            bool previousLevelCompleted = _data.currentLevelCompleted;

            _data.currentLevelNumber = Mathf.Max(1, levelNumber);
            _data.currentSeed = seed;
            _data.currentLevelIsHard = false;
            _data.isHardCatchUp = false;
            _data.hasSuspendedNormalProgression = false;
            _data.suspendedLevelNumber = 0;
            _data.suspendedSeed = 0;            _data.suspendedLevelCompleted = false;
            _data.suspendedPlacements = new SavedPlacement[0];
            _data.hardActivePlacements = new SavedPlacement[0];
            if (clearPlacements)
            {
                _data.activePlacements = new SavedPlacement[0];
                _data.currentLevelCompleted = false;
            }

            if (SaveAndNotify()) return true;

            _data.currentLevelNumber = previousLevelNumber;
            _data.currentSeed = previousSeed;
            _data.currentLevelIsHard = previousLevelIsHard;
            _data.isHardCatchUp = previousHardCatchUp;
            _data.hasSuspendedNormalProgression = previousHasSuspended;
            _data.suspendedLevelNumber = previousSuspendedLevel;
            _data.suspendedSeed = previousSuspendedSeed;
            _data.suspendedLevelCompleted = previousSuspendedCompleted;
            _data.suspendedPlacements = previousSuspendedPlacements;
            _data.activePlacements = previousPlacements;
            _data.hardActivePlacements = previousHardPlacements;
            _data.currentLevelCompleted = previousLevelCompleted;
            return false;
        }

        public bool SetActiveHardLevel(int levelNumber, int seed)
        {
            // Starting another Hard run must not discard a pending normal catch-up snapshot.
            if (_data == null || _data.isHardCatchUp ||
                _data.hasSuspendedNormalProgression || HasSuspendedProgressionMetadata())
                return false;

            int previousLevelNumber = _data.currentLevelNumber;
            int previousSeed = _data.currentSeed;
            bool previousLevelIsHard = _data.currentLevelIsHard;
            bool previousHardCatchUp = _data.isHardCatchUp;
            bool previousHasSuspended = _data.hasSuspendedNormalProgression;
            int previousSuspendedLevel = _data.suspendedLevelNumber;
            int previousSuspendedSeed = _data.suspendedSeed;
            bool previousSuspendedCompleted = _data.suspendedLevelCompleted;
            SavedPlacement[] previousSuspendedPlacements = _data.suspendedPlacements;
            bool previousLevelCompleted = _data.currentLevelCompleted;
            SavedPlacement[] previousPlacements = _data.activePlacements;
            SavedPlacement[] previousHardPlacements = _data.hardActivePlacements;

            _data.currentLevelNumber = Mathf.Max(1, levelNumber);
            _data.currentSeed = seed;
            _data.currentLevelIsHard = true;
            _data.isHardCatchUp = false;
            _data.hasSuspendedNormalProgression = false;
            _data.suspendedLevelNumber = 0;
            _data.suspendedSeed = 0;
            _data.suspendedLevelCompleted = false;
            _data.suspendedPlacements = new SavedPlacement[0];
            _data.currentLevelCompleted = false;
            _data.activePlacements = new SavedPlacement[0];
            _data.hardActivePlacements = new SavedPlacement[0];

            if (SaveAndNotify()) return true;

            _data.currentLevelNumber = previousLevelNumber;
            _data.currentSeed = previousSeed;
            _data.currentLevelIsHard = previousLevelIsHard;
            _data.isHardCatchUp = previousHardCatchUp;
            _data.hasSuspendedNormalProgression = previousHasSuspended;
            _data.suspendedLevelNumber = previousSuspendedLevel;
            _data.suspendedSeed = previousSuspendedSeed;
            _data.suspendedLevelCompleted = previousSuspendedCompleted;
            _data.suspendedPlacements = previousSuspendedPlacements;
            _data.currentLevelCompleted = previousLevelCompleted;
            _data.activePlacements = previousPlacements;
            _data.hardActivePlacements = previousHardPlacements;
            return false;
        }

        public bool ResetInvalidNormalPlacements(int levelNumber, int seed)
        {
            if (_data == null || _data.currentLevelIsHard ||
                _data.currentLevelNumber != levelNumber || _data.currentSeed != seed)
                return false;

            SavedPlacement[] previousPlacements = _data.activePlacements;
            bool previousCompleted = _data.currentLevelCompleted;
            _data.activePlacements = new SavedPlacement[0];
            _data.currentLevelCompleted = false;
            if (SaveAndNotify()) return true;

            _data.activePlacements = previousPlacements;
            _data.currentLevelCompleted = previousCompleted;
            return false;
        }

        public bool ResetInvalidHardPlacements(int levelNumber, int seed)
        {
            if (_data == null || !_data.currentLevelIsHard ||
                _data.currentLevelNumber != levelNumber || _data.currentSeed != seed)
                return false;

            SavedPlacement[] previousPlacements = _data.hardActivePlacements;
            _data.hardActivePlacements = new SavedPlacement[0];
            if (SaveAndNotify()) return true;

            _data.hardActivePlacements = previousPlacements;
            return false;
        }

        public bool ResetActiveHardLevel(int levelNumber, int seed)
        {
            if (_data == null || !_data.currentLevelIsHard ||
                _data.currentLevelNumber != levelNumber || _data.currentSeed != seed)
                return false;

            bool previousCompleted = _data.currentLevelCompleted;
            SavedPlacement[] previousPlacements = _data.activePlacements;
            SavedPlacement[] previousHardPlacements = _data.hardActivePlacements;
            _data.currentLevelCompleted = false;
            _data.activePlacements = new SavedPlacement[0];
            _data.hardActivePlacements = new SavedPlacement[0];

            if (SaveAndNotify()) return true;

            _data.currentLevelCompleted = previousCompleted;
            _data.activePlacements = previousPlacements;
            _data.hardActivePlacements = previousHardPlacements;
            return false;
        }

        /// <summary>
        /// Starts the one-time Hard 30 catch-up for profiles already beyond level 30.
        /// The in-progress normal level snapshot is retained so it can be resumed exactly.
        /// </summary>
        public bool TryBeginHardCatchUp(int levelNumber, int seed)
        {
            if (_data == null || levelNumber != 30 || seed == 0 ||
                _data.currentLevelIsHard || _data.isHardCatchUp ||
                _data.hasSuspendedNormalProgression || HasSuspendedProgressionMetadata() ||
                _data.currentLevelNumber <= levelNumber || _data.currentSeed == 0 ||
                _data.lastRewardedHardLevelNumber >= levelNumber)
                return false;

            int previousLevel = _data.currentLevelNumber;
            int previousSeed = _data.currentSeed;
            bool previousLevelIsHard = _data.currentLevelIsHard;
            bool previousHardCatchUp = _data.isHardCatchUp;
            bool previousHasSuspended = _data.hasSuspendedNormalProgression;
            int previousSuspendedLevel = _data.suspendedLevelNumber;
            int previousSuspendedSeed = _data.suspendedSeed;
            bool previousSuspendedCompleted = _data.suspendedLevelCompleted;
            SavedPlacement[] previousSuspendedPlacements = _data.suspendedPlacements;
            bool previousCompleted = _data.currentLevelCompleted;
            SavedPlacement[] previousPlacements = _data.activePlacements;
            SavedPlacement[] previousHardPlacements = _data.hardActivePlacements;

            _data.hasSuspendedNormalProgression = true;
            _data.suspendedLevelNumber = previousLevel;
            _data.suspendedSeed = previousSeed;
            _data.suspendedLevelCompleted = previousCompleted;
            _data.suspendedPlacements = IsValidPlacementSnapshot(previousPlacements)
                ? previousPlacements : new SavedPlacement[0];
            _data.currentLevelNumber = levelNumber;
            _data.currentSeed = seed;
            _data.currentLevelIsHard = true;
            _data.isHardCatchUp = true;
            _data.currentLevelCompleted = false;
            _data.activePlacements = new SavedPlacement[0];
            _data.hardActivePlacements = new SavedPlacement[0];

            if (SaveAndNotify()) return true;

            _data.currentLevelNumber = previousLevel;
            _data.currentSeed = previousSeed;
            _data.currentLevelIsHard = previousLevelIsHard;
            _data.isHardCatchUp = previousHardCatchUp;
            _data.hasSuspendedNormalProgression = previousHasSuspended;
            _data.suspendedLevelNumber = previousSuspendedLevel;
            _data.suspendedSeed = previousSuspendedSeed;
            _data.suspendedLevelCompleted = previousSuspendedCompleted;
            _data.suspendedPlacements = previousSuspendedPlacements;
            _data.currentLevelCompleted = previousCompleted;
            _data.activePlacements = previousPlacements;
            _data.hardActivePlacements = previousHardPlacements;
            return false;
        }

        /// <summary>
        /// Reads the suspended normal target without changing the active Hard catch-up state.
        /// Used to preflight deterministic generation before committing the transition.
        /// </summary>
        public bool TryGetSuspendedNormalProgression(out int levelNumber, out int seed)
        {
            levelNumber = 0;
            seed = 0;
            if (!HasValidSuspendedCatchUpState())
                return false;

            levelNumber = _data.suspendedLevelNumber;
            seed = _data.suspendedSeed;
            return true;
        }

        /// <summary>
        /// Restores the exact normal level suspended for the one-time Hard 30 catch-up.
        /// </summary>
        public bool TryRestoreSuspendedNormalProgression(out int levelNumber, out int seed)
        {
            levelNumber = 0;
            seed = 0;
            if (!HasValidSuspendedCatchUpState())
                return false;

            int hardLevel = _data.currentLevelNumber;
            int hardSeed = _data.currentSeed;
            bool hardCompleted = _data.currentLevelCompleted;
            int suspendedLevel = _data.suspendedLevelNumber;
            int suspendedSeed = _data.suspendedSeed;
            bool suspendedCompleted = _data.suspendedLevelCompleted;
            bool suspendedPlacementsValid = IsValidPlacementSnapshot(_data.suspendedPlacements);
            SavedPlacement[] suspendedPlacements = _data.suspendedPlacements;
            SavedPlacement[] hardPlacements = _data.activePlacements;
            SavedPlacement[] hardSessionPlacements = _data.hardActivePlacements;

            _data.currentLevelNumber = suspendedLevel;
            _data.currentSeed = suspendedSeed;
            _data.currentLevelIsHard = false;
            _data.isHardCatchUp = false;
            _data.currentLevelCompleted = suspendedCompleted;
            _data.activePlacements = suspendedPlacementsValid
                ? suspendedPlacements : new SavedPlacement[0];
            _data.hasSuspendedNormalProgression = false;
            _data.suspendedLevelNumber = 0;
            _data.suspendedSeed = 0;
            _data.suspendedLevelCompleted = false;
            _data.suspendedPlacements = new SavedPlacement[0];
            _data.hardActivePlacements = new SavedPlacement[0];

            if (!SaveAndNotify())
            {
                _data.currentLevelNumber = hardLevel;
                _data.currentSeed = hardSeed;
                _data.currentLevelIsHard = true;
                _data.isHardCatchUp = true;
                _data.currentLevelCompleted = hardCompleted;
                _data.activePlacements = hardPlacements;
                _data.hardActivePlacements = hardSessionPlacements;
                _data.hasSuspendedNormalProgression = true;
                _data.suspendedLevelNumber = suspendedLevel;
                _data.suspendedSeed = suspendedSeed;
                _data.suspendedLevelCompleted = suspendedCompleted;
                _data.suspendedPlacements = suspendedPlacements;
                return false;
            }

            levelNumber = suspendedLevel;
            seed = suspendedSeed;
            return true;
        }

        public bool SaveActivePuzzle(int levelNumber, int seed, PuzzleSession session)
        {
            // A normal-session write must never mutate the profile while Hard Mode or
            // its suspended catch-up transaction owns the endless progression slot.
            if (_data == null || session == null || _data.currentLevelIsHard ||
                _data.currentLevelCompleted || _data.isHardCatchUp ||
                _data.hasSuspendedNormalProgression || HasSuspendedProgressionMetadata())
                return false;

            int previousLevelNumber = _data.currentLevelNumber;
            int previousSeed = _data.currentSeed;
            SavedPlacement[] previousPlacements = _data.activePlacements;
            _data.currentLevelNumber = Mathf.Max(1, levelNumber);
            _data.currentSeed = seed;

            IReadOnlyCollection<PiecePlacement> placements = session.Placements;
            var saved = new SavedPlacement[placements.Count];
            int index = 0;
            foreach (PiecePlacement placement in placements)
            {
                saved[index++] = new SavedPlacement
                {
                    pieceId = placement.PieceId,
                    x = placement.Translation.X,
                    y = placement.Translation.Y
                };
            }
            _data.activePlacements = saved;
            if (Save()) return true;

            // Keep the in-memory profile aligned with the last durable snapshot.
            _data.currentLevelNumber = previousLevelNumber;            _data.currentSeed = previousSeed;
            _data.activePlacements = previousPlacements;
            return false;
        }

        /// <summary>Persists the active Hard session independently from normal placements.</summary>
        public bool SaveActiveHardPuzzle(int levelNumber, int seed, HardModeSession session)
        {
            if (_data == null || session == null || !_data.currentLevelIsHard ||
                _data.currentLevelNumber != levelNumber || _data.currentSeed != seed ||
                _data.currentLevelCompleted)
                return false;

            SavedPlacement[] previousPlacements = _data.hardActivePlacements;
            IReadOnlyCollection<PiecePlacement> placements = session.Placements;
            var saved = new SavedPlacement[placements.Count];
            int index = 0;
            foreach (PiecePlacement placement in placements)
            {
                saved[index++] = new SavedPlacement
                {
                    pieceId = placement.PieceId,
                    x = placement.Translation.X,
                    y = placement.Translation.Y
                };
            }

            _data.hardActivePlacements = saved;
            if (Save()) return true;

            _data.hardActivePlacements = previousPlacements;
            return false;
        }

        public bool TryGetSavedHardPlacements(int levelNumber, int seed,
            out List<PiecePlacement> placements)
        {
            placements = new List<PiecePlacement>();
            if (_data == null || !_data.currentLevelIsHard ||
                _data.currentLevelNumber != levelNumber || _data.currentSeed != seed ||
                !IsValidPlacementSnapshot(_data.hardActivePlacements))
                return false;

            for (int i = 0; i < _data.hardActivePlacements.Length; i++)
            {
                SavedPlacement item = _data.hardActivePlacements[i];
                if (item == null || string.IsNullOrEmpty(item.pieceId))
                {
                    placements.Clear();
                    return false;
                }
                placements.Add(new PiecePlacement(item.pieceId, new CellCoord(item.x, item.y)));
            }
            return placements.Count > 0;
        }

        /// <summary>Persists a current-day Daily run separately from endless and Hard progression snapshots.</summary>
        public bool SaveActiveDailyPuzzle(string dateKey, int seed, PuzzleSession session)
        {
            return SaveActiveDailyPuzzle(dateKey, seed, session, DateTime.UtcNow);
        }

        // Explicit clock seam keeps the UTC rollover guard deterministic in EditMode tests.
        internal bool SaveActiveDailyPuzzle(
            string dateKey, int seed, PuzzleSession session, DateTime utcNow)
        {
            if (_data == null || session == null ||
                !string.Equals(dateKey, GetUtcDateKey(utcNow), StringComparison.Ordinal) ||
                !HasCoherentDailyCompletionHistory() ||
                !IsValidDateKey(dateKey) || seed == 0 || seed != GetDailySeed(dateKey) ||
                HasCompletedDailyChallenge(dateKey))
                return false;

            string previousDateKey = _data.dailyActiveDateKey;
            int previousSeed = _data.dailyActiveSeed;
            SavedPlacement[] previousPlacements = _data.dailyActivePlacements;
            IReadOnlyCollection<PiecePlacement> placements = session.Placements;
            var saved = new SavedPlacement[placements.Count];
            int index = 0;
            foreach (PiecePlacement placement in placements)
            {
                saved[index++] = new SavedPlacement
                {
                    pieceId = placement.PieceId,
                    x = placement.Translation.X,
                    y = placement.Translation.Y
                };
            }

            if (!IsValidPlacementSnapshot(saved)) return false;

            _data.dailyActiveDateKey = dateKey;
            _data.dailyActiveSeed = seed;
            _data.dailyActivePlacements = saved;
            if (Save()) return true;

            _data.dailyActiveDateKey = previousDateKey;
            _data.dailyActiveSeed = previousSeed;
            _data.dailyActivePlacements = previousPlacements;
            return false;
        }

        public bool TryGetSavedDailyPlacements(string dateKey, int seed,
            out List<PiecePlacement> placements)
        {
            placements = new List<PiecePlacement>();
            if (_data == null || !HasCoherentDailyCompletionHistory() ||
                !IsValidDateKey(dateKey) || seed == 0 || seed != GetDailySeed(dateKey) ||
                !string.Equals(_data.dailyActiveDateKey, dateKey, StringComparison.Ordinal) ||
                _data.dailyActiveSeed != seed || !HasCoherentDailySnapshot())
                return false;

            for (int i = 0; i < _data.dailyActivePlacements.Length; i++)
            {
                SavedPlacement item = _data.dailyActivePlacements[i];
                if (item == null || string.IsNullOrEmpty(item.pieceId))
                {
                    placements.Clear();
                    return false;
                }
                placements.Add(new PiecePlacement(item.pieceId, new CellCoord(item.x, item.y)));
            }
            // An empty placement list is still a persisted Daily snapshot (fresh run).
            return true;
        }

        public bool ResetActiveDailyPuzzle(string dateKey, int seed)
        {
            return ResetActiveDailyPuzzle(dateKey, seed, DateTime.UtcNow);
        }

        // Explicit clock seam keeps historical-date reset tests deterministic.
        internal bool ResetActiveDailyPuzzle(string dateKey, int seed, DateTime utcNow)
        {
            if (_data == null ||
                !string.Equals(dateKey, GetUtcDateKey(utcNow), StringComparison.Ordinal))
                return false;
            if (!string.Equals(_data.dailyActiveDateKey, dateKey, StringComparison.Ordinal) ||
                _data.dailyActiveSeed != seed)
                return true;

            string previousDateKey = _data.dailyActiveDateKey;
            int previousSeed = _data.dailyActiveSeed;
            SavedPlacement[] previousPlacements = _data.dailyActivePlacements;
            _data.dailyActiveDateKey = string.Empty;
            _data.dailyActiveSeed = 0;
            _data.dailyActivePlacements = new SavedPlacement[0];

            if (SaveAndNotify()) return true;

            _data.dailyActiveDateKey = previousDateKey;
            _data.dailyActiveSeed = previousSeed;
            _data.dailyActivePlacements = previousPlacements;
            return false;
        }

        public bool HasInvalidSavedPlacements(int levelNumber, int seed)
        {
            return _data != null && _data.currentLevelNumber == levelNumber &&
                _data.currentSeed == seed && !IsValidPlacementSnapshot(_data.activePlacements);
        }

        public bool HasInvalidSavedHardPlacements(int levelNumber, int seed)
        {
            return _data != null && _data.currentLevelIsHard &&
                _data.currentLevelNumber == levelNumber && _data.currentSeed == seed &&
                !IsValidPlacementSnapshot(_data.hardActivePlacements);
        }

        public bool HasInvalidSavedDailyPlacements(string dateKey, int seed)
        {
            return _data != null && IsValidDateKey(dateKey) &&
                string.Equals(_data.dailyActiveDateKey, dateKey, StringComparison.Ordinal) &&
                _data.dailyActiveSeed == seed &&
                !IsValidPlacementSnapshot(_data.dailyActivePlacements);
        }

        public bool TryGetSavedPlacements(int levelNumber, int seed, out List<PiecePlacement> placements)
        {
            placements = new List<PiecePlacement>();
            if (_data == null || _data.currentLevelNumber != levelNumber ||
                _data.currentSeed != seed || !IsValidPlacementSnapshot(_data.activePlacements))
                return false;

            for (int i = 0; i < _data.activePlacements.Length; i++)
            {
                SavedPlacement item = _data.activePlacements[i];
                if (item == null || string.IsNullOrEmpty(item.pieceId))
                {
                    placements.Clear();
                    return false;
                }
                placements.Add(new PiecePlacement(item.pieceId, new CellCoord(item.x, item.y)));
            }
            return placements.Count > 0;
        }

        public bool RecordLevelCompletion(int levelNumber, int reward = DefaultLevelReward)
        {
            if (_data == null || levelNumber < 1 ||
                _data.currentLevelNumber != levelNumber || _data.currentLevelIsHard)
                return false;

            if (levelNumber <= _data.lastRewardedLevelNumber)
            {
                if (_data.currentLevelCompleted) return true;

                SavedPlacement[] previousReplayPlacements = _data.activePlacements;
                _data.currentLevelCompleted = true;
                _data.activePlacements = new SavedPlacement[0];
                if (SaveAndNotify())
                {
                    RaiseNormalLevelCompleted(levelNumber);
                    return true;
                }

                _data.currentLevelCompleted = false;
                _data.activePlacements = previousReplayPlacements;
                return false;
            }

            int previousLastRewarded = _data.lastRewardedLevelNumber;
            bool previousLevelIsHard = _data.currentLevelIsHard;
            bool previousLevelCompleted = _data.currentLevelCompleted;
            int previousCompleted = _data.completedLevels;
            int previousExperience = _data.experience;
            int previousCoins = _data.coins;
            SavedPlacement[] previousPlacements = _data.activePlacements;

            _data.lastRewardedLevelNumber = levelNumber;
            _data.currentLevelIsHard = false;
            _data.currentLevelCompleted = true;
            _data.completedLevels = SafeAdd(_data.completedLevels, 1);
            _data.experience = SafeAdd(_data.experience, 10);
            _data.coins = SafeAdd(_data.coins, Mathf.Max(0, reward));
            _data.activePlacements = new SavedPlacement[0];

            if (SaveAndNotify())
            {
                RaiseNormalLevelCompleted(levelNumber);
                return true;
            }

            _data.lastRewardedLevelNumber = previousLastRewarded;
            _data.currentLevelIsHard = previousLevelIsHard;
            _data.currentLevelCompleted = previousLevelCompleted;
            _data.completedLevels = previousCompleted;
            _data.experience = previousExperience;
            _data.coins = previousCoins;
            _data.activePlacements = previousPlacements;
            return false;
        }

        private void RaiseNormalLevelCompleted(int levelNumber)
        {
            Action<int> handlers = NormalLevelCompleted;
            if (handlers == null) return;

            // External platform callbacks must never interrupt an already-saved completion.
            foreach (Delegate callback in handlers.GetInvocationList())
            {
                try { ((Action<int>)callback)(levelNumber); }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
        }

        /// <summary>
        /// Awards the standard level reward plus optional Hard coin-cell bonus once per Hard level.
        /// Kept separate from normal progression so replaying Hard cannot duplicate currency.
        /// </summary>
        public bool RecordHardLevelCompletion(int levelNumber, int bonusCoins)
        {
            if (_data == null || levelNumber < 1 || levelNumber % 10 != 0 || bonusCoins < 0 ||
                bonusCoins > HardModeLevel.CoinCellCount * HardModeLevel.CoinsPerCell ||
                (_data.lastRewardedHardLevelNumber > 0 &&
                 _data.lastRewardedHardLevelNumber % 10 != 0) ||
                !_data.currentLevelIsHard || _data.currentLevelNumber != levelNumber)
                return false;

            if (levelNumber <= _data.lastRewardedHardLevelNumber)
            {
                if (_data.currentLevelNumber != levelNumber || !_data.currentLevelIsHard)
                    return false;
                if (_data.currentLevelCompleted) return true;

                SavedPlacement[] previousReplayPlacements = _data.hardActivePlacements;
                _data.currentLevelCompleted = true;
                _data.hardActivePlacements = new SavedPlacement[0];
                if (SaveAndNotify()) return true;

                _data.currentLevelCompleted = false;
                _data.hardActivePlacements = previousReplayPlacements;
                return false;
            }

            int previousLastRewarded = _data.lastRewardedHardLevelNumber;
            int previousCompleted = _data.completedLevels;
            int previousExperience = _data.experience;
            int previousCoins = _data.coins;
            bool previousLevelCompleted = _data.currentLevelCompleted;
            SavedPlacement[] previousPlacements = _data.hardActivePlacements;

            _data.lastRewardedHardLevelNumber = levelNumber;
            _data.currentLevelCompleted = true;
            _data.hardActivePlacements = new SavedPlacement[0];
            _data.completedLevels = SafeAdd(_data.completedLevels, 1);
            _data.experience = SafeAdd(_data.experience, 10);
            _data.coins = SafeAdd(_data.coins, SafeAdd(DefaultLevelReward, bonusCoins));
            if (SaveAndNotify()) return true;

            _data.lastRewardedHardLevelNumber = previousLastRewarded;
            _data.completedLevels = previousCompleted;
            _data.experience = previousExperience;
            _data.coins = previousCoins;
            _data.currentLevelCompleted = previousLevelCompleted;
            _data.hardActivePlacements = previousPlacements;
            return false;
        }

        /// <summary>
        /// Records normal completion only for the exact active level/seed identity.
        /// Prevents a stale session callback from rewarding a newly generated level.
        /// </summary>
        public bool RecordLevelCompletionForSession(int levelNumber, int seed,
            int reward = DefaultLevelReward)
        {
            if (_data == null || seed == 0 || _data.currentSeed != seed ||
                _data.currentLevelIsHard || _data.currentLevelNumber != levelNumber)
                return false;
            return RecordLevelCompletion(levelNumber, reward);
        }

        /// <summary>Seed-aware Hard completion guard for stale session callbacks.</summary>
        public bool RecordHardLevelCompletionForSession(int levelNumber, int seed, int bonusCoins)
        {
            if (_data == null || seed == 0 || _data.currentSeed != seed ||
                !_data.currentLevelIsHard || _data.currentLevelNumber != levelNumber)
                return false;
            return RecordHardLevelCompletion(levelNumber, bonusCoins);
        }

        public static string GetUtcDateKey(DateTime utcDate)
        {
            return DateTime.SpecifyKind(utcDate.Date, DateTimeKind.Utc).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        public static int GetDailySeed(string dateKey)
        {
            if (!DateTime.TryParseExact(dateKey, "yyyy-MM-dd", CultureInfo.InvariantCulture,                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime date))
                throw new ArgumentException("Daily date key must use yyyy-MM-dd.", nameof(dateKey));

            // Stable FNV-1a hash: unlike string.GetHashCode, this is consistent across runtimes.
            string input = "jt-daily-generator-v1-" + date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            unchecked
            {
                uint hash = 2166136261;
                for (int i = 0; i < input.Length; i++)
                {
                    hash ^= input[i];
                    hash *= 16777619;
                }
                // Zero is reserved by the save layer to mean "no active seed". Keep
                // the date hash in the valid positive seed domain.
                int seed = (int)(hash & 0x7fffffff);
                return seed == 0 ? 1 : seed;
            }
        }

        /// <summary>
        /// Repairs only Daily-owned metadata. Invalid history entries are removed,
        /// duplicates are collapsed, and the last-completed key is derived from the
        /// retained history. An invalid active Daily snapshot is cleared independently.
        /// All changes are committed together or rolled back together.
        /// </summary>
        public bool TryRepairDailyMetadata()
        {
            if (_data == null) return false;

            string[] previousDates = _data.completedDailyDates;
            string previousLastDate = _data.lastDailyCompletedDate;
            string previousActiveDate = _data.dailyActiveDateKey;
            int previousActiveSeed = _data.dailyActiveSeed;
            SavedPlacement[] previousActivePlacements = _data.dailyActivePlacements;

            var canonicalDates = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (previousDates != null)
            {
                for (int i = 0; i < previousDates.Length; i++)
                {
                    string value = previousDates[i];
                    if (IsValidDateKey(value) && seen.Add(value))
                        canonicalDates.Add(value);
                }
            }
            canonicalDates.Sort(StringComparer.Ordinal);
            string latest = canonicalDates.Count == 0
                ? string.Empty : canonicalDates[canonicalDates.Count - 1];

            string[] repairedDates = canonicalDates.ToArray();
            bool historyChanged = !AreDateArraysEqual(previousDates, repairedDates) ||
                !string.Equals(previousLastDate ?? string.Empty, latest, StringComparison.Ordinal);
            _data.completedDailyDates = repairedDates;
            _data.lastDailyCompletedDate = latest;
            bool snapshotChanged = !HasCoherentDailySnapshot();
            if (snapshotChanged)
            {
                _data.dailyActiveDateKey = string.Empty;
                _data.dailyActiveSeed = 0;
                _data.dailyActivePlacements = new SavedPlacement[0];
            }

            if (!historyChanged && !snapshotChanged) return true;
            if (SaveAndNotify()) return true;

            _data.completedDailyDates = previousDates;
            _data.lastDailyCompletedDate = previousLastDate;
            _data.dailyActiveDateKey = previousActiveDate;
            _data.dailyActiveSeed = previousActiveSeed;
            _data.dailyActivePlacements = previousActivePlacements;
            return false;
        }

        public bool HasCompletedDailyChallenge(string dateKey)
        {
            if (_data == null || string.IsNullOrEmpty(dateKey) || _data.completedDailyDates == null)
                return false;
            for (int i = 0; i < _data.completedDailyDates.Length; i++)
                if (string.Equals(_data.completedDailyDates[i], dateKey, StringComparison.Ordinal))
                    return true;
            return false;
        }

        public bool RecordDailyCompletion(string dateKey, int reward = DefaultDailyReward)
        {
            return RecordDailyCompletion(dateKey, reward, DateTime.UtcNow);
        }

        internal bool RecordDailyCompletion(string dateKey, int reward, DateTime utcNow)
        {
            if (_data == null || !string.Equals(dateKey, GetUtcDateKey(utcNow), StringComparison.Ordinal) ||
                !HasCoherentDailyMetadata || !IsValidDateKey(dateKey) ||
                HasCompletedDailyChallenge(dateKey) ||
                !string.Equals(_data.dailyActiveDateKey, dateKey, StringComparison.Ordinal) ||
                _data.dailyActiveSeed != GetDailySeed(dateKey) ||
                !IsValidPlacementSnapshot(_data.dailyActivePlacements))
                return false;

            string[] previousDates = _data.completedDailyDates;
            string previousLastDailyDate = _data.lastDailyCompletedDate;
            int previousCoins = _data.coins;
            string previousActiveDateKey = _data.dailyActiveDateKey;
            int previousActiveSeed = _data.dailyActiveSeed;
            SavedPlacement[] previousActivePlacements = _data.dailyActivePlacements;

            var dates = new List<string>(previousDates ?? new string[0]);
            dates.Add(dateKey);
            dates.Sort(StringComparer.Ordinal);
            _data.completedDailyDates = dates.ToArray();
            if (string.CompareOrdinal(dateKey, _data.lastDailyCompletedDate) > 0)
                _data.lastDailyCompletedDate = dateKey;
            _data.coins = SafeAdd(_data.coins, Mathf.Max(0, reward));
            _data.dailyActiveDateKey = string.Empty;
            _data.dailyActiveSeed = 0;
            _data.dailyActivePlacements = new SavedPlacement[0];

            if (SaveAndNotify()) return true;

            _data.completedDailyDates = previousDates;
            _data.lastDailyCompletedDate = previousLastDailyDate;
            _data.coins = previousCoins;
            _data.dailyActiveDateKey = previousActiveDateKey;
            _data.dailyActiveSeed = previousActiveSeed;
            _data.dailyActivePlacements = previousActivePlacements;
            return false;
        }

        public string[] GetCompletedDailyDates(int year, int month)
        {
            if (_data == null || _data.completedDailyDates == null) return new string[0];
            string prefix = year.ToString("D4", CultureInfo.InvariantCulture) + "-" +
                month.ToString("D2", CultureInfo.InvariantCulture) + "-";
            var matches = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _data.completedDailyDates.Length; i++)
            {
                string dateKey = _data.completedDailyDates[i];
                if (IsValidDateKey(dateKey) &&
                    dateKey.StartsWith(prefix, StringComparison.Ordinal) && seen.Add(dateKey))
                    matches.Add(dateKey);
            }
            matches.Sort(StringComparer.Ordinal);
            return matches.ToArray();
        }

        private int CalculateDailyStreak(DateTime utcToday)
        {
            if (_data == null || string.IsNullOrEmpty(_data.lastDailyCompletedDate) ||
                !DateTime.TryParseExact(_data.lastDailyCompletedDate, "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal |
                    DateTimeStyles.AdjustToUniversal, out DateTime latest))
                return 0;

            DateTime today = utcToday.Date;
            if (latest.Date < today.AddDays(-1) || latest.Date > today) return 0;

            int streak = 0;
            DateTime cursor = latest.Date;
            while (HasCompletedDailyChallenge(GetUtcDateKey(cursor)))
            {
                streak++;
                cursor = cursor.AddDays(-1);
            }
            return streak;
        }

        private static bool AreDateArraysEqual(string[] left, string[] right)
        {
            if (ReferenceEquals(left, right)) return true;
            if (left == null || right == null || left.Length != right.Length) return false;
            for (int i = 0; i < left.Length; i++)
                if (!string.Equals(left[i], right[i], StringComparison.Ordinal)) return false;
            return true;
        }

        private bool HasCoherentDailyCompletionHistory()
        {
            if (_data == null || _data.completedDailyDates == null) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            string latest = string.Empty;
            for (int i = 0; i < _data.completedDailyDates.Length; i++)
            {
                string value = _data.completedDailyDates[i];
                if (!IsValidDateKey(value) || !seen.Add(value)) return false;
                if (string.CompareOrdinal(value, latest) > 0) latest = value;
            }
            return string.Equals(_data.lastDailyCompletedDate ?? string.Empty,
                latest, StringComparison.Ordinal);
        }

        private bool HasCoherentDailySnapshot()
        {
            if (_data == null || !IsValidPlacementSnapshot(_data.dailyActivePlacements))
                return false;
            string dateKey = _data.dailyActiveDateKey ?? string.Empty;
            if (dateKey.Length == 0)
                return _data.dailyActiveSeed == 0 && _data.dailyActivePlacements.Length == 0;
            return IsValidDateKey(dateKey) && _data.dailyActiveSeed == GetDailySeed(dateKey) &&
                !HasCompletedDailyChallenge(dateKey);
        }

        private static bool IsValidDateKey(string dateKey)
        {
            return DateTime.TryParseExact(dateKey, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out _);
        }

        public void SaveNow()
        {
            Save();
        }

        private void Load()
        {
            if (_initialized) return;
            _initialized = true;
            if (string.IsNullOrEmpty(_savePath))
                _savePath = Path.Combine(Application.persistentDataPath, SaveFileName);
            string backup = Path.Combine(Path.GetDirectoryName(_savePath), BackupFileName);
            bool primaryExists = File.Exists(_savePath);
            bool backupExists = File.Exists(backup);
            bool primaryUsesUnsupportedSchema = HasUnsupportedSchema(_savePath);
            _data = TryRead(_savePath);
            if (_data == null)
            {
                _data = TryRead(backup);
                _loadedFromBackup = _data != null;
                // A newer schema is not corruption. A readable older backup may be
                // shown as a recovery reference, but must never authorize downgrading
                // or overwriting the newer primary profile.
                if (primaryUsesUnsupportedSchema)
                    _saveBlocked = true;
            }
            if (_data == null)
            {
                // Preserve unknown/corrupt files rather than replacing a potentially
                // newer profile with defaults when neither copy can be read safely.
                _saveBlocked = primaryExists || backupExists;
                _data = new SaveData();
            }

            Normalize();
        }

        private bool HasUnsupportedSchema(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                SaveData parsed = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return parsed != null && parsed.schemaVersion != 1;
            }
            catch
            {
                // Unreadable/corrupt JSON can still be recovered from a known-good backup.
                return false;
            }
        }

        private SaveData TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                SaveData parsed = JsonUtility.FromJson<SaveData>(json);
                if (parsed == null || parsed.schemaVersion != 1) return null;

                // Populate a default instance so fields omitted by older version-1
                // writers retain their declared defaults instead of becoming CLR zeros.
                SaveData loaded = new SaveData();
                JsonUtility.FromJsonOverwrite(json, loaded);
                return loaded.schemaVersion == 1 ? loaded : null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("JT save could not be read: " + exception.Message, this);
                return null;
            }
        }

        private bool HasSuspendedProgressionMetadata()
        {
            return _data != null && (_data.suspendedLevelNumber != 0 ||
                _data.suspendedSeed != 0 || _data.suspendedLevelCompleted ||
                (_data.suspendedPlacements != null && _data.suspendedPlacements.Length > 0));
        }

        private bool HasValidSuspendedCatchUpState()
        {
            return _data != null && _data.currentLevelIsHard && _data.isHardCatchUp &&
                _data.hasSuspendedNormalProgression && _data.currentLevelNumber == 30 &&
                _data.currentSeed != 0 && _data.suspendedLevelNumber > 30 &&
                _data.suspendedSeed != 0;
        }

        private void Normalize()
        {
            // Older builds initialized a brand-new profile at level 11. Migrate only
            // that untouched default profile; never rewind a player with real progress.
            if (_data.currentLevelNumber == 11 && _data.currentSeed == 11011 &&
                _data.lastRewardedLevelNumber == 0 && _data.lastRewardedHardLevelNumber == 0 &&
                _data.completedLevels == 0 && _data.experience == 0 &&
                !_data.currentLevelIsHard && !_data.currentLevelCompleted &&
                (_data.activePlacements == null || _data.activePlacements.Length == 0))
                _data.currentLevelNumber = 1;

            _data.currentLevelNumber = Mathf.Max(1, _data.currentLevelNumber);
            _data.coins = Mathf.Max(0, _data.coins);
            _data.hints = Mathf.Max(0, _data.hints);
            _data.completedLevels = Mathf.Max(0, _data.completedLevels);
            _data.experience = Mathf.Max(0, _data.experience);
            _data.lastRewardedLevelNumber = Mathf.Max(0, _data.lastRewardedLevelNumber);
            _data.lastRewardedHardLevelNumber = Mathf.Max(0, _data.lastRewardedHardLevelNumber);
            // Daily history and active-run metadata are mode-owned. Preserve malformed
            // values until TryRepairDailyMetadata can commit a durable, isolated repair.
        }

        private bool SaveAndNotify()
        {
            if (!Save()) return false;
            RaiseChanged();
            return true;
        }

        private void RaiseChanged()
        {
            Action handlers = Changed;
            if (handlers == null) return;

            // A presentation listener must not make a durable profile mutation appear
            // to fail, nor prevent later listeners from refreshing their own UI.
            foreach (Delegate callback in handlers.GetInvocationList())
            {
                try { ((Action)callback)(); }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
        }

        private bool Save()
        {
            if (_data == null) return false;
            if (_saveBlocked)
            {
                Debug.LogError(
                    "JT save blocked: existing profile files are unreadable or use an unsupported schema; original files were preserved.",
                    this);
                return false;
            }
            try
            {
                if (string.IsNullOrEmpty(_savePath))
                    _savePath = Path.Combine(Application.persistentDataPath, SaveFileName);

                string directory = Path.GetDirectoryName(_savePath);
                if (!Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                string temporary = _savePath + ".tmp";
                string backup = Path.Combine(directory, BackupFileName);
                File.WriteAllText(temporary, JsonUtility.ToJson(_data, true));

                if (_loadedFromBackup)
                {
                    // The primary file was unreadable and the backup is the only known-good
                    // snapshot. Never rotate the corrupt primary over that recovery copy.
                    if (File.Exists(_savePath)) File.Delete(_savePath);
                    File.Move(temporary, _savePath);
                    _loadedFromBackup = false;
                }
                else
                {
                    if (File.Exists(_savePath))
                    {
                        if (File.Exists(backup)) File.Delete(backup);
                        File.Move(_savePath, backup);
                    }
                    File.Move(temporary, _savePath);
                }
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError("JT save failed: " + exception.Message, this);
                return false;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        private void OnApplicationQuit()
        {
            Save();
        }

        private static int SafeAdd(int value, int amount)
        {
            long total = (long)value + amount;
            return total > int.MaxValue ? int.MaxValue : (int)total;
        }
    }
}
