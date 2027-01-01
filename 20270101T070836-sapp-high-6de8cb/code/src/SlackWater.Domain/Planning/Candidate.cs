namespace SlackWater.Domain.Planning;

/// <summary>Consecutive arrival steps that fall under the same rules.</summary>
internal readonly record struct Segment(int First, int Last, long Transit, long Turnaround);

/// <summary>A call with everything about it that no other added stay can change.</summary>
internal sealed class Candidate
{
    private static readonly long StepTicks = VisitPlanner.Step.Ticks;

    private Candidate(DayCall call, Segment[] segments, StepSet?[] open)
    {
        Call = call;
        Segments = segments;
        Open = open;
        Requested = call.Visit.RequestedArrival.UtcTicks;
        Stay = call.Visit.Stay.Ticks;
        LongestTransit = segments.Max(segment => segment.Transit);
        EarliestStep = open.Min(steps => steps?.First(0) ?? StepSet.Count);
    }

    public DayCall Call { get; }

    public Segment[] Segments { get; }

    /// <summary>For each berth the steps that the fixed harbour allows, or null when there are none.</summary>
    public StepSet?[] Open { get; }

    public long Requested { get; }

    public long Stay { get; }

    public long LongestTransit { get; }

    public int EarliestStep { get; }

    public bool CanBePlaced => EarliestStep < StepSet.Count;

    public long Arrival(int step) => Requested + (step * StepTicks);

    public Segment SegmentAt(int step)
    {
        var index = 0;
        while (Segments[index].Last < step)
        {
            index++;
        }

        return Segments[index];
    }

    public static Candidate Create(DayCall call, Harbour harbour, IReadOnlyList<Berth> berths, IReadOnlyList<HarbourRules> rules)
    {
        var open = new StepSet?[berths.Count];
        var fitting = Enumerable.Range(0, berths.Count)
            .Where(berth => Harbour.CheckFit(call.Visit, berths[berth]) == Violations.None)
            .ToArray();
        var segments = new List<Segment>();
        for (var step = 0; step < StepSet.Count; step++)
        {
            var arrival = call.Visit.RequestedArrival + (step * VisitPlanner.Step);
            var inForce = RuleBook.InForce(rules, arrival);
            Extend(segments, step, inForce);
            var times = VisitTimes.Of(arrival, call.Visit.Stay, inForce.Transit);
            if (fitting.Length == 0 || harbour.CheckPassage(call.Visit, times, inForce) != Violations.None)
            {
                continue;
            }

            foreach (var berth in fitting)
            {
                if (harbour.CheckBerth(call.Visit, berths[berth], times, inForce) == Violations.None)
                {
                    (open[berth] ??= new StepSet()).Add(step);
                }
            }
        }

        return new Candidate(call, [.. segments], open);
    }

    private static void Extend(List<Segment> segments, int step, HarbourRules inForce)
    {
        var next = new Segment(step, step, inForce.Transit.Ticks, inForce.Turnaround.Ticks);
        if (segments.Count > 0 && segments[^1].Transit == next.Transit && segments[^1].Turnaround == next.Turnaround)
        {
            segments[^1] = segments[^1] with { Last = step };
        }
        else
        {
            segments.Add(next);
        }
    }
}
