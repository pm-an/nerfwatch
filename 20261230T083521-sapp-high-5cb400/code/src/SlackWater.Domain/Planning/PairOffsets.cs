namespace SlackWater.Domain.Planning;

/// <summary>
/// The clashes between two calls, worked out once as steps relative to the step of the call already placed, so that
/// the search only has to add them up.
/// </summary>
internal sealed class PairOffsets
{
    public const int Ranges = Clashes.ChannelRanges + 1;

    private readonly Candidate[] _candidates;
    private readonly int[]?[][] _offsets;
    private readonly long _longestTransit;
    private readonly long _longestTurnaround;
    private readonly int _mostSpans;

    public PairOffsets(Candidate[] candidates)
    {
        _candidates = candidates;
        _offsets = new int[]?[candidates.Length][];
        var spans = candidates.SelectMany(candidate => candidate.Spans).ToArray();
        _longestTransit = spans.Max(span => span.Transit);
        _longestTurnaround = spans.Max(span => span.Turnaround);
        _mostSpans = candidates.Max(candidate => candidate.Spans.Length);
    }

    /// <summary>False when a stay is so far from every possible arrival of a candidate that they cannot clash.</summary>
    public bool CanMeet(Candidate candidate, long arrival, long stay)
    {
        var reach = (2 * _longestTransit) + _longestTurnaround;
        var latest = candidate.Requested + ((ArrivalSteps.Count - 1) * ArrivalSteps.Length);
        return arrival + stay + reach > candidate.Requested && arrival - reach < latest + candidate.Stay;
    }

    /// <summary>
    /// For each rule span of the call, pairs of first and last blocked step: the channel ranges, then the berth range.
    /// </summary>
    public int[] Between(int call, int other, int otherSpan)
    {
        var row = _offsets[call] ??= new int[]?[_candidates.Length * _mostSpans];
        return row[(otherSpan * _candidates.Length) + other] ??= Compute(_candidates[call], _candidates[other], otherSpan);
    }

    private static int[] Compute(Candidate candidate, Candidate other, int otherSpan)
    {
        var placed = other.Spans[otherSpan];
        var stay = new PlacedStay(other.Call.Visit.CallId, string.Empty, other.Requested, other.Requested + other.Stay, placed.Transit);
        var offsets = new int[candidate.Spans.Length * Ranges * 2];
        Span<OpenRange> ranges = stackalloc OpenRange[Ranges];
        var at = 0;
        foreach (var span in candidate.Spans)
        {
            Clashes.Channel(candidate.Stay, span.Transit, stay, ranges);
            // Both ships must keep their own turnaround, so the longer one counts.
            ranges[Clashes.ChannelRanges] = Clashes.Berth(candidate.Stay, Math.Max(span.Turnaround, placed.Turnaround), stay);
            foreach (var range in ranges)
            {
                offsets[at++] = FloorSteps(range.After - candidate.Requested) + 1;
                offsets[at++] = FloorSteps(range.Before - candidate.Requested - 1);
            }
        }

        return offsets;
    }

    private static int FloorSteps(long ticks)
    {
        var steps = ticks / ArrivalSteps.Length;
        return (int)(ticks < 0 && steps * ArrivalSteps.Length != ticks ? steps - 1 : steps);
    }
}
