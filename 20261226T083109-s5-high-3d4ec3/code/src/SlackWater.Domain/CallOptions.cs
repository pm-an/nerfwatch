namespace SlackWater.Domain;

/// <summary>A run of offsets that share one version of the harbour rules. Times are ticks.</summary>
internal readonly record struct RuleSpan(int First, int Last, long Transit, long Turnaround);

/// <summary>Everything about one call that does not depend on the other added stays.</summary>
/// <param name="Open">Per berth, the offsets that are valid beside the fixed stays and closures.</param>
internal sealed record CallOptions(DayCall Call, IReadOnlyList<OffsetMask> Open, RuleSpan[] Spans)
{
    private static readonly string[] SameAtEveryBerth =
    [
        ViolationCodes.TideUnknown,
        ViolationCodes.ChannelDepth,
        ViolationCodes.ChannelBusy,
        ViolationCodes.HarbourClosed,
    ];

    public long Requested { get; } = Call.Visit.RequestedArrival.UtcTicks;

    public long Stay { get; } = Call.Visit.Stay.Ticks;

    public bool CanBePlaced => Open.Any(mask => !mask.IsEmpty);

    public long ArrivalTicks(int offset) => Requested + (offset * OffsetMask.Step.Ticks);

    public RuleSpan SpanAt(int offset)
    {
        var index = 0;
        while (Spans[index].Last < offset)
        {
            index++;
        }

        return Spans[index];
    }

    public static CallOptions Create(IVisitPlanner planner, HarbourState state, IReadOnlyList<Berth> berths, DayCall call) =>
        new(call, OpenOffsets(planner, state, berths, call.Visit), RuleSpans(state, call.Visit.RequestedArrival));

    private static OffsetMask[] OpenOffsets(IVisitPlanner planner, HarbourState state, IReadOnlyList<Berth> berths, Visit visit)
    {
        var open = berths.Select(_ => new OffsetMask()).ToArray();
        var fitting = Enumerable.Range(0, berths.Count)
            .Where(berth => Fits(planner.Check(state, visit, berths[berth].Code, visit.RequestedArrival)))
            .ToList();
        for (var offset = 0; offset < OffsetMask.Count; offset++)
        {
            var arrival = visit.RequestedArrival + (offset * OffsetMask.Step);
            foreach (var berth in fitting)
            {
                var violations = planner.Check(state, visit, berths[berth].Code, arrival);
                if (violations.Count == 0)
                {
                    open[berth].Add(offset);
                }
                else if (violations.Any(SameAtEveryBerth.Contains))
                {
                    break;
                }
            }
        }

        return open;
    }

    private static bool Fits(IReadOnlyList<string> violations) =>
        !violations.Contains(ViolationCodes.BerthLength) && !violations.Contains(ViolationCodes.BerthPower);

    private static RuleSpan[] RuleSpans(HarbourState state, DateTimeOffset requested)
    {
        var versions = state.Rules.OrderBy(rules => rules.ValidFrom).ToList();
        var spans = new List<RuleSpan>();
        var first = 0;
        for (var offset = 1; offset <= OffsetMask.Count; offset++)
        {
            var rules = InForce(versions, requested + (first * OffsetMask.Step));
            if (offset == OffsetMask.Count || InForce(versions, requested + (offset * OffsetMask.Step)) != rules)
            {
                spans.Add(new RuleSpan(first, offset - 1, rules.Transit.Ticks, rules.Turnaround.Ticks));
                first = offset;
            }
        }

        return [.. spans];
    }

    private static HarbourRules InForce(List<HarbourRules> versions, DateTimeOffset at) =>
        versions.FindLast(rules => rules.ValidFrom <= at)
            ?? throw new InvalidOperationException($"No harbour rules are valid at {at:O}.");
}
