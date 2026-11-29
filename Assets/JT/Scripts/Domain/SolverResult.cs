using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace JT.Domain
{
    public enum SolverStatus
    {
        Solved,
        Unsolvable,
        BudgetExceeded
    }

    public sealed class SolverResult
    {
        private readonly ReadOnlyCollection<PiecePlacement> _placements;

        public SolverStatus Status { get; }
        public int ExploredNodes { get; }
        public IReadOnlyList<PiecePlacement> Placements => _placements;
        public bool IsSolved => Status == SolverStatus.Solved;

        public SolverResult(SolverStatus status, int exploredNodes, IList<PiecePlacement> placements)
        {
            Status = status;
            ExploredNodes = exploredNodes;
            var copy = placements == null ? new List<PiecePlacement>() : new List<PiecePlacement>(placements);
            _placements = copy.AsReadOnly();
        }
    }
}
