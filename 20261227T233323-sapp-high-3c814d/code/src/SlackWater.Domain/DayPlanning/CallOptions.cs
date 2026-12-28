namespace SlackWater.Domain.DayPlanning;

/// <summary>A run of arrival steps that fall under the same transit and turnaround times.</summary>
internal readonly record struct Segment(int First, int Last, long Transit, long Turnaround);

/// <summary>What one call can do around the fixed stays, worked out once before the search.</summary>
internal sealed class CallOptions
{
    private CallOptions(DayCall call, Segment[] segments, ulong[][] allowed)
    {
        Visit = call.Visit;
        Requested = call.Visit.RequestedArrival.UtcTicks;
        Stay = call.Visit.Stay.Ticks;
        Priority = call.Priority;
        Segments = segments;
        Allowed = allowed;
        LongestTransit = segments.Max(segment => segment.Transit);
        LongestTurnaround = segments.Max(segment => segment.Turnaround);
        Berths = [.. Enumerable.Range(0, allowed.Length).Where(berth => allowed[berth].Any(word => word != 0))];
    }

    public Visit Visit { get; }

    public long Requested { get; }

    public long Stay { get; }

    public int Priority { get; }

    public Segment[] Segments { get; }

    /// <summary>Per berth, the steps that break no rule against the fixed stays.</summary>
    public ulong[][] Allowed { get; }

    /// <summary>The berths that allow at least one step.</summary>
    public int[] Berths { get; }

    public long LongestTransit { get; }

    public long LongestTurnaround { get; }

    public static CallOptions For(HarbourModel harbour, DayCall call)
    {
        var visit = call.Visit;
        var allowed = harbour.Berths.Select(_ => new ulong[SlotSet.Words]).ToArray();
        var segments = new List<Segment>();
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            var arrival = ArrivalSteps.Ticks(visit.RequestedArrival, step);
            Extend(segments, step, harbour.Rules.Times(arrival, visit.Stay));
            if (arrival > DateTimeOffset.MaxValue.UtcTicks)
            {
                continue;
            }

            for (var berth = 0; berth < allowed.Length; berth++)
            {
                if (!harbour.Violations(visit, harbour.Berths[berth], arrival).Any())
                {
                    SlotSet.Add(allowed[berth], step);
                }
            }
        }

        return new CallOptions(call, [.. segments], allowed);
    }

    private static void Extend(List<Segment> segments, int step, VisitTimes times)
    {
        if (segments.Count > 0 && segments[^1].Transit == times.Transit && segments[^1].Turnaround == times.Turnaround)
        {
            segments[^1] = segments[^1] with { Last = step };
            return;
        }

        segments.Add(new Segment(step, step, times.Transit, times.Turnaround));
    }
}
