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
        private PuzzleGenerationSettings _settings;
        private PuzzleSession _session;
        private IReadOnlyList<PiecePlacement> _witness;
        private int _currentSeed;
        private int _currentLevelNumber;
        private bool _isPaused;

        public event Action<int> LevelChanged;
        public event Action LevelCompleted;

        private bool _completionRaised;

        public PuzzleSession CurrentSession => _session;
        public int CurrentSeed => _currentSeed;
        public int CurrentLevelNumber => _currentLevelNumber;
        public bool IsPaused => _isPaused;

        private void OnValidate()
        {
            NormalizeGenerationSettings();
        }

        private void Awake()
        {
            NormalizeGenerationSettings();
            _generator = new PuzzleGenerator();
            _settings = new PuzzleGenerationSettings(
                minimumPieces, maximumPieces,
                minimumCellsPerPiece, maximumCellsPerPiece,
                boardWidth, boardHeight,
                generationAttemptBudget, solverNodeBudget);

            if (presenter != null)
                presenter.LevelCompleted += HandleLevelCompleted;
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
            _currentLevelNumber = Mathf.Max(1, startingLevelNumber);
            GenerateAndPresent(startingSeed, false);
        }

        public bool TryShowHint()
        {
            if (_isPaused || _session == null || _witness == null || presenter == null || _session.IsComplete)
                return false;

            for (int i = 0; i < _witness.Count; i++)
            {
                PiecePlacement placement = _witness[i];
                if (_session.IsPiecePlaced(placement.PieceId)) continue;
                if (_session.PreviewPlacement(placement.PieceId, placement.Translation) != PlacementValidity.Valid)
                    continue;
                presenter.ShowHint(placement);
                return true;
            }

            return false;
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
            presenter.Present(_session);
            presenter.SetInteractionEnabled(!_isPaused);
            SetStatus("LEVEL RESTARTED");
        }

        public void GenerateNextLevel()
        {
            int nextSeed = unchecked(_currentSeed + 1);
            GenerateAndPresent(nextSeed, true);
        }

        public void RetryCurrentSeed()
        {
            if (_session == null)
            {
                GenerateAndPresent(startingSeed, false);
                return;
            }

            GenerateAndPresent(_currentSeed, false);
        }

        private void GenerateAndPresent(int seed, bool advanceLevel)
        {
            if (presenter == null)
            {
                SetStatus("LEVEL VIEW IS NOT CONFIGURED");
                return;
            }

            GenerationResult result = _generator.Generate(seed, _settings);
            if (!result.Success)
            {
                SetStatus("LEVEL GENERATION FAILED — RETRY");
                Debug.LogWarning($"Puzzle generation failed for seed {seed}: {result.FailureReason}", this);
                return;
            }

            _completionRaised = false;
            _currentSeed = seed;
            if (advanceLevel) _currentLevelNumber++;
            _session = new PuzzleSession(result.Level);
            _witness = result.Witness;
            presenter.Present(_session);
            presenter.SetInteractionEnabled(!_isPaused);
            UpdateLevelLabel();
            LevelChanged?.Invoke(_currentLevelNumber);
            SetStatus(string.Empty);
        }

        private void HandleLevelCompleted()
        {
            if (_completionRaised || _session == null || !_session.IsComplete)
                return;

            _completionRaised = true;
            SetPaused(true);
            SetStatus("LEVEL COMPLETE!");
            LevelCompleted?.Invoke();
        }

        private void UpdateLevelLabel()
        {
            if (levelLabel != null)
                levelLabel.text = "LEVEL " + _currentLevelNumber;
        }

        private void SetStatus(string message)
        {
            if (statusLabel != null)
                statusLabel.text = message;
        }

        private void OnDestroy()
        {
            if (presenter != null)
                presenter.LevelCompleted -= HandleLevelCompleted;
        }
    }
}
