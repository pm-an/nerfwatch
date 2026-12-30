namespace SlackWater.Domain.Planning;

/// <summary>Steps that share one version of the rules, and so one transit and turnaround time.</summary>
internal readonly record struct RuleSpan(int First, int Last, long Transit, long Turnaround);

/// <summary>A call with every place it could take when only the fixed stays and closures are there.</summary>
internal sealed class Candidate
{
    private readonly ulong[] _free;

    public Candidate(Harbour harbour, DayCall call)
    {
        Call = call;
        Requested = call.Visit.RequestedArrival.UtcTicks;
        Stay = call.Visit.Stay.Ticks;
        _free = new ulong[harbour.Berths.Count * StepSet.Words];
        Spans = SpansOf(harbour, Requested);
        EarliestStep = FindFreeSteps(harbour, call.Visit);
    }

    public DayCall Call { get; }

    public long Requested { get; }

    public long Stay { get; }

    public RuleSpan[] Spans { get; }

    /// <summary>The first step any berth allows, or -1 when the call can never be placed.</summary>
    public int EarliestStep { get; }

    public ReadOnlySpan<ulong> FreeAt(int berth) => _free.AsSpan(berth * StepSet.Words, StepSet.Words);

    public int SpanAt(int step)
    {
        var index = 0;
        while (Spans[index].Last < step)
        {
            index++;
        }

        return index;
    }

    private static RuleSpan[] SpansOf(Harbour harbour, long requested)
    {
        var spans = new List<RuleSpan>();
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            var rules = HarbourCalendar.RulesAt(harbour.Rules, requested + (step * ArrivalSteps.Length));
            var span = new RuleSpan(step, step, rules.Transit.Ticks, rules.Turnaround.Ticks);
            if (spans.Count > 0 && spans[^1].Transit == span.Transit && spans[^1].Turnaround == span.Turnaround)
            {
                spans[^1] = spans[^1] with { Last = step };
            }
            else
            {
                spans.Add(span);
            }
        }

        return [.. spans];
    }

    private int FindFreeSteps(Harbour harbour, Visit visit)
    {
        var earliest = -1;
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            var check = harbour.At(visit, ArrivalSteps.Arrival(visit, step));
            if (check.Violations != Violations.None)
            {
                continue;
            }

            for (var berth = 0; berth < harbour.Berths.Count; berth++)
            {
                if (harbour.AtBerth(check, visit, harbour.Berths[berth]) == Violations.None)
                {
                    StepSet.Add(_free.AsSpan(berth * StepSet.Words, StepSet.Words), step, step);
                    earliest = earliest < 0 ? step : earliest;
                }
            }
        }

        return earliest;
    }
}
