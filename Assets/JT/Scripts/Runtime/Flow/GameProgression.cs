using System;
using System.Collections.Generic;
using System.IO;
using JT.Domain;
using UnityEngine;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Local player profile and save-game service. Writes a versioned JSON snapshot
    /// under persistentDataPath and keeps a backup so interrupted writes are recoverable.
    /// Cloud sync and platform purchases are intentionally separate future adapters.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameProgression : MonoBehaviour
    {
        public const int DefaultHintCost = 10;
        public const int DefaultLevelReward = 25;

        [Serializable]
        private sealed class SaveData
        {
            public int schemaVersion = 1;
            public int currentLevelNumber = 11;
            public int currentSeed = 11011;
            public int coins = 655;
            public int hints = 1;
            public int completedLevels;
            public int experience;
            public int lastRewardedLevelNumber;
            public bool currentLevelCompleted;
            public bool soundEnabled = true;
            public bool musicEnabled = true;
            public bool vibrationEnabled = true;
            public SavedPlacement[] activePlacements = new SavedPlacement[0];
        }

        [Serializable]
        private sealed class SavedPlacement
        {
            public string pieceId;
            public int x;
            public int y;
        }

        private const string SaveFileName = "jt-profile-v1.json";
        private const string BackupFileName = "jt-profile-v1.backup.json";

        private SaveData _data;
        private string _savePath;
        private bool _initialized;

        public event Action Changed;

        public int CurrentLevelNumber => _data != null ? _data.currentLevelNumber : 11;
        public int CurrentSeed => _data != null ? _data.currentSeed : 11011;
        public int Coins => _data != null ? _data.coins : 0;
        public int Hints => _data != null ? _data.hints : 0;
        public int CompletedLevels => _data != null ? _data.completedLevels : 0;
        public int Experience => _data != null ? _data.experience : 0;
        public bool IsCurrentLevelCompleted(int levelNumber, int seed) => _data != null &&
            _data.currentLevelNumber == levelNumber && _data.currentSeed == seed && _data.currentLevelCompleted;
        public bool SoundEnabled => _data == null || _data.soundEnabled;
        public bool MusicEnabled => _data == null || _data.musicEnabled;
        public bool VibrationEnabled => _data == null || _data.vibrationEnabled;

        private void Awake()
        {
            Load();
            GameAudioService audioService = GetComponent<GameAudioService>();
            if (audioService == null) audioService = gameObject.AddComponent<GameAudioService>();
            audioService.SetPreferences(SoundEnabled, MusicEnabled);
        }

        public void Initialize(int defaultLevel, int defaultSeed)
        {
            if (!_initialized) Load();
            if (_data.currentLevelNumber < 1)
                _data.currentLevelNumber = Mathf.Max(1, defaultLevel);
            if (_data.currentSeed == 0)
                _data.currentSeed = defaultSeed;
            Save();
        }

        public bool CanUseHint(int coinCost = DefaultHintCost)
        {
            return Hints > 0 || Coins >= Mathf.Max(0, coinCost);
        }

        public bool TryConsumeHint(int coinCost = DefaultHintCost)
        {
            if (_data == null) return false;
            if (_data.hints > 0)
                _data.hints--;
            else
            {
                int cost = Mathf.Max(0, coinCost);
                if (_data.coins < cost) return false;
                _data.coins -= cost;
            }

            SaveAndNotify();
            return true;
        }

        public void GrantHints(int amount)
        {
            if (amount <= 0 || _data == null) return;
            _data.hints = SafeAdd(_data.hints, amount);
            SaveAndNotify();
        }

        public bool TrySpendCoins(int amount)
        {
            int cost = Mathf.Max(0, amount);
            if (_data == null || _data.coins < cost) return false;
            _data.coins -= cost;
            SaveAndNotify();
            return true;
        }

        public void GrantCoins(int amount)
        {
            if (amount <= 0 || _data == null) return;
            _data.coins = SafeAdd(_data.coins, amount);
            SaveAndNotify();
        }

        public void SetAudioSettings(bool sound, bool music, bool vibration)
        {
            if (_data == null) return;
            if (_data.soundEnabled == sound && _data.musicEnabled == music &&
                _data.vibrationEnabled == vibration) return;
            _data.soundEnabled = sound;
            _data.musicEnabled = music;
            _data.vibrationEnabled = vibration;
            GameAudioService audioService = GameAudioService.Instance;
            if (audioService != null) audioService.SetPreferences(sound, music);
            SaveAndNotify();
        }

        public void SetActiveLevel(int levelNumber, int seed, bool clearPlacements)
        {
            if (_data == null) return;
            _data.currentLevelNumber = Mathf.Max(1, levelNumber);
            _data.currentSeed = seed;
            if (clearPlacements)
            {
                _data.activePlacements = new SavedPlacement[0];
                _data.currentLevelCompleted = false;
            }
            SaveAndNotify();
        }

        public void SaveActivePuzzle(int levelNumber, int seed, PuzzleSession session)
        {
            if (_data == null || session == null) return;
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
            Save();
        }

        public bool TryGetSavedPlacements(int levelNumber, int seed, out List<PiecePlacement> placements)
        {
            placements = new List<PiecePlacement>();
            if (_data == null || _data.currentLevelNumber != levelNumber ||
                _data.currentSeed != seed || _data.activePlacements == null)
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

        public void RecordLevelCompletion(int levelNumber, int reward = DefaultLevelReward)
        {
            if (_data == null || levelNumber <= _data.lastRewardedLevelNumber)
                return;

            _data.lastRewardedLevelNumber = levelNumber;
            _data.currentLevelCompleted = true;
            _data.completedLevels = SafeAdd(_data.completedLevels, 1);
            _data.experience = SafeAdd(_data.experience, 10);
            _data.coins = SafeAdd(_data.coins, Mathf.Max(0, reward));
            _data.activePlacements = new SavedPlacement[0];
            SaveAndNotify();
        }

        public void SaveNow()
        {
            Save();
        }

        private void Load()
        {
            if (_initialized) return;
            _initialized = true;
            _savePath = Path.Combine(Application.persistentDataPath, SaveFileName);
            _data = TryRead(_savePath);
            if (_data == null)
            {
                string backup = Path.Combine(Application.persistentDataPath, BackupFileName);
                _data = TryRead(backup);
            }
            if (_data == null)
                _data = new SaveData();

            Normalize();
        }

        private SaveData TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                SaveData loaded = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (loaded == null || loaded.schemaVersion != 1) return null;
                return loaded;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("JT save could not be read: " + exception.Message, this);
                return null;
            }
        }

        private void Normalize()
        {
            _data.currentLevelNumber = Mathf.Max(1, _data.currentLevelNumber);
            _data.coins = Mathf.Max(0, _data.coins);
            _data.hints = Mathf.Max(0, _data.hints);
            _data.completedLevels = Mathf.Max(0, _data.completedLevels);
            _data.experience = Mathf.Max(0, _data.experience);
            if (_data.activePlacements == null)
                _data.activePlacements = new SavedPlacement[0];
        }

        private void SaveAndNotify()
        {
            Save();
            Changed?.Invoke();
        }

        private void Save()
        {
            if (_data == null) return;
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

                if (File.Exists(_savePath))
                {
                    if (File.Exists(backup)) File.Delete(backup);
                    File.Move(_savePath, backup);
                }

                File.Move(temporary, _savePath);
            }
            catch (Exception exception)
            {
                Debug.LogError("JT save failed: " + exception.Message, this);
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
