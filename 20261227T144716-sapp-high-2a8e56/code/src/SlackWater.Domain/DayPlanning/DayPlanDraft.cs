using System.Runtime.Intrinsics;

namespace SlackWater.Domain.DayPlanning;

/// <summary>A plan under construction. Every candidate with a place fits all the others.</summary>
internal sealed class DayPlanDraft(DayPlanProblem problem)
{
    private readonly Candidate[] _candidates = problem.Candidates;
    private readonly ConflictTable _conflicts = new(problem);
    private readonly Placement?[] _placements = new Placement?[problem.Candidates.Length];
    private readonly int[] _berths = new int[problem.Candidates.Length];
    private readonly ulong[]?[] _closedBy = new ulong[problem.Candidates.Length][];
    private readonly Vector256<ulong>[] _closedAtBerth = new Vector256<ulong>[problem.Berths.Length];

    public long Cost { get; private set; } = problem.Candidates.Sum(candidate => candidate.LeftOutCost);

    public IEnumerable<Placement> Placements => _placements.OfType<Placement>();

    public Placement? PlacementOf(int candidate) => _placements[candidate];

    public long CostOf(int candidate) => _placements[candidate] is { } placement
        ? _candidates[candidate].CostAt(placement.Step)
        : _candidates[candidate].LeftOutCost;

    public void Place(Placement placement)
    {
        var candidate = placement.Candidate;
        Cost -= CostOf(candidate);
        _placements[candidate] = placement;
        _berths[candidate] = placement.Berth;
        _closedBy[candidate] = _conflicts.ClosedBy(candidate, placement.Step);
        Cost += CostOf(candidate);
    }

    public void Remove(int candidate)
    {
        Cost -= CostOf(candidate);
        _placements[candidate] = null;
        _closedBy[candidate] = null;
        Cost += CostOf(candidate);
    }

    /// <summary>Whether a candidate, where it is now, stands in the way of another placement.</summary>
    public bool Blocks(int candidate, Placement wanted)
    {
        var closed = _closedBy[candidate];
        return closed is not null
            && (StepSet.Contains(closed, ConflictTable.ChannelSet(wanted.Candidate), wanted.Step)
                || (_berths[candidate] == wanted.Berth
                    && StepSet.Contains(closed, ConflictTable.BerthSet(wanted.Candidate), wanted.Step)));
    }

    /// <summary>
    /// Gives a candidate the first step that fits, after leaving out some. Of the berths with the same step
    /// the first one counted from the given berth wins.
    /// </summary>
    public void PlaceFirst(int candidate, int firstBerth, int skips)
    {
        for (var block = StepSet.BlockOf(_candidates[candidate].FirstStep); block < StepSet.WordCount; block += StepSet.WordsPerBlock)
        {
            if (FirstInBlock(candidate, block, firstBerth, skips) is { } placement)
            {
                Place(placement);
                return;
            }
        }
    }

    private Placement? FirstInBlock(int candidate, int block, int firstBerth, int skips)
    {
        var openSteps = _candidates[candidate].OpenSteps;
        var openInChannel = ~CollectClosed(candidate, block);
        Placement? first = null;
        for (var offset = 0; offset < _closedAtBerth.Length; offset++)
        {
            var berth = (firstBerth + offset) % _closedAtBerth.Length;
            var free = Vector256.LoadUnsafe(ref openSteps[(berth * StepSet.WordCount) + block]) & openInChannel & ~_closedAtBerth[berth];
            if (free != Vector256<ulong>.Zero
                && StepSet.FirstInBlock(free, block, skips) is { } step
                && (first is null || step < first.Value.Step))
            {
                first = new Placement(candidate, berth, step);
            }
        }

        return first;
    }

    /// <summary>Collects what the placed candidates close: per berth in the field, in the channel as the result.</summary>
    private Vector256<ulong> CollectClosed(int candidate, int block)
    {
        Array.Clear(_closedAtBerth);
        var channel = ConflictTable.ChannelSet(candidate) + block;
        var berth = ConflictTable.BerthSet(candidate) + block;
        var closedInChannel = Vector256<ulong>.Zero;
        for (var other = 0; other < _closedBy.Length; other++)
        {
            var closed = _closedBy[other];
            if (closed is not null)
            {
                closedInChannel |= Vector256.LoadUnsafe(ref closed[channel]);
                _closedAtBerth[_berths[other]] |= Vector256.LoadUnsafe(ref closed[berth]);
            }
        }

        return closedInChannel;
    }
}
