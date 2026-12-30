namespace SlackWater.Domain.Planning;

/// <summary>A berth index and an arrival step; a call without a place has berth -1.</summary>
internal readonly record struct Placement(int Berth, int Step)
{
    public static readonly Placement None = new(-1, -1);

    public bool IsPlaced => Berth >= 0;
}

/// <summary>Calls placed one by one, each at the earliest step that clashes with none placed before.</summary>
internal sealed class Schedule
{
    private readonly Candidate[] _candidates;
    private readonly int _berths;
    private readonly Placement[] _placements;
    private readonly long[] _arrivals;
    private readonly int[] _spans;
    private readonly PairOffsets _pairs;
    private readonly ulong[] _channel = new ulong[StepSet.Words];
    private readonly ulong[] _occupied;

    public Schedule(PairOffsets pairs, Candidate[] candidates, int berths)
    {
        _pairs = pairs;
        _candidates = candidates;
        _berths = berths;
        _placements = new Placement[candidates.Length];
        Array.Fill(_placements, Placement.None);
        _arrivals = new long[candidates.Length];
        _spans = new int[candidates.Length];
        _occupied = new ulong[berths * StepSet.Words];
    }

    /// <summary>Priority times minutes, summed over all calls.</summary>
    public long Cost { get; private set; }

    /// <summary>Stays compared so far: the measure of the work done, since a clock may not be read.</summary>
    public long Work { get; private set; }

    public IReadOnlyList<Placement> Placements => _placements;

    public long CostOf(int call, int step) =>
        _candidates[call].Call.Priority * (step < 0 ? DayPlanCost.LeftOutMinutes : step * (ArrivalSteps.Length / TimeSpan.TicksPerMinute));

    public void LeaveAllOut()
    {
        Array.Fill(_placements, Placement.None);
        Cost = 0;
        for (var call = 0; call < _candidates.Length; call++)
        {
            Cost += CostOf(call, -1);
        }
    }

    public void Remove(int call)
    {
        if (_placements[call].IsPlaced)
        {
            Cost += CostOf(call, -1) - CostOf(call, _placements[call].Step);
            _placements[call] = Placement.None;
        }
    }

    public void CopyFrom(Schedule other)
    {
        other._placements.CopyTo(_placements, 0);
        other._arrivals.CopyTo(_arrivals, 0);
        other._spans.CopyTo(_spans, 0);
        Cost = other.Cost;
    }

    /// <summary>
    /// Places an unplaced call at its best berth, if any. Noise makes the choice between berths random by up to that many
    /// steps, so the search also tries a berth that is not the quickest.
    /// </summary>
    public void Insert(int call, SeededRandom random, int noise)
    {
        var candidate = _candidates[call];
        CollectBlocked(call);

        var chosen = Placement.None;
        var bestScore = int.MaxValue;
        var ties = 0;
        for (var berth = 0; berth < _berths; berth++)
        {
            var step = StepSet.First(candidate.FreeAt(berth), _channel, _occupied.AsSpan(berth * StepSet.Words, StepSet.Words));
            if (step < 0)
            {
                continue;
            }

            var score = noise > 0 ? step + random.Below(noise) : step;
            ties = score < bestScore ? 1 : ties + (score == bestScore ? 1 : 0);
            if (score < bestScore || (score == bestScore && random.Below(ties) == 0))
            {
                chosen = new Placement(berth, step);
                bestScore = score;
            }
        }

        if (chosen.IsPlaced)
        {
            Place(call, chosen);
        }
    }

    private void Place(int call, Placement placement)
    {
        var candidate = _candidates[call];
        _placements[call] = placement;
        _arrivals[call] = candidate.Requested + (placement.Step * ArrivalSteps.Length);
        _spans[call] = candidate.SpanAt(placement.Step);
        Cost += CostOf(call, placement.Step) - CostOf(call, -1);
    }

    private void CollectBlocked(int call)
    {
        Array.Clear(_channel);
        Array.Clear(_occupied);
        var candidate = _candidates[call];
        for (var other = 0; other < _placements.Length; other++)
        {
            var placement = _placements[other];
            if (!placement.IsPlaced)
            {
                continue;
            }

            // Counted even when too far apart to clash: looking takes time too, and the budget stands in for a clock.
            Work++;
            if (!_pairs.CanMeet(candidate, _arrivals[other], _candidates[other].Stay))
            {
                continue;
            }

            var offsets = _pairs.Between(call, other, _spans[other]);
            var berth = _occupied.AsSpan(placement.Berth * StepSet.Words, StepSet.Words);
            var at = 0;
            foreach (var span in candidate.Spans)
            {
                for (var range = 0; range < PairOffsets.Ranges; range++, at += 2)
                {
                    var first = Math.Max(span.First, placement.Step + offsets[at]);
                    var last = Math.Min(span.Last, placement.Step + offsets[at + 1]);
                    if (first <= last)
                    {
                        StepSet.Add(range < Clashes.ChannelRanges ? _channel : berth, first, last);
                    }
                }
            }
        }
    }
}
