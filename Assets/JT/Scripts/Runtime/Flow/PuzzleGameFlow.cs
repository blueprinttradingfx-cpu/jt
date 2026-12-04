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
        [SerializeField] private int startingLevelNumber = 1;
        [SerializeField] private int startingSeed = 11011;
        [SerializeField, Min(1)] private int minimumPieces = 4;
        [SerializeField, Min(1)] private int maximumPieces = 12;
        [SerializeField, Min(1)] private int minimumCellsPerPiece = 2;
        [SerializeField, Min(1)] private int maximumCellsPerPiece = 4;
        [SerializeField, Min(4)] private int boardWidth = 6;
        [SerializeField, Min(4)] private int boardHeight = 6;
        [SerializeField, Min(1)] private int generationAttemptBudget = 40;
        [SerializeField, Min(1)] private int solverNodeBudget = 100000;

        // Daily puzzles are a shared date-based contract, not a reflection of per-device
        // Inspector tuning. Keep these settings fixed for Daily generator version 1.
        private static readonly PuzzleGenerationSettings DailyGenerationSettings =
            new PuzzleGenerationSettings(
                minimumPieces: 3, maximumPieces: 5,
                minimumCellsPerPiece: 2, maximumCellsPerPiece: 4,
                boardWidth: 8, boardHeight: 8,
                generationAttemptBudget: 40, solverNodeBudget: 100000);

        private PuzzleGenerator _generator;
        private HardPuzzleGenerator _hardGenerator;
        private GameProgression _progression;
        private PuzzleGenerationSettings _settings;
        private PuzzleSession _session;
        private HardModeSession _hardSession;
        private IReadOnlyList<PiecePlacement> _witness;
        private IReadOnlyList<PiecePlacement> _hardWitness;
        private int _currentSeed;
        private int _currentLevelNumber;
        private bool _isPaused;
        private bool _isDailyChallenge;
        private bool _isHardMode;
        // True when the Hard catch-up profile has been restored to Normal but the
        // corresponding in-memory Normal session still needs to be presented.
        private bool _hardCatchUpNormalRestorePending;
        private int _hardLevelNumber;
        private string _dailyDateKey = string.Empty;

        public event Action<int> LevelChanged;
        public event Action LevelCompleted;

        private bool _completionRaised;

        public PuzzleSession CurrentSession => _session;
        public HardModeSession CurrentHardSession => _hardSession;
        public bool IsHardMode => _isHardMode;
        public bool IsNextLevelHard => !_isHardMode && !_isDailyChallenge &&
            _currentLevelNumber < int.MaxValue && IsHardProgressionLevel(_currentLevelNumber + 1);

        public static bool IsHardProgressionLevel(int levelNumber) =>
            levelNumber > 0 && levelNumber % 10 == 0;

        internal static bool ShouldRetryRestoredHardCatchUpNormal(
            bool restorePending, bool profileIsHard) => restorePending && !profileIsHard;

        internal static bool IsDailyChallengeCurrentUtcDate(
            bool isDailyChallenge, string dailyDateKey, DateTime utcNow)
        {
            return isDailyChallenge &&
                !string.IsNullOrEmpty(dailyDateKey) &&
                string.Equals(dailyDateKey, GameProgression.GetUtcDateKey(utcNow),
                    StringComparison.Ordinal);
        }
        public bool IsCurrentLevelComplete => _isHardMode
            ? _hardSession != null && _hardSession.IsComplete
            : _session != null && _session.IsComplete;
        /// <summary>
        /// True only when the completed session has a durable progression record.
        /// UI result screens must use this instead of the in-memory board state.
        /// </summary>
        public bool IsCompletionPersisted
        {
            get
            {
                if (!IsCurrentLevelComplete || _progression == null) return false;
                if (_isHardMode)
                    return _progression.IsCurrentLevelCompleted(_hardLevelNumber, _currentSeed);
                if (_isDailyChallenge)
                    return _progression.HasCompletedDailyChallenge(_dailyDateKey);
                return _progression.IsCurrentLevelCompleted(_currentLevelNumber, _currentSeed);
            }
        }
        public int CurrentSeed => _currentSeed;
        public int CurrentLevelNumber => _currentLevelNumber;
        public int CurrentModeLevelNumber => _isHardMode ? _hardLevelNumber : _currentLevelNumber;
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
            _hardGenerator = new HardPuzzleGenerator();
            _settings = new PuzzleGenerationSettings(
                minimumPieces, maximumPieces,
                minimumCellsPerPiece, maximumCellsPerPiece,
                boardWidth, boardHeight,
                generationAttemptBudget, solverNodeBudget);

            if (presenter != null)
            {
                presenter.LevelCompleted += HandleLevelCompleted;
                presenter.PlacementCommitted += HandlePlacementCommitted;
                presenter.PlacementRemoved += HandlePlacementRemoved;
            }
        }

        private void NormalizeGenerationSettings()
        {
            // Normal progression uses a fixed 6x6 / 4-12 piece profile.
            // HardPuzzleGenerator applies its own fixed 8x8 / 6-12 piece profile.
            // DailyGenerationSettings remains an independent shared contract.
            minimumPieces = 4;
            maximumPieces = 12;
            minimumCellsPerPiece = Mathf.Clamp(minimumCellsPerPiece, 1, 6);
            maximumCellsPerPiece = Mathf.Clamp(maximumCellsPerPiece, minimumCellsPerPiece, 6);
            boardWidth = 6;
            boardHeight = 6;
            generationAttemptBudget = Mathf.Max(1, generationAttemptBudget);
            solverNodeBudget = Mathf.Max(1, solverNodeBudget);
        }

        private void Start()
        {
            _progression.Initialize(startingLevelNumber, startingSeed);
            if (!_progression.IsPersistenceReady)
            {
                _isPaused = true;
                if (presenter != null) presenter.SetInteractionEnabled(false);
                SetStatus("SAVE UNAVAILABLE — STORAGE ERROR; SAVED PROGRESS PRESERVED");
                return;
            }

            if (!_progression.HasCoherentProgressionMetadata)
            {
                _isPaused = true;
                if (presenter != null) presenter.SetInteractionEnabled(false);
                SetStatus("PROGRESSION DATA NEEDS RECOVERY — SAVED PROGRESS PRESERVED");
                return;
            }

            _currentLevelNumber = _progression.CurrentLevelNumber;
            if (_progression.CurrentLevelIsHard)
            {
                _hardLevelNumber = _currentLevelNumber;
                GenerateHardLevel(_progression.CurrentSeed, true);
            }
            else if (_progression.TryBeginHardCatchUp(30, GetHardLevelSeed(30)))
            {
                _hardLevelNumber = 30;
                GenerateHardLevel(_progression.CurrentSeed, true);
            }
            else
            {
                GenerateAndPresent(_progression.CurrentSeed, false, true);
            }
        }

        private const int HintSolverBudget = 60000;

        public bool TryGetHint(out PiecePlacement hint)
        {
            hint = default;
            if (_isPaused || presenter == null || IsCurrentLevelComplete)
                return false;

            // Normal mode: solve from the board as it is, so hints stay correct after any placement.
            if (!_isHardMode && _session != null)
            {
                PartialHint partial = PartialHintSolver.Find(_session.Level, _session.Placements, HintSolverBudget);
                if (partial.Kind == PartialHintKind.Place && presenter.CanShowHint(partial.Placement))
                {
                    hint = partial.Placement;
                    return true;
                }
                if (partial.Kind == PartialHintKind.Blocked) return false;
            }

            IReadOnlyList<PiecePlacement> witness = _isHardMode ? _hardWitness : _witness;
            if (witness == null || (!_isHardMode && _session == null) ||
                (_isHardMode && _hardSession == null)) return false;
            for (int i = 0; i < witness.Count; i++)
            {
                PiecePlacement placement = witness[i];
                bool placed = _isHardMode
                    ? _hardSession.IsPiecePlaced(placement.PieceId)
                    : _session.IsPiecePlaced(placement.PieceId);
                PlacementValidity validity = _isHardMode
                    ? _hardSession.PreviewPlacement(placement.PieceId, placement.Translation)
                    : _session.PreviewPlacement(placement.PieceId, placement.Translation);
                if (placed || validity != PlacementValidity.Valid ||
                    !presenter.CanShowHint(placement)) continue;
                hint = placement;
                return true;
            }

            return false;
        }

        /// <summary>
        /// When a wrong piece blocks every remaining witness spot, finds the placed piece that is in the way
        /// so the hint can point at it instead of silently doing nothing.
        /// </summary>
        public bool TryGetMisplacedHint(out PiecePlacement misplaced)
        {
            misplaced = default;
            if (_isPaused || presenter == null || IsCurrentLevelComplete) return false;
            if (!_isHardMode && _session != null)
            {
                PartialHint partial = PartialHintSolver.Find(_session.Level, _session.Placements, HintSolverBudget);
                if (partial.Kind == PartialHintKind.Blocked)
                {
                    misplaced = partial.Placement;
                    return true;
                }
                if (partial.Kind == PartialHintKind.Place || partial.Kind == PartialHintKind.Complete) return false;
            }

            IReadOnlyList<PiecePlacement> witness = _isHardMode ? _hardWitness : _witness;
            IEnumerable<PiecePlacement> placedNow = _isHardMode
                ? (_hardSession != null ? _hardSession.Placements : null)
                : (_session != null ? _session.Placements : null);
            if (witness == null || placedNow == null) return false;

            // A piece sitting exactly where the witness wants it is correct and is never flagged.
            var placedList = new List<PiecePlacement>();
            foreach (PiecePlacement placed in placedNow)
            {
                bool correct = false;
                for (int w = 0; w < witness.Count; w++)
                    if (witness[w].PieceId == placed.PieceId && witness[w].Translation.Equals(placed.Translation))
                    { correct = true; break; }
                if (!correct) placedList.Add(placed);
            }
            if (placedList.Count == 0) return false;

            for (int i = 0; i < witness.Count; i++)
            {
                PiecePlacement want = witness[i];
                if (placedList.Exists(p => p.PieceId == want.PieceId)) continue;
                List<CellCoord> wantCells = presenter.CellsFor(want);
                if (wantCells == null) continue;
                for (int j = 0; j < placedList.Count; j++)
                {
                    List<CellCoord> have = presenter.CellsFor(placedList[j]);
                    if (have == null) continue;
                    for (int a = 0; a < wantCells.Count; a++)
                    {
                        if (!have.Contains(wantCells[a])) continue;
                        misplaced = placedList[j];
                        return true;
                    }
                }
            }

            // Nothing overlaps a witness spot (Hard mode lets pieces overlap), but some piece is still off the solution.
            misplaced = placedList[0];
            return true;
        }

        public bool PresentMisplacedHint(PiecePlacement misplaced)
        {
            if (presenter == null || IsCurrentLevelComplete) return false;
            if (!presenter.ShowMisplacedHint(misplaced)) return false;
            SetStatus("TRY MOVING THE RED CAT");
            return true;
        }

        /// <summary>Completes the active level by applying its validated witness through the live gameplay views.</summary>
        public bool AutoPlayCurrentLevel()
        {
            if (_isPaused || _isDailyChallenge || presenter == null || IsCurrentLevelComplete)
                return false;

            IReadOnlyList<PiecePlacement> witness = _isHardMode ? _hardWitness : _witness;
            if (witness == null || (_isHardMode && _hardSession == null) || (!_isHardMode && _session == null))
            {
                Debug.LogError($"[AUTO PLAY] No validated witness for level {CurrentModeLevelNumber} (seed {_currentSeed}).", this);
                return false;
            }

            int placedCount = 0;
            for (int i = 0; i < witness.Count; i++)
            {
                PiecePlacement placement = witness[i];
                bool alreadyPlaced = _isHardMode
                    ? _hardSession.IsPiecePlaced(placement.PieceId)
                    : _session.IsPiecePlaced(placement.PieceId);
                if (alreadyPlaced) continue;

                if (!presenter.TryAutoPlace(placement, out PlacementValidity validity))
                {
                    Debug.LogError(
                        $"[AUTO PLAY] Failed at level {CurrentModeLevelNumber} ({(_isHardMode ? "HARD" : "NORMAL")}), seed {_currentSeed}, " +
                        $"piece '{placement.PieceId}', translation {placement.Translation}, validity {validity}, step {i + 1}/{witness.Count}.",
                        this);
                    return false;
                }

                placedCount++;
                bool committed = _isHardMode
                    ? _hardSession != null && _hardSession.IsPiecePlaced(placement.PieceId)
                    : _session != null && _session.IsPiecePlaced(placement.PieceId);
                if (!committed)
                {
                    Debug.LogError(
                        $"[AUTO PLAY] Placement '{placement.PieceId}' was rolled back after commit. Check save/persistence logs for level {CurrentModeLevelNumber}, seed {_currentSeed}.",
                        this);
                    return false;
                }
            }

            if (!IsCurrentLevelComplete)
            {
                Debug.LogError(
                    $"[AUTO PLAY] Witness exhausted without completing {(_isHardMode ? "HARD " : "NORMAL ")}{CurrentModeLevelNumber}, seed {_currentSeed}. Placed {placedCount}/{witness.Count} this run.",
                    this);
                return false;
            }

            Debug.Log($"[AUTO PLAY] Completed {(_isHardMode ? "HARD " : "NORMAL ")}{CurrentModeLevelNumber}, seed {_currentSeed}; placed {placedCount} piece(s).", this);
            return true;
        }
        public bool PresentHint(PiecePlacement hint)
        {
            if (presenter == null || IsCurrentLevelComplete) return false;
            bool valid = _isHardMode
                ? _hardSession != null && !_hardSession.IsPiecePlaced(hint.PieceId) &&
                    _hardSession.PreviewPlacement(hint.PieceId, hint.Translation) == PlacementValidity.Valid
                : _session != null && !_session.IsPiecePlaced(hint.PieceId) &&
                    _session.PreviewPlacement(hint.PieceId, hint.Translation) == PlacementValidity.Valid;
            return valid && presenter.ShowHint(hint);
        }

        public bool TryShowHint()
        {
            return TryGetHint(out PiecePlacement hint) && PresentHint(hint);
        }

        public void SetPaused(bool paused)
        {
            _isPaused = paused;
            if (presenter != null) presenter.SetInteractionEnabled(!paused);
        }

        public bool RestartLevel()
        {
            // A failed post-catch-up presentation is no longer a Hard session in
            // durable storage. Route retry/restart through the pending Normal restore.
            if (_progression != null && ShouldRetryRestoredHardCatchUpNormal(
                _hardCatchUpNormalRestorePending, _progression.CurrentLevelIsHard))
                return GenerateNextLevel();

            if (_isHardMode)
            {
                if (_hardSession == null) return false;
                if (_progression != null &&
                    !_progression.ResetActiveHardLevel(_hardLevelNumber, _currentSeed))
                {
                    SetStatus("SAVE FAILED — RESTART TO RETRY");
                    return false;
                }

                _completionRaised = false;
                _hardSession.Reset();
                presenter.Present(_hardSession);
                presenter.SetInteractionEnabled(!_isPaused);
                GameplayFeedback.RaiseLevelRestarted();
                SetStatus("LEVEL RESTARTED");
                return true;
            }
            if (_session == null) return false;
            if (_isDailyChallenge && _progression != null &&
                !_progression.ResetActiveDailyPuzzle(_dailyDateKey, GameProgression.GetDailySeed(_dailyDateKey)))
            {
                bool dailyExpired = !IsDailyChallengeCurrentUtcDate(
                    true, _dailyDateKey, DateTime.UtcNow);
                if (dailyExpired)
                {
                    SetPaused(true);
                    SetStatus("DAILY CHALLENGE EXPIRED — START TODAY'S PUZZLE");
                }
                else
                {
                    SetStatus("SAVE FAILED — RESTART TO RETRY");
                }
                return false;
            }
            if (!_isDailyChallenge && _progression != null &&
                !_progression.SetActiveLevel(_currentLevelNumber, _currentSeed, true))
            {
                SetStatus("SAVE FAILED — RESTART TO RETRY");
                return false;
            }

            _completionRaised = false;
            _session.Reset();
            presenter.Present(_session);
            presenter.SetInteractionEnabled(!_isPaused);
            GameplayFeedback.RaiseLevelRestarted();
            SetStatus("LEVEL RESTARTED");
            return true;
        }

        public bool StartDailyChallenge()
        {
            if (_progression == null || presenter == null ||
                !_progression.TryRepairDailyMetadata())
                return false;
            string dateKey = GameProgression.GetUtcDateKey(DateTime.UtcNow);
            if (_progression.HasCompletedDailyChallenge(dateKey)) return false;

            int dailySeed = GameProgression.GetDailySeed(dateKey);
            bool previousDailyMode = _isDailyChallenge;
            string previousDateKey = _dailyDateKey;
            _isDailyChallenge = true;
            _dailyDateKey = dateKey;
            if (!GenerateAndPresent(dailySeed, false, true))
            {
                _isDailyChallenge = previousDailyMode;
                _dailyDateKey = previousDateKey;
                return false;
            }
            return true;
        }

        public bool ResumeEndlessProgression()
        {
            // Hard Mode is part of the endless progression. Returning from Home
            // must resume that scheduled Hard level, not skip it.
            if (!_isDailyChallenge) return true;

            string previousDateKey = _dailyDateKey;
            int previousHardLevelNumber = _hardLevelNumber;
            _isDailyChallenge = false;
            _dailyDateKey = string.Empty;

            bool restored = false;
            if (_progression != null && _progression.CurrentLevelIsHard)
            {
                _hardLevelNumber = _progression.CurrentLevelNumber;
                restored = GenerateHardLevel(_progression.CurrentSeed, true);
            }
            else
            {
                restored = GenerateAndPresent(
                    _progression != null ? _progression.CurrentSeed : startingSeed,
                    false, true);
            }

            if (restored) return true;
            _isDailyChallenge = true;
            _dailyDateKey = previousDateKey;
            _hardLevelNumber = previousHardLevelNumber;
            SetStatus("PROGRESSION RESTORE FAILED — RETRY");
            return false;
        }

        public bool StartHardMode()
        {
            if (!IsNextLevelHard) return false;
            _hardLevelNumber = _currentLevelNumber + 1;
            return GenerateHardLevel(GetHardLevelSeed(_hardLevelNumber));
        }

        public bool GenerateNextLevel()
        {
            if (_isDailyChallenge || IsNextLevelHard || presenter == null)
                return false;

            // TryRestoreSuspendedNormalProgression commits the profile before the
            // presenter is rebuilt. If the following presentation/snapshot repair
            // fails, retry the exact durable Normal identity instead of deriving a
            // new seed from the old Hard session.
            if (_progression != null && ShouldRetryRestoredHardCatchUpNormal(
                _hardCatchUpNormalRestorePending, _progression.CurrentLevelIsHard))
            {
                return GenerateAndPresent(
                    _progression.CurrentSeed, false, true, _progression.CurrentLevelNumber);
            }

            if (_isHardMode && _progression != null && _progression.CurrentHardIsCatchUp)
            {
                // Generate before mutating the durable profile. If generation fails,
                // the completed Hard 30 session and its suspended normal progression
                // remain intact and the player can retry the transition.
                if (!_progression.TryGetSuspendedNormalProgression(
                    out int expectedLevelNumber, out int expectedSeed))
                    return false;

                GenerationResult preparedResult = _generator.Generate(expectedSeed, _settings);
                if (!preparedResult.Success)
                {
                    SetStatus("LEVEL GENERATION FAILED — RETRY");
                    Debug.LogWarning(
                        $"Suspended level generation failed for seed {expectedSeed}: {preparedResult.FailureReason}",
                        this);
                    return false;
                }

                if (!_progression.TryRestoreSuspendedNormalProgression(
                    out int restoredLevelNumber, out int restoredSeed))
                {
                    SetStatus("SAVE FAILED — RETRY NEXT LEVEL");
                    return false;
                }

                if (restoredLevelNumber != expectedLevelNumber || restoredSeed != expectedSeed)
                {
                    SetStatus("PROGRESSION CHANGED — RESTART TO RECOVER");
                    return false;
                }

                _hardCatchUpNormalRestorePending = true;
                return GenerateAndPresent(
                    restoredSeed, false, true, restoredLevelNumber, preparedResult);
            }

            int nextSeed = unchecked(_currentSeed + 1);
            // GenerateAndPresent changes mode only after normal generation succeeds
            // and its active-level snapshot has been durably saved.
            return GenerateAndPresent(nextSeed, true, false);
        }

        public bool RetryCurrentSeed()
        {
            if (_isDailyChallenge || _isHardMode)
                return RestartLevel();
            if (_session == null)
                return GenerateAndPresent(startingSeed, false, false);

            return GenerateAndPresent(_currentSeed, false, false);
        }

        private static int GetHardLevelSeed(int levelNumber)
        {
            return unchecked((levelNumber * 7919) ^ 0x48415244);
        }

        private bool GenerateHardLevel(int seed, bool restoreProgress = false)
        {
            if (presenter == null)
            {
                SetStatus("LEVEL VIEW IS NOT CONFIGURED");
                return false;
            }

            HardGenerationResult result = _hardGenerator.Generate(seed, _settings);
            if (!result.Success)
            {
                SetStatus("HARD LEVEL GENERATION FAILED — RETRY");
                Debug.LogWarning($"Hard generation failed for seed {seed}: {result.FailureReason}", this);
                return false;
            }

            if (!restoreProgress && _progression != null &&
                !(_progression.CurrentLevelIsHard &&
                  _progression.CurrentLevelNumber == _hardLevelNumber) &&
                !_progression.SetActiveHardLevel(_hardLevelNumber, seed))
            {
                SetStatus("SAVE FAILED — RESTART TO RETRY");
                return false;
            }

            var nextHardSession = new HardModeSession(result.Level);
            bool restoreCompletedHard = restoreProgress && _progression != null &&
                _progression.IsCurrentLevelCompleted(_hardLevelNumber, seed);
            bool restoreHardPlacementsFailed = restoreProgress && !restoreCompletedHard &&
                _progression != null &&
                _progression.HasInvalidSavedHardPlacements(_hardLevelNumber, seed);
            if (restoreCompletedHard)
            {
                for (int i = 0; i < result.Witness.Count; i++)
                {
                    PiecePlacement placement = result.Witness[i];
                    if (nextHardSession.TryPlace(placement.PieceId, placement.Translation) != PlacementValidity.Valid)
                    {
                        nextHardSession.Reset();
                        restoreCompletedHard = false;
                        restoreHardPlacementsFailed = true;
                        break;
                    }
                }
            }
            else if (restoreProgress && _progression != null &&
                     _progression.TryGetSavedHardPlacements(_hardLevelNumber, seed,
                         out List<PiecePlacement> savedHardPlacements))
            {
                for (int i = 0; i < savedHardPlacements.Count; i++)
                {
                    PiecePlacement placement = savedHardPlacements[i];
                    if (nextHardSession.TryPlace(placement.PieceId, placement.Translation) !=
                        PlacementValidity.Valid)
                    {
                        nextHardSession.Reset();
                        restoreHardPlacementsFailed = true;
                        break;
                    }
                }
            }

            if (restoreHardPlacementsFailed && _progression != null &&
                !_progression.ResetInvalidHardPlacements(_hardLevelNumber, seed))
            {
                SetStatus("SAVE FAILED — RESTART TO RETRY");
                return false;
            }

            // Commit the new in-memory mode only after generation, restoration,
            // and any required durable snapshot repair have all succeeded.
            _completionRaised = false;
            _hardCatchUpNormalRestorePending = false;
            _isHardMode = true;
            _isDailyChallenge = false;
            _dailyDateKey = string.Empty;
            _currentSeed = seed;
            _currentLevelNumber = _hardLevelNumber;
            _session = null;
            _witness = null;
            _hardSession = nextHardSession;
            _hardWitness = result.Witness;

            presenter.Present(_hardSession);
            presenter.SetInteractionEnabled(!_isPaused);
            UpdateLevelLabel();
            RaiseLevelChanged(_hardLevelNumber);
            SetStatus(string.Empty);
            if (restoreCompletedHard && _hardSession.IsComplete)
                HandleLevelCompleted();
            return true;
        }

        private bool GenerateAndPresent(
            int seed, bool advanceLevel, bool restorePlacements, int targetLevelOverride = 0,
            GenerationResult preparedResult = null)
        {
            if (presenter == null)
            {
                SetStatus("LEVEL VIEW IS NOT CONFIGURED");
                return false;
            }

            PuzzleGenerationSettings generationSettings = _isDailyChallenge
                ? DailyGenerationSettings
                : _settings;
            GenerationResult result = preparedResult ?? _generator.Generate(seed, generationSettings);
            if (!result.Success)
            {
                SetStatus(_isDailyChallenge
                    ? "DAILY PUZZLE GENERATION FAILED — RETRY"
                    : "LEVEL GENERATION FAILED — RETRY");
                if (_isDailyChallenge)
                    Debug.LogWarning(
                        $"Daily puzzle generation failed for {_dailyDateKey} (seed {seed}, generator v{PuzzleGenerator.CurrentGeneratorVersion}): {result.FailureReason}",
                        this);
                else
                    Debug.LogWarning($"Puzzle generation failed for seed {seed}: {result.FailureReason}", this);
                // Do not substitute a fallback seed or commit a new Daily snapshot.
                // The same date/seed can be retried without changing the shared puzzle.
                return false;
            }

            int targetLevelNumber = targetLevelOverride > 0
                ? targetLevelOverride
                : advanceLevel
                    ? (_currentLevelNumber < int.MaxValue ? _currentLevelNumber + 1 : int.MaxValue)
                    : _currentLevelNumber;
            var nextSession = new PuzzleSession(result.Level);
            bool restoredCompletedLevel = !_isDailyChallenge && restorePlacements &&
                _progression != null && _progression.IsCurrentLevelCompleted(targetLevelNumber, seed);
            bool dailySnapshotFound = false;
            bool restoreFailed = _isDailyChallenge && restorePlacements && _progression != null &&
                _progression.HasInvalidSavedDailyPlacements(_dailyDateKey, seed);
            if (!restoredCompletedLevel && !_isDailyChallenge && restorePlacements &&
                _progression != null &&
                _progression.HasInvalidSavedPlacements(targetLevelNumber, seed))
                restoreFailed = true;

            if (restoredCompletedLevel)
            {
                for (int i = 0; i < result.Witness.Count; i++)
                {
                    PiecePlacement placement = result.Witness[i];
                    if (nextSession.TryPlace(placement.PieceId, placement.Translation) != PlacementValidity.Valid)
                    {
                        restoreFailed = true;
                        break;
                    }
                }
            }
            else if (_isDailyChallenge && restorePlacements && _progression != null &&
                     _progression.TryGetSavedDailyPlacements(_dailyDateKey, seed,
                         out List<PiecePlacement> dailySaved))
            {
                dailySnapshotFound = true;
                for (int i = 0; i < dailySaved.Count; i++)
                {
                    PiecePlacement placement = dailySaved[i];
                    if (nextSession.TryPlace(placement.PieceId, placement.Translation) != PlacementValidity.Valid)
                    {
                        restoreFailed = true;
                        break;
                    }
                }
            }
            else if (!_isDailyChallenge && restorePlacements && _progression != null &&
                     _progression.TryGetSavedPlacements(targetLevelNumber, seed, out List<PiecePlacement> saved))
            {
                for (int i = 0; i < saved.Count; i++)
                {
                    PiecePlacement placement = saved[i];
                    if (nextSession.TryPlace(placement.PieceId, placement.Translation) != PlacementValidity.Valid)
                    {
                        restoreFailed = true;
                        break;
                    }
                }
            }

            if (restoreFailed)
            {
                nextSession.Reset();
                restoredCompletedLevel = false;
            }

            bool mustStartFreshSnapshot = restoreFailed || (!restorePlacements && !_isDailyChallenge);
            if (!_isDailyChallenge && mustStartFreshSnapshot && _progression != null)
            {
                bool snapshotSaved = restoreFailed
                    ? _progression.ResetInvalidNormalPlacements(targetLevelNumber, seed)
                    : _progression.SetActiveLevel(targetLevelNumber, seed, true);
                if (!snapshotSaved)
                {
                    SetStatus("SAVE FAILED — RESTART TO RETRY");
                    return false;
                }
            }
            if (_isDailyChallenge && _progression != null &&
                (!dailySnapshotFound || restoreFailed) &&
                !_progression.SaveActiveDailyPuzzle(_dailyDateKey, seed, nextSession))
            {
                HandleDailySnapshotSaveFailure();
                return false;
            }

            _completionRaised = false;
            _hardCatchUpNormalRestorePending = false;
            _isHardMode = false;
            _hardSession = null;
            _hardWitness = null;
            _currentSeed = seed;
            _currentLevelNumber = targetLevelNumber;
            _session = nextSession;
            _witness = result.Witness;

            presenter.Present(_session);
            presenter.SetInteractionEnabled(!_isPaused);
            UpdateLevelLabel();
            RaiseLevelChanged(_currentLevelNumber);
            SetStatus(string.Empty);
            if (_session.IsComplete)
                HandleLevelCompleted();
            return true;
        }

        public bool CanUndo => !_isPaused && presenter != null && !IsCurrentLevelComplete && presenter.CanUndo;

        /// <summary>Takes back the last placed piece and saves the shorter placement list.</summary>
        public bool UndoLastMove()
        {
            if (!CanUndo || !presenter.UndoLastPlacement()) return false;
            if (PersistProgress()) SetStatus(string.Empty);
            return true;
        }

        private void HandlePlacementRemoved()
        {
            if (_progression == null) return;
            if (PersistProgress()) SetStatus(string.Empty);
        }

        private void HandlePlacementCommitted()
        {
            if (_progression == null) return;
            if (!PersistProgress()) return;
            HapticFeedback.TryVibrate(_progression.VibrationEnabled);
        }

        private void HandleDailySnapshotSaveFailure()
        {
            bool dailyExpired = !IsDailyChallengeCurrentUtcDate(
                true, _dailyDateKey, DateTime.UtcNow);
            if (dailyExpired)
            {
                SetPaused(true);
                SetStatus("DAILY CHALLENGE EXPIRED — START TODAY'S PUZZLE");
            }
            else
            {
                SetStatus("SAVE FAILED — RESTART TO RETRY");
            }
        }

        // Saves the active session; on failure rolls back to the last durable snapshot.
        private bool PersistProgress()
        {
            if (_progression == null) return true;

            if (_isHardMode && _hardSession != null)
            {
                if (!_progression.SaveActiveHardPuzzle(
                    _hardLevelNumber, _currentSeed, _hardSession))
                {
                    RestoreLastDurableHardSession();
                    SetStatus("SAVE FAILED — LAST MOVE REVERTED");
                    return false;
                }
            }
            else if (_isDailyChallenge && _session != null)
            {
                if (!_progression.SaveActiveDailyPuzzle(_dailyDateKey,
                    GameProgression.GetDailySeed(_dailyDateKey), _session))
                {
                    RestoreLastDurableDailySession();
                    bool dailyExpired = !IsDailyChallengeCurrentUtcDate(
                        true, _dailyDateKey, DateTime.UtcNow);
                    if (dailyExpired)
                    {
                        SetPaused(true);
                        SetStatus("DAILY CHALLENGE EXPIRED — START TODAY'S PUZZLE");
                    }
                    else
                    {
                        SetStatus("SAVE FAILED — LAST MOVE REVERTED");
                    }
                    return false;
                }
            }
            else if (_session != null)
            {
                if (!_progression.SaveActivePuzzle(_currentLevelNumber, _currentSeed, _session))
                {
                    RestoreLastDurablePuzzleSession();
                    SetStatus("SAVE FAILED — LAST MOVE REVERTED");
                    return false;
                }
            }

            return true;
        }

        private void RestoreLastDurableDailySession()
        {
            if (_session == null || presenter == null) return;

            var restoredSession = new PuzzleSession(_session.Level);
            if (_progression != null &&
                _progression.TryGetSavedDailyPlacements(_dailyDateKey,
                    GameProgression.GetDailySeed(_dailyDateKey),
                    out List<PiecePlacement> savedPlacements))
            {
                for (int i = 0; i < savedPlacements.Count; i++)
                {
                    PiecePlacement placement = savedPlacements[i];
                    if (restoredSession.TryPlace(placement.PieceId, placement.Translation) !=
                        PlacementValidity.Valid)
                    {
                        restoredSession.Reset();
                        Debug.LogError(
                            $"Saved Daily placement snapshot is invalid for {_dailyDateKey}.",
                            this);
                        break;
                    }
                }
            }

            _completionRaised = false;
            _session = restoredSession;
            presenter.Present(_session);
            presenter.SetInteractionEnabled(!_isPaused);
        }

        private void RestoreLastDurableHardSession()
        {
            if (_hardSession == null || presenter == null) return;

            var restoredSession = new HardModeSession(_hardSession.Level);
            if (_progression != null &&
                _progression.TryGetSavedHardPlacements(_hardLevelNumber, _currentSeed,
                    out List<PiecePlacement> savedPlacements))
            {
                for (int i = 0; i < savedPlacements.Count; i++)
                {
                    PiecePlacement placement = savedPlacements[i];
                    if (restoredSession.TryPlace(placement.PieceId, placement.Translation) !=
                        PlacementValidity.Valid)
                    {
                        restoredSession.Reset();
                        Debug.LogError(
                            $"Saved Hard placement snapshot is invalid for level {_hardLevelNumber}.",
                            this);
                        break;
                    }
                }
            }

            _completionRaised = false;
            _hardSession = restoredSession;
            presenter.Present(_hardSession);
            presenter.SetInteractionEnabled(!_isPaused);
        }

        private void RestoreLastDurablePuzzleSession()
        {
            if (_session == null || presenter == null) return;

            var restoredSession = new PuzzleSession(_session.Level);
            if (_progression != null &&
                _progression.TryGetSavedPlacements(_currentLevelNumber, _currentSeed,
                    out List<PiecePlacement> savedPlacements))
            {
                for (int i = 0; i < savedPlacements.Count; i++)
                {
                    PiecePlacement placement = savedPlacements[i];
                    if (restoredSession.TryPlace(placement.PieceId, placement.Translation) !=
                        PlacementValidity.Valid)
                    {
                        // A durable snapshot should already be valid for this generated level.
                        // If it is not, prefer a clean playable board over retaining an unsaved move.
                        restoredSession.Reset();
                        Debug.LogError(
                            $"Saved placement snapshot is invalid for level {_currentLevelNumber}.",
                            this);
                        break;
                    }
                }
            }

            _completionRaised = false;
            _session = restoredSession;
            presenter.Present(_session);
            presenter.SetInteractionEnabled(!_isPaused);
        }

        private void HandleLevelCompleted()
        {
            if (_completionRaised || !IsCurrentLevelComplete)
                return;

            if (_isDailyChallenge && !IsDailyChallengeCurrentUtcDate(
                true, _dailyDateKey, DateTime.UtcNow))
            {
                SetPaused(true);
                SetStatus("DAILY CHALLENGE EXPIRED — START TODAY'S PUZZLE");
                return;
            }

            bool completionSaved = _progression != null;
            if (completionSaved)
            {
                if (_isHardMode)
                    completionSaved = _progression.RecordHardLevelCompletionForSession(
                        _hardLevelNumber, _currentSeed, _hardSession.PendingBonusCoins);
                else if (_isDailyChallenge)
                    completionSaved = _progression.RecordDailyCompletion(_dailyDateKey);
                else
                    completionSaved = _progression.RecordLevelCompletionForSession(
                        _currentLevelNumber, _currentSeed);
            }

            if (!completionSaved)
            {
                _completionRaised = false;
                SetPaused(true);
                bool dailyExpiredDuringSave = _isDailyChallenge &&
                    !IsDailyChallengeCurrentUtcDate(true, _dailyDateKey, DateTime.UtcNow);
                SetStatus(dailyExpiredDuringSave
                    ? "DAILY CHALLENGE EXPIRED — START TODAY'S PUZZLE"
                    : _isDailyChallenge
                        ? "SAVE FAILED — HOME, THEN RETRY DAILY"
                        : "SAVE FAILED — RESTART TO RETRY");
                return;
            }

            _completionRaised = true;
            SetPaused(true);
            SetStatus("LEVEL COMPLETE!");
            RaiseLevelCompleted();
        }


        private void RaiseLevelChanged(int levelNumber)
        {
            Action<int> listeners = LevelChanged;
            if (listeners == null) return;

            foreach (Action<int> listener in listeners.GetInvocationList())
            {
                try
                {
                    listener(levelNumber);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
        }

        private void RaiseLevelCompleted()
        {
            Action listeners = LevelCompleted;
            if (listeners == null) return;

            foreach (Action listener in listeners.GetInvocationList())
            {
                try
                {
                    listener();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
        }

        private void UpdateLevelLabel()
        {
            if (levelLabel == null) return;
            if (_isDailyChallenge)
                LocalizedUiText.Bind(levelLabel, "DAILY CHALLENGE");
            else if (_isHardMode)
                LocalizedUiText.BindFormat(levelLabel, "LEVEL {0}", _hardLevelNumber);
            else
                LocalizedUiText.BindFormat(levelLabel, "LEVEL {0}", _currentLevelNumber);
        }

        private void SetStatus(string message)
        {
            if (statusLabel != null)
                LocalizedUiText.Bind(statusLabel, message);
        }

        private void OnDestroy()
        {
            if (presenter != null)
            {
                presenter.LevelCompleted -= HandleLevelCompleted;
                presenter.PlacementCommitted -= HandlePlacementCommitted;
                presenter.PlacementRemoved -= HandlePlacementRemoved;
            }
        }
    }
}
