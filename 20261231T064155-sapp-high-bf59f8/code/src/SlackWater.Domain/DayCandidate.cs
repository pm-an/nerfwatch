namespace SlackWater.Domain;

/// <summary>One call of a day plan with everything about it that no other added stay can change.</summary>
internal sealed class DayCandidate
{
    public static readonly int Delays = (int)(VisitPlanner.Horizon / VisitPlanner.Step) + 1;

    private DayCandidate(DayCall call, RuleSpan[] spans, ulong[][] allowed, int earliest)
    {
        Visit = call.Visit;
        Priority = call.Priority;
        Requested = call.Visit.RequestedArrival.UtcTicks;
        Stay = call.Visit.Stay.Ticks;
        Spans = spans;
        Allowed = allowed;
        Earliest = earliest;
    }

    public Visit Visit { get; }

    public int Priority { get; }

    public long Requested { get; }

    public long Stay { get; }

    public RuleSpan[] Spans { get; }

    /// <summary>For each berth, the delays that are valid beside the fixed stays.</summary>
    public ulong[][] Allowed { get; }

    /// <summary>The smallest delay valid at any berth, or -1 when the call can never be placed.</summary>
    public int Earliest { get; }

    public long ArrivalAfter(int delay) => Requested + (delay * VisitPlanner.Step.Ticks);

    public long CostOfDelay(int delay) => Priority * (long)delay * (long)VisitPlanner.Step.TotalMinutes;

    public long CostOfLeavingOut => Priority * (long)DayPlanCost.LeftOutMinutes;

    public static DayCandidate Of(HarbourModel harbour, DayCall call)
    {
        var allowed = harbour.Berths.Select(_ => DelaySet.Empty(Delays)).ToArray();
        var spans = new List<RuleSpan>();
        var earliest = -1;
        for (var delay = 0; delay < Delays; delay++)
        {
            var arrival = call.Visit.RequestedArrival.UtcTicks + (delay * VisitPlanner.Step.Ticks);
            if (arrival > DateTimeOffset.MaxValue.UtcTicks)
            {
                break;
            }

            Extend(spans, harbour.Rules.InForceAt(arrival), delay);
            for (var berth = 0; berth < allowed.Length; berth++)
            {
                if (harbour.Violations(call.Visit, harbour.Berths[berth], arrival).Count == 0)
                {
                    DelaySet.Add(allowed[berth], delay);
                    earliest = earliest < 0 ? delay : earliest;
                }
            }
        }

        return new DayCandidate(call, [.. spans], allowed, earliest);
    }

    private static void Extend(List<RuleSpan> spans, HarbourRules rules, int delay)
    {
        if (spans.Count > 0 && ReferenceEquals(spans[^1].Rules, rules))
        {
            spans[^1] = spans[^1] with { Last = delay };
        }
        else
        {
            spans.Add(new RuleSpan(rules, delay, delay));
        }
    }
}

/// <summary>A run of delays during which one version of the rules is in force.</summary>
internal readonly record struct RuleSpan(HarbourRules Rules, int First, int Last);
