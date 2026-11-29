using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace JT.Domain
{
    public sealed class GenerationResult
    {
        private readonly ReadOnlyCollection<PiecePlacement> _witness;

        public bool Success { get; }
        public PuzzleLevel Level { get; }
        public IReadOnlyList<PiecePlacement> Witness => _witness;
        public string FailureReason { get; }
        public SolverResult Validation { get; }

        private GenerationResult(bool success, PuzzleLevel level,
            IList<PiecePlacement> witness, string failureReason, SolverResult validation)
        {
            Success = success;
            Level = level;
            _witness = (witness == null ? new List<PiecePlacement>() :
                new List<PiecePlacement>(witness)).AsReadOnly();
            FailureReason = failureReason;
            Validation = validation;
        }

        public static GenerationResult Succeeded(PuzzleLevel level,
            IList<PiecePlacement> witness, SolverResult validation) =>
            new GenerationResult(true, level, witness, null, validation);

        public static GenerationResult Failed(string reason, SolverResult validation = null) =>
            new GenerationResult(false, null, null, reason, validation);
    }
}
