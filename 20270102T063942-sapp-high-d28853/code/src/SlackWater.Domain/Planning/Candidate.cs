namespace SlackWater.Domain;

internal readonly record struct Placement(int Berth, int Step)
{
    public static readonly Placement None = new(-1, 0);

    public bool IsPlaced => Berth >= 0;
}

/// <summary>Steps of one call during which the same harbour rules are in force.</summary>
internal readonly record struct Segment(int From, int To, long Transit, long Turnaround);

/// <summary>A call with everything about it that no other call of the day can change.</summary>
internal sealed class Candidate
{
    private Candidate(DayCall call, int index, ulong[] open, int[] berths, Segment[] segments)
    {
        Call = call;
        Index = index;
        Open = open;
        Berths = berths;
        Segments = segments;
        Requested = call.Visit.RequestedArrival.UtcTicks;
        Stay = call.Visit.Stay.Ticks;
        FirstOpenStep = FirstStep(open, berths);
    }

    public DayCall Call { get; }

    public int Index { get; }

    public long Requested { get; }

    public long Stay { get; }

    /// <summary>Per berth the steps that are valid beside the fixed stays.</summary>
    public ulong[] Open { get; }

    /// <summary>Berths with at least one open step.</summary>
    public int[] Berths { get; }

    public Segment[] Segments { get; }

    public int FirstOpenStep { get; }

    public static Candidate Create(Harbour harbour, DayCall call, int index)
    {
        var requested = call.Visit.RequestedArrival.UtcTicks;
        var count = ArrivalSteps.CountFrom(requested);
        var open = new ulong[harbour.Berths.Count * StepMask.Words];
        var berths = new List<int>();
        for (var berth = 0; berth < harbour.Berths.Count; berth++)
        {
            var any = false;
            for (var step = 0; step < count; step++)
            {
                var arrival = requested + (step * ArrivalSteps.Ticks);
                if (harbour.Violations(call.Visit, harbour.Berths[berth], arrival).Count == 0)
                {
                    StepMask.Add(open, berth * StepMask.Words, step, step);
                    any = true;
                }
            }

            if (any)
            {
                berths.Add(berth);
            }
        }

        return new Candidate(call, index, open, [.. berths], SegmentsOf(harbour, requested, count));
    }

    public long Arrival(int step) => Requested + (step * ArrivalSteps.Ticks);

    public Segment SegmentAt(int step)
    {
        var index = Segments.Length - 1;
        while (index > 0 && Segments[index].From > step)
        {
            index--;
        }

        return Segments[index];
    }

    public StayTimes TimesAt(int step)
    {
        var arrival = Arrival(step);
        return new StayTimes(arrival, arrival + Stay, SegmentAt(step).Transit);
    }

    public int NextOpen(int berth, int from) => StepMask.NextOpen(Open, berth, from);

    public long CostOf(Placement placement) =>
        (long)Call.Priority * (placement.IsPlaced ? placement.Step * ArrivalSteps.StepMinutes : DayPlanCost.LeftOutMinutes);

    public PlannedStay StayAt(Harbour harbour, Placement placement) => new(
        Call.Visit.CallId,
        harbour.Berths[placement.Berth].Code,
        ArrivalSteps.At(Requested, placement.Step),
        Call.Visit.Stay);

    private static Segment[] SegmentsOf(Harbour harbour, long requested, int count)
    {
        var last = requested + ((count - 1) * ArrivalSteps.Ticks);
        var versions = harbour.RulesBetween(requested, last).ToArray();
        var firsts = Array.ConvertAll(versions, rule =>
            (int)Math.Max(0, (rule.ValidFrom.UtcTicks - requested + ArrivalSteps.Ticks - 1) / ArrivalSteps.Ticks));
        firsts[0] = 0;
        return [.. versions.Select((rule, i) => new Segment(
            firsts[i],
            i + 1 < versions.Length ? firsts[i + 1] - 1 : count - 1,
            rule.Transit.Ticks,
            rule.Turnaround.Ticks))];
    }

    private static int FirstStep(ulong[] open, int[] berths)
    {
        var nothingBlocked = new ulong[open.Length + StepMask.Words];
        return berths.Length == 0 ? -1 : berths.Min(berth => StepMask.FirstFree(open, nothingBlocked, berth));
    }
}
