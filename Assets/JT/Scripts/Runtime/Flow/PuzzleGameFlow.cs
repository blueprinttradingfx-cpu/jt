using System;
using System.Collections.Generic;
using JT.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Owns the active generated level/session lifecycle. The presenter only
    /// renders the supplied session; generation remains bounded and domain-owned.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PuzzleGameFlow : MonoBehaviour
    {
        [Header("Presentation")]
        [SerializeField] private PuzzleLevelPresenter presenter;
        [SerializeField] private Text levelLabel;
        [SerializeField] private Text statusLabel;

        [Header("Procedural generation")]
        [SerializeField] private int startingLevelNumber = 11;
        [SerializeField] private int startingSeed = 11011;
        [SerializeField, Min(1)] private int minimumPieces = 3;
        [SerializeField, Min(1)] private int maximumPieces = 5;
        [SerializeField, Min(1)] private int minimumCellsPerPiece = 2;
        [SerializeField, Min(1)] private int maximumCellsPerPiece = 4;
        [SerializeField, Min(4)] private int boardWidth = 8;
        [SerializeField, Min(4)] private int boardHeight = 8;
        [SerializeField, Min(1)] private int generationAttemptBudget = 40;
        [SerializeField, Min(1)] private int solverNodeBudget = 100000;

        private PuzzleGenerator _generator;
        private GameProgression _progression;
        private PuzzleGenerationSettings _settings;
        private PuzzleSession _session;
        private IReadOnlyList<PiecePlacement> _witness;
        private int _currentSeed;
        private int _currentLevelNumber;
        private bool _isPaused;
        private bool _isDailyChallenge;
        private string _dailyDateKey = string.Empty;

        public event Action<int> LevelChanged;
        public event Action LevelCompleted;

        private bool _completionRaised;

        public PuzzleSession CurrentSession => _session;
        public int CurrentSeed => _currentSeed;
        public int CurrentLevelNumber => _currentLevelNumber;
        public bool IsPaused => _isPaused;
        public GameProgression Progression => _progression;
        public bool IsDailyChallenge => _isDailyChallenge;
        public string DailyDateKey => _dailyDateKey;

        private void OnValidate()
        {
            NormalizeGenerationSettings();
        }

        private void Awake()
        {
            NormalizeGenerationSettings();
            _progression = GetComponent<GameProgression>();
            if (_progression == null) _progression = gameObject.AddComponent<GameProgression>();

            _generator = new PuzzleGenerator();
            _settings = new PuzzleGenerationSettings(
                minimumPieces, maximumPieces,
                minimumCellsPerPiece, maximumCellsPerPiece,
                boardWidth, boardHeight,
                generationAttemptBudget, solverNodeBudget);

            if (presenter != null)
            {
                presenter.LevelCompleted += HandleLevelCompleted;
                presenter.PlacementCommitted += HandlePlacementCommitted;
            }
        }

        private void NormalizeGenerationSettings()
        {
            minimumPieces = Mathf.Max(1, minimumPieces);
            maximumPieces = Mathf.Max(minimumPieces, maximumPieces);
            minimumCellsPerPiece = Mathf.Max(1, minimumCellsPerPiece);
            maximumCellsPerPiece = Mathf.Max(minimumCellsPerPiece, maximumCellsPerPiece);
            boardWidth = Mathf.Max(maximumCellsPerPiece, boardWidth);
            boardHeight = Mathf.Max(maximumCellsPerPiece, boardHeight);
            generationAttemptBudget = Mathf.Max(1, generationAttemptBudget);
            solverNodeBudget = Mathf.Max(1, solverNodeBudget);
        }

        private void Start()
        {
            _progression.Initialize(startingLevelNumber, startingSeed);
            _currentLevelNumber = _progression.CurrentLevelNumber;
            GenerateAndPresent(_progression.CurrentSeed, false, true);
        }

        public bool TryGetHint(out PiecePlacement hint)
        {
            hint = default;
            if (_isPaused || _session == null || _witness == null || presenter == null || _session.IsComplete)
                return false;

            for (int i = 0; i < _witness.Count; i++)
            {
                PiecePlacement placement = _witness[i];
                if (_session.IsPiecePlaced(placement.PieceId)) continue;
                if (_session.PreviewPlacement(placement.PieceId, placement.Translation) != PlacementValidity.Valid)
                    continue;
                hint = placement;
                return true;
            }

            return false;
        }

        public void PresentHint(PiecePlacement hint)
        {
            if (presenter != null && _session != null && !_session.IsComplete &&
                !_session.IsPiecePlaced(hint.PieceId) &&
                _session.PreviewPlacement(hint.PieceId, hint.Translation) == PlacementValidity.Valid)
                presenter.ShowHint(hint);
        }

        public bool TryShowHint()
        {
            if (!TryGetHint(out PiecePlacement hint)) return false;
            PresentHint(hint);
            return true;
        }

        public void SetPaused(bool paused)
        {
            _isPaused = paused;
            if (presenter != null) presenter.SetInteractionEnabled(!paused);
        }

        public void RestartLevel()
        {
            if (_session == null) return;
            _completionRaised = false;
            _session.Reset();
            if (!_isDailyChallenge && _progression != null)
            {
                _progression.SetActiveLevel(_currentLevelNumber, _currentSeed, true);
                _progression.SaveActivePuzzle(_currentLevelNumber, _currentSeed, _session);
            }
            presenter.Present(_session);
            presenter.SetInteractionEnabled(!_isPaused);
            SetStatus("LEVEL RESTARTED");
        }

        public bool StartDailyChallenge()
        {
            if (_progression == null || presenter == null) return false;
            string dateKey = GameProgression.GetUtcDateKey(DateTime.UtcNow);
            if (_progression.HasCompletedDailyChallenge(dateKey)) return false;

            int dailySeed = GameProgression.GetDailySeed(dateKey);
            bool previousDailyMode = _isDailyChallenge;
            string previousDateKey = _dailyDateKey;
            _isDailyChallenge = true;
            _dailyDateKey = dateKey;
            if (!GenerateAndPresent(dailySeed, false, false))
            {
                _isDailyChallenge = previousDailyMode;
                _dailyDateKey = previousDateKey;
                return false;
            }
            return true;
        }

        public void ResumeEndlessProgression()
        {
            if (!_isDailyChallenge) return;
            _isDailyChallenge = false;
            _dailyDateKey = string.Empty;
            GenerateAndPresent(_progression != null ? _progression.CurrentSeed : startingSeed,
                false, true);
        }

        public void GenerateNextLevel()
        {
            if (_isDailyChallenge) return;
            int nextSeed = unchecked(_currentSeed + 1);
            GenerateAndPresent(nextSeed, true, false);
        }

        public void RetryCurrentSeed()
        {
            if (_session == null)
            {
                GenerateAndPresent(startingSeed, false, false);
                return;
            }

            GenerateAndPresent(_currentSeed, false, false);
        }

        private bool GenerateAndPresent(int seed, bool advanceLevel, bool restorePlacements)
        {
            if (presenter == null)
            {
                SetStatus("LEVEL VIEW IS NOT CONFIGURED");
                return false;
            }

            GenerationResult result = _generator.Generate(seed, _settings);
            if (!result.Success)
            {
                SetStatus("LEVEL GENERATION FAILED — RETRY");
                Debug.LogWarning($"Puzzle generation failed for seed {seed}: {result.FailureReason}", this);
                return false;
            }

            _completionRaised = false;
            _currentSeed = seed;
            if (advanceLevel) _currentLevelNumber++;
            _session = new PuzzleSession(result.Level);
            _witness = result.Witness;

            bool restoredCompletedLevel = restorePlacements &&
                _progression.IsCurrentLevelCompleted(_currentLevelNumber, seed);
            bool restoreFailed = false;
            if (restoredCompletedLevel)
            {
                for (int i = 0; i < _witness.Count; i++)
                {
                    PiecePlacement placement = _witness[i];
                    if (_session.TryPlace(placement.PieceId, placement.Translation) != PlacementValidity.Valid)
                    {
                        restoreFailed = true;
                        break;
                    }
                }
            }
            else if (restorePlacements &&
                     _progression.TryGetSavedPlacements(_currentLevelNumber, seed, out List<PiecePlacement> saved))
            {
                for (int i = 0; i < saved.Count; i++)
                {
                    PiecePlacement placement = saved[i];
                    if (_session.TryPlace(placement.PieceId, placement.Translation) != PlacementValidity.Valid)
                    {
                        restoreFailed = true;
                        break;
                    }
                }
            }

            if (restoreFailed)
            {
                _session.Reset();
                restoredCompletedLevel = false;
                _progression.SetActiveLevel(_currentLevelNumber, seed, true);
            }
            else if (!restorePlacements && !_isDailyChallenge)
            {
                _progression.SetActiveLevel(_currentLevelNumber, seed, true);
            }

            presenter.Present(_session);
            if (!restoredCompletedLevel && !_isDailyChallenge)
                _progression.SaveActivePuzzle(_currentLevelNumber, seed, _session);
            presenter.SetInteractionEnabled(!_isPaused);
            UpdateLevelLabel();
            LevelChanged?.Invoke(_currentLevelNumber);
            SetStatus(string.Empty);
            if (_session.IsComplete)
                HandleLevelCompleted();
            return true;
        }

        private void HandlePlacementCommitted()
        {
            if (_session != null && _progression != null)
            {
                if (!_isDailyChallenge)
                    _progression.SaveActivePuzzle(_currentLevelNumber, _currentSeed, _session);
                if (_progression.VibrationEnabled && Application.isMobilePlatform)
                    Handheld.Vibrate();
            }
        }

        private void HandleLevelCompleted()
        {
            if (_completionRaised || _session == null || !_session.IsComplete)
                return;

            _completionRaised = true;
            if (_progression != null)
            {
                if (_isDailyChallenge)
                    _progression.RecordDailyCompletion(_dailyDateKey);
                else
                    _progression.RecordLevelCompletion(_currentLevelNumber);
            }
            SetPaused(true);
            SetStatus("LEVEL COMPLETE!");
            LevelCompleted?.Invoke();
        }

        private void UpdateLevelLabel()
        {
            if (levelLabel != null)
                levelLabel.text = _isDailyChallenge ? "DAILY CHALLENGE" : "LEVEL " + _currentLevelNumber;
        }

        private void SetStatus(string message)
        {
            if (statusLabel != null)
                statusLabel.text = message;
        }

        private void OnDestroy()
        {
            if (presenter != null)
            {
                presenter.LevelCompleted -= HandleLevelCompleted;
                presenter.PlacementCommitted -= HandlePlacementCommitted;
            }
        }
    }
}
