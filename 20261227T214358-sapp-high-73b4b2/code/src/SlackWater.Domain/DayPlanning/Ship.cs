namespace SlackWater.Domain.DayPlanning;

/// <summary>A run of arrival steps that fall under one version of the rules.</summary>
internal readonly record struct RuleSpan(int First, int Last, long Transit, long Turnaround);

/// <summary>A call with everything about it that no other added stay can change.</summary>
internal sealed class Ship
{
    private Ship(DayCall call, ulong[] allowed, RuleSpan[] spans, int earliest)
    {
        Call = call;
        Allowed = allowed;
        Spans = spans;
        Earliest = earliest;
        Requested = call.Visit.RequestedArrival.UtcTicks;
        Stay = call.Visit.Stay.Ticks;
    }

    public DayCall Call { get; }

    /// <summary>One step set per berth, holding the arrivals that the fixed harbour permits.</summary>
    public ulong[] Allowed { get; }

    public RuleSpan[] Spans { get; }

    /// <summary>The first step that any berth permits, or -1 when the ship cannot be planned.</summary>
    public int Earliest { get; }

    public long Requested { get; }

    public long Stay { get; }

    public static Ship Of(Harbour harbour, DayCall call)
    {
        var visit = call.Visit;
        var allowed = new ulong[harbour.Berths.Count * StepSet.Words];
        var fitting = Enumerable.Range(0, harbour.Berths.Count).Where(index => Harbour.Fits(harbour.Berths[index], visit)).ToArray();
        var earliest = -1;
        for (var step = 0; step < ArrivalGrid.Count && fitting.Length > 0; step++)
        {
            var arrival = ArrivalGrid.At(visit.RequestedArrival, step);
            var rules = harbour.Rules.At(arrival);
            var times = VisitTimes.Of(arrival, visit.Stay, rules.Transit);
            if (!harbour.CanPass(visit, times, rules))
            {
                continue;
            }

            foreach (var berth in fitting)
            {
                if (harbour.CanStay(harbour.Berths[berth], visit, times, rules))
                {
                    StepSet.Add(allowed, berth * StepSet.Words, step);
                    earliest = earliest < 0 ? step : earliest;
                }
            }
        }

        return new Ship(call, allowed, SpansOf(harbour.Rules, visit.RequestedArrival), earliest);
    }

    private static RuleSpan[] SpansOf(RuleBook book, DateTimeOffset requested)
    {
        var spans = new List<RuleSpan>();
        var first = 0;
        for (var step = 1; step <= ArrivalGrid.Count; step++)
        {
            var rules = book.At(ArrivalGrid.At(requested, first));
            if (step == ArrivalGrid.Count || book.At(ArrivalGrid.At(requested, step)) != rules)
            {
                spans.Add(new RuleSpan(first, step - 1, rules.Transit.Ticks, rules.Turnaround.Ticks));
                first = step;
            }
        }

        return [.. spans];
    }
}
