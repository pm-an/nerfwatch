namespace SlackWater.Domain;

/// <summary>Finds the options of a call against the tide, the closures and the fixed stays.</summary>
internal sealed class CallOptionsFinder(HarbourState state)
{
    private static readonly string[] BerthNeverFits = [ViolationCodes.BerthLength, ViolationCodes.BerthPower];

    private static readonly string[] NoBerthFits =
        [ViolationCodes.TideUnknown, ViolationCodes.ChannelDepth, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed];

    private readonly VisitPlanner _planner = new();

    private readonly int[] _berthsByLength = [.. Enumerable.Range(0, state.Berths.Count)
        .OrderBy(berth => state.Berths[berth].Length)
        .ThenBy(berth => state.Berths[berth].Code, StringComparer.Ordinal)];

    public CallOptions Find(DayCall call)
    {
        var requested = call.Visit.RequestedArrival;
        var lastStep = (int)(DayPlanTerms.Horizon / DayPlanTerms.Step);
        var berths = _berthsByLength
            .Where(berth => !Violations(call, berth, requested).Intersect(BerthNeverFits).Any())
            .ToArray();
        var options = Enumerable.Range(0, lastStep + 1)
            .Select(step => requested + (step * DayPlanTerms.Step))
            .Select(arrival => new ArrivalOption(arrival, RulesAt(arrival), FreeBerths(call, berths, arrival)))
            .Where(option => option.Berths.Length > 0)
            .ToList();
        return new CallOptions(call, options, lastStep);
    }

    private int[] FreeBerths(DayCall call, int[] berths, DateTimeOffset arrival)
    {
        var free = new List<int>(berths.Length);
        foreach (var berth in berths)
        {
            var violations = Violations(call, berth, arrival);
            if (violations.Count == 0)
            {
                free.Add(berth);
            }
            else if (violations.Intersect(NoBerthFits).Any())
            {
                return [];
            }
        }

        return [.. free];
    }

    private IReadOnlyList<string> Violations(DayCall call, int berth, DateTimeOffset arrival) =>
        _planner.Check(state, call.Visit, state.Berths[berth].Code, arrival);

    private HarbourRules RulesAt(DateTimeOffset arrival) =>
        state.Rules.Where(rules => rules.ValidFrom <= arrival).MaxBy(rules => rules.ValidFrom)
            ?? throw new InvalidOperationException($"No harbour rules are valid at {arrival:O}.");
}
