using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace JT.Domain
{
    /// <summary>
    /// Hard-mode-only level rules. Normal PuzzleLevel and PuzzleSession semantics remain unchanged.
    /// Each numbered cell requires exactly its configured number of block units.
    /// </summary>
    public sealed class HardModeLevel
    {
        public const int CoinCellCount = 3;
        public const int CoinsPerCell = 5;

        private readonly Dictionary<CellCoord, int> _requiredHits;
        private readonly HashSet<CellCoord> _coinCells;
        private readonly ReadOnlyCollection<PieceDefinition> _pieces;

        public PuzzleLevel BaseLevel { get; }
        public int Seed => BaseLevel.Seed;
        public IReadOnlyList<PieceDefinition> Pieces => _pieces;
        public IReadOnlyDictionary<CellCoord, int> NumberedCells =>
            new ReadOnlyDictionary<CellCoord, int>(_requiredHits);
        public IReadOnlyCollection<CellCoord> CoinCells =>
            Array.AsReadOnly(CopyCoinCells());
        public int MaximumBonusCoins => _coinCells.Count * CoinsPerCell;

        public HardModeLevel(PuzzleLevel baseLevel,
            IDictionary<CellCoord, int> requiredHits,
            IEnumerable<CellCoord> coinCells,
            IEnumerable<PieceDefinition> pieces)
        {
            BaseLevel = baseLevel ?? throw new ArgumentNullException(nameof(baseLevel));
            if (requiredHits == null) throw new ArgumentNullException(nameof(requiredHits));
            if (coinCells == null) throw new ArgumentNullException(nameof(coinCells));
            if (pieces == null) throw new ArgumentNullException(nameof(pieces));

            _requiredHits = new Dictionary<CellCoord, int>();
            foreach (KeyValuePair<CellCoord, int> pair in requiredHits)
            {
                if (!baseLevel.IsTargetCell(pair.Key) || pair.Value < 1 || pair.Value > 3)
                    throw new ArgumentException("Numbered cells must be target cells requiring 1, 2, or 3 hits.", nameof(requiredHits));
                _requiredHits.Add(pair.Key, pair.Value);
            }

            _coinCells = new HashSet<CellCoord>();
            foreach (CellCoord cell in coinCells)
            {
                if (!baseLevel.IsTargetCell(cell) || _requiredHits.ContainsKey(cell) || !_coinCells.Add(cell))
                    throw new ArgumentException("Coin cells must be unique target cells separate from numbered cells.", nameof(coinCells));
            }
            if (_coinCells.Count != CoinCellCount)
                throw new ArgumentException("A Hard level must contain exactly three coin cells.", nameof(coinCells));

            var pieceList = new List<PieceDefinition>(pieces);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            int unitCount = 0;
            for (int i = 0; i < pieceList.Count; i++)
            {
                if (pieceList[i] == null || !ids.Add(pieceList[i].Id))
                    throw new ArgumentException("Hard-mode pieces must be non-null and have unique IDs.", nameof(pieces));
                unitCount += pieceList[i].Shape.Count;
            }

            int requiredUnitCount = baseLevel.TargetCellCount;
            foreach (int hits in _requiredHits.Values) requiredUnitCount += hits - 1;
            if (unitCount != requiredUnitCount)
                throw new ArgumentException("Total piece units must equal the sum of all target hit requirements.", nameof(pieces));

            _pieces = pieceList.AsReadOnly();
        }

        public int RequiredHitsAt(CellCoord cell) => _requiredHits.TryGetValue(cell, out int hits) ? hits : 1;
        public bool IsNumberedCell(CellCoord cell) => _requiredHits.ContainsKey(cell);
        public bool IsTargetCell(CellCoord cell) => BaseLevel.IsTargetCell(cell);
        public bool IsCoinCell(CellCoord cell) => _coinCells.Contains(cell);

        public CellCoord[] CopyTargetCells() => BaseLevel.CopyTargetCells();

        private CellCoord[] CopyCoinCells()
        {
            var result = new CellCoord[_coinCells.Count];
            _coinCells.CopyTo(result);
            Array.Sort(result);
            return result;
        }
    }

    /// <summary>Authoritative Hard-mode placements, per-cell hit counts and optional coin collection.</summary>
    public sealed class HardModeSession
    {
        private readonly HardModeLevel _level;
        private readonly Dictionary<string, PiecePlacement> _placements = new Dictionary<string, PiecePlacement>(StringComparer.Ordinal);
        private readonly Dictionary<CellCoord, int> _hitCounts = new Dictionary<CellCoord, int>();
        private readonly HashSet<CellCoord> _collectedCoins = new HashSet<CellCoord>();

        public HardModeLevel Level => _level;
        public int PlacedPieceCount => _placements.Count;
        public bool IsComplete
        {
            get
            {
                CellCoord[] cells = _level.CopyTargetCells();
                for (int i = 0; i < cells.Length; i++)
                    if (GetHitCount(cells[i]) != _level.RequiredHitsAt(cells[i])) return false;
                return true;
            }
        }
        public int CollectedCoinCount => _collectedCoins.Count;
        public int PendingBonusCoins => _collectedCoins.Count * HardModeLevel.CoinsPerCell;
        public IReadOnlyCollection<CellCoord> CollectedCoins
        {
            get
            {
                var result = new CellCoord[_collectedCoins.Count];
                _collectedCoins.CopyTo(result);
                Array.Sort(result);
                return Array.AsReadOnly(result);
            }
        }

        public HardModeSession(HardModeLevel level)
        {
            _level = level ?? throw new ArgumentNullException(nameof(level));
        }

        public int GetHitCount(CellCoord cell) => _hitCounts.TryGetValue(cell, out int count) ? count : 0;

        public IReadOnlyCollection<CellCoord> OccupiedCells
        {
            get
            {
                var result = new CellCoord[_hitCounts.Count];
                _hitCounts.Keys.CopyTo(result, 0);
                Array.Sort(result);
                return Array.AsReadOnly(result);
            }
        }

        public IReadOnlyCollection<PiecePlacement> Placements
        {
            get
            {
                var result = new List<PiecePlacement>(_placements.Values);
                result.Sort((a, b) => string.CompareOrdinal(a.PieceId, b.PieceId));
                return result.AsReadOnly();
            }
        }

        public bool IsCoinCollected(CellCoord cell) => _collectedCoins.Contains(cell);

        public bool IsPiecePlaced(string pieceId) => !string.IsNullOrEmpty(pieceId) && _placements.ContainsKey(pieceId);

        public PlacementValidity PreviewPlacement(string pieceId, CellCoord translation)
        {
            PieceDefinition piece = FindPiece(pieceId);
            if (piece == null) return PlacementValidity.UnknownPiece;
            if (_placements.ContainsKey(piece.Id)) return PlacementValidity.AlreadyPlaced;

            for (int i = 0; i < piece.Shape.Count; i++)
            {
                if (!piece.Shape.Cells[i].TryTranslate(translation.X, translation.Y, out CellCoord cell) ||
                    !_level.IsTargetCell(cell))
                    return PlacementValidity.OutOfTarget;
                if (GetHitCount(cell) >= _level.RequiredHitsAt(cell))
                    return PlacementValidity.Overlap;
            }
            return PlacementValidity.Valid;
        }

        public PlacementValidity TryPlace(string pieceId, CellCoord translation)
        {
            PlacementValidity result = PreviewPlacement(pieceId, translation);
            if (result != PlacementValidity.Valid) return result;

            PieceDefinition piece = FindPiece(pieceId);
            for (int i = 0; i < piece.Shape.Count; i++)
            {
                CellCoord cell = piece.Shape.Cells[i] + translation;
                _hitCounts[cell] = GetHitCount(cell) + 1;
                if (_level.IsCoinCell(cell)) _collectedCoins.Add(cell);
            }
            _placements.Add(piece.Id, new PiecePlacement(piece.Id, translation));
            return PlacementValidity.Valid;
        }

        public void Reset()
        {
            _placements.Clear();
            _hitCounts.Clear();
            _collectedCoins.Clear();
        }

        private PieceDefinition FindPiece(string pieceId)
        {
            if (string.IsNullOrEmpty(pieceId)) return null;
            for (int i = 0; i < _level.Pieces.Count; i++)
                if (string.Equals(_level.Pieces[i].Id, pieceId, StringComparison.Ordinal))
                    return _level.Pieces[i];
            return null;
        }
    }

    public sealed class HardGenerationResult
    {
        private readonly ReadOnlyCollection<PiecePlacement> _witness;
        public bool Success { get; }
        public HardModeLevel Level { get; }
        public IReadOnlyList<PiecePlacement> Witness => _witness;
        public string FailureReason { get; }

        private HardGenerationResult(bool success, HardModeLevel level,
            IList<PiecePlacement> witness, string failureReason)
        {
            Success = success;
            Level = level;
            _witness = (witness == null ? new List<PiecePlacement>() :
                new List<PiecePlacement>(witness)).AsReadOnly();
            FailureReason = failureReason;
        }

        public static HardGenerationResult Succeeded(HardModeLevel level, IList<PiecePlacement> witness)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (witness == null || witness.Count != level.Pieces.Count)
                throw new ArgumentException("Hard witness must contain one placement per piece.", nameof(witness));

            var session = new HardModeSession(level);
            for (int i = 0; i < witness.Count; i++)
            {
                if (session.TryPlace(witness[i].PieceId, witness[i].Translation) != PlacementValidity.Valid)
                    throw new ArgumentException("Hard witness contains an invalid placement.", nameof(witness));
            }
            if (!session.IsComplete)
                throw new ArgumentException("Hard witness must satisfy every target hit requirement.", nameof(witness));
            return new HardGenerationResult(true, level, witness, null);
        }

        public static HardGenerationResult Failed(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Failure reason is required.", nameof(reason));
            return new HardGenerationResult(false, null, null, reason);
        }
    }

    /// <summary>
    /// Builds Hard levels from a constructive normal-mode witness, then adds single-cell
    /// overlay pieces for numbered-cell hits. This keeps normal generation and solving untouched.
    /// </summary>
    public sealed class HardPuzzleGenerator
    {
        public const int NumberedCellCount = 6;
        private const int MinimumTargetCells = NumberedCellCount + HardModeLevel.CoinCellCount;

        public HardGenerationResult Generate(int seed, PuzzleGenerationSettings settings)
        {
            if (settings == null) return HardGenerationResult.Failed("Hard generation settings are required.");
            int hardMinimumPieces = Math.Max(4, settings.MinimumPieces);
            int hardMaximumPieces = Math.Max(hardMinimumPieces, settings.MaximumPieces);
            int hardMinimumCells = Math.Max(3, settings.MinimumCellsPerPiece);
            int hardMaximumCells = Math.Max(hardMinimumCells, settings.MaximumCellsPerPiece);
            var hardSettings = new PuzzleGenerationSettings(
                hardMinimumPieces, hardMaximumPieces,
                hardMinimumCells, hardMaximumCells,
                Math.Max(settings.BoardWidth, hardMaximumCells),
                Math.Max(settings.BoardHeight, hardMaximumCells),
                settings.GenerationAttemptBudget, settings.SolverNodeBudget);

            GenerationResult baseResult = new PuzzleGenerator().Generate(seed, hardSettings);
            if (!baseResult.Success)
                return HardGenerationResult.Failed(baseResult.FailureReason);
            if (baseResult.Level.TargetCellCount < MinimumTargetCells)
                return HardGenerationResult.Failed("Hard generation requires at least nine target cells.");

            var random = new DeterministicRandom(unchecked(seed ^ 0x5F3759DF));
            CellCoord[] cells = baseResult.Level.CopyTargetCells();
            var shuffled = new List<CellCoord>(cells);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int swap = random.NextInt(i + 1);
                CellCoord value = shuffled[i];
                shuffled[i] = shuffled[swap];
                shuffled[swap] = value;
            }

            var numbered = new Dictionary<CellCoord, int>();
            var pieces = new List<PieceDefinition>(baseResult.Level.Pieces);
            var witness = new List<PiecePlacement>(baseResult.Witness);
            int extraIndex = 0;
            for (int i = 0; i < NumberedCellCount; i++)
            {
                int hits = 1 + random.NextInt(3);
                CellCoord cell = shuffled[i];
                numbered.Add(cell, hits);
                if (hits == 1) continue;
                for (int hit = 1; hit < hits; hit++)
                {
                    string id = "hard-hit-" + extraIndex++;
                    pieces.Add(new PieceDefinition(id, new PolyominoShape(new[] { new CellCoord(0, 0) })));
                    witness.Add(new PiecePlacement(id, cell));
                }
            }

            var coinCells = new List<CellCoord>(HardModeLevel.CoinCellCount);
            for (int i = NumberedCellCount; i < MinimumTargetCells; i++)
                coinCells.Add(shuffled[i]);

            var level = new HardModeLevel(baseResult.Level, numbered, coinCells, pieces);
            return HardGenerationResult.Succeeded(level, witness);
        }
    }
}