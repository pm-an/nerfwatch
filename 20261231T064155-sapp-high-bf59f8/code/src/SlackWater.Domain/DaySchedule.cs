namespace SlackWater.Domain;

/// <summary>Which candidate lies where. Placing one finds the earliest delay beside those already placed.</summary>
internal sealed class DaySchedule
{
    private const int None = -1;

    private readonly DayCandidate[] _candidates;
    private readonly Placement[] _placements;
    private readonly ulong[] _channelBlocked = DelaySet.Empty(DayCandidate.Delays);
    private readonly ulong[][] _berthBlocked;
    private readonly int[] _firstFree;
    private readonly int[] _choices;

    public DaySchedule(DayCandidate[] candidates, int berths)
    {
        _candidates = candidates;
        _placements = new Placement[candidates.Length];
        _berthBlocked = [.. Enumerable.Range(0, berths).Select(_ => DelaySet.Empty(DayCandidate.Delays))];
        _firstFree = new int[berths];
        _choices = new int[berths];
        Array.Fill(_placements, Placement.Absent);
        Cost = candidates.Sum(candidate => candidate.CostOfLeavingOut);
    }

    public long Cost { get; private set; }

    /// <summary>A measure of the effort spent so far, independent of any clock.</summary>
    public long Work { get; private set; }

    public Placement this[int candidate] => _placements[candidate];

    public void CopyTo(Placement[] target) => _placements.CopyTo(target, 0);

    public void Restore(Placement[] source, long cost)
    {
        source.CopyTo(_placements, 0);
        Cost = cost;
    }

    public void Remove(int index)
    {
        var placement = _placements[index];
        if (placement.IsPlaced)
        {
            var candidate = _candidates[index];
            Cost += candidate.CostOfLeavingOut - candidate.CostOfDelay(placement.Delay);
            _placements[index] = Placement.Absent;
        }
    }

    /// <summary>
    /// Places a candidate at a berth with the earliest free delay, chosen at random among equals.
    /// Now and then it takes any berth with room, which leaves the better one to others.
    /// </summary>
    public void Place(int index, Random random, double detourChance)
    {
        var candidate = _candidates[index];
        if (candidate.Earliest < 0)
        {
            return;
        }

        Block(candidate);
        var berth = ChooseBerth(candidate, random, detourChance);
        if (berth != None)
        {
            var delay = _firstFree[berth];
            var arrival = candidate.ArrivalAfter(delay);
            var rules = RulesOf(candidate, delay);
            _placements[index] = new Placement(berth, delay, Passage.Of(arrival, candidate.Visit.Stay, rules.Transit), rules.Turnaround.Ticks);
            Cost += candidate.CostOfDelay(delay) - candidate.CostOfLeavingOut;
        }
    }

    private int ChooseBerth(DayCandidate candidate, Random random, double detourChance)
    {
        var earliest = int.MaxValue;
        for (var berth = 0; berth < _firstFree.Length; berth++)
        {
            _firstFree[berth] = DelaySet.FirstFree(candidate.Allowed[berth], _channelBlocked, _berthBlocked[berth]);
            if (_firstFree[berth] != None)
            {
                earliest = Math.Min(earliest, _firstFree[berth]);
            }
        }

        var anyBerth = detourChance > 0 && random.NextDouble() < detourChance;
        var count = 0;
        for (var berth = 0; berth < _firstFree.Length; berth++)
        {
            if (_firstFree[berth] != None && (anyBerth || _firstFree[berth] == earliest))
            {
                _choices[count++] = berth;
            }
        }

        // Without chance the first choice stands: the shortest berth, then the lowest code.
        return count == 0 ? None : _choices[detourChance > 0 ? random.Next(count) : 0];
    }

    private static HarbourRules RulesOf(DayCandidate candidate, int delay)
    {
        var span = 0;
        while (candidate.Spans[span].Last < delay)
        {
            span++;
        }

        return candidate.Spans[span].Rules;
    }

    private void Block(DayCandidate candidate)
    {
        Array.Clear(_channelBlocked);
        foreach (var blocked in _berthBlocked)
        {
            Array.Clear(blocked);
        }

        Work += 8;
        var horizonEnd = candidate.Requested + VisitPlanner.Horizon.Ticks + candidate.Stay;
        foreach (var other in _placements)
        {
            if (!other.IsPlaced)
            {
                continue;
            }

            foreach (var span in candidate.Spans)
            {
                var transit = span.Rules.Transit.Ticks;
                var turnaround = Math.Max(span.Rules.Turnaround.Ticks, other.Turnaround);
                var reach = transit + turnaround;
                if (other.Passage.Visit.End + reach > candidate.Requested && other.Passage.Visit.Start - reach < horizonEnd)
                {
                    BlockChannel(candidate, span, other.Passage);
                    var stay = other.Passage.Stay;
                    BlockBetween(_berthBlocked[other.Berth], candidate, span, stay.Start - candidate.Stay - turnaround, stay.End + turnaround);
                    Work++;
                }
            }
        }
    }

    /// <summary>Blocks the arrivals at which one of the candidate's two transits meets one of the other's.</summary>
    private void BlockChannel(DayCandidate candidate, RuleSpan span, Passage other)
    {
        var transit = span.Rules.Transit.Ticks;
        var stay = candidate.Stay;
        var (inbound, outbound) = (other.Inbound, other.Outbound);
        BlockBetween(_channelBlocked, candidate, span, inbound.Start, inbound.End + transit);
        BlockBetween(_channelBlocked, candidate, span, outbound.Start, outbound.End + transit);
        BlockBetween(_channelBlocked, candidate, span, inbound.Start - stay - transit, inbound.End - stay);
        BlockBetween(_channelBlocked, candidate, span, outbound.Start - stay - transit, outbound.End - stay);
    }

    /// <summary>Blocks the delays of one rule span whose arrival lies strictly between two moments.</summary>
    private static void BlockBetween(ulong[] blocked, DayCandidate candidate, RuleSpan span, long after, long before)
    {
        var step = VisitPlanner.Step.Ticks;
        var first = FloorDivide(after - candidate.Requested, step) + 1;
        var last = FloorDivide(before - candidate.Requested - 1, step);
        if (last >= span.First && first <= span.Last)
        {
            DelaySet.AddRange(blocked, (int)Math.Max(first, span.First), (int)Math.Min(last, span.Last));
        }
    }

    private static long FloorDivide(long value, long divisor) => (value / divisor) - (value % divisor < 0 ? 1 : 0);
}

internal readonly record struct Placement(int Berth, int Delay, Passage Passage, long Turnaround)
{
    public static readonly Placement Absent = new(-1, 0, default, 0);

    public bool IsPlaced => Berth >= 0;
}
