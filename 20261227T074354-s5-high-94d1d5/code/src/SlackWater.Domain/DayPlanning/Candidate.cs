namespace SlackWater.Domain.DayPlanning;

/// <summary>The offsets of one call that share a version of the harbour rules.</summary>
internal readonly record struct RuleSpan(int First, int Last, long Transit, long Turnaround);

/// <summary>A berth that can take a call, with the offsets that are valid before any stay is planned.</summary>
internal sealed record BerthOption(int Berth, ulong[] Open);

/// <summary>A waiting call with everything about it that does not depend on other stays.</summary>
internal sealed record Candidate(Visit Visit, int Priority, BerthOption[] Options, RuleSpan[] Spans)
{
    public static Candidate[] From(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var tides = state.Tides.OrderBy(point => point.At).ToList();
        var longestTransit = state.Rules.Max(version => version.Transit);
        var planner = new VisitPlanner();
        var deepestFirst = Enumerable.Range(0, state.Berths.Count)
            .OrderByDescending(index => state.Berths[index].Depth)
            .ToArray();
        return [.. calls.Select(call => new Candidate(
            call.Visit,
            call.Priority,
            OpenBerths(planner, Alone(state, tides, call.Visit, longestTransit), call.Visit, deepestFirst),
            SpansOf(state.Rules, call.Visit.RequestedArrival)))];
    }

    public static HarbourRules RulesAt(IReadOnlyList<HarbourRules> rules, DateTimeOffset at) =>
        rules.Where(version => version.ValidFrom <= at).MaxBy(version => version.ValidFrom)
            ?? throw new InvalidOperationException($"No harbour rules are valid at {at:O}.");

    /// <summary>
    /// The state without planned stays, and with only the tide points this call can reach: the check reads
    /// through all of them every time, and it runs for every offset.
    /// </summary>
    private static HarbourState Alone(HarbourState state, List<TidePoint> tides, Visit visit, TimeSpan longestTransit)
    {
        var from = visit.RequestedArrival - longestTransit;
        var to = visit.RequestedArrival + ((Offsets.Count - 1) * Offsets.Step) + visit.Stay + longestTransit;
        var first = Math.Max(0, tides.FindLastIndex(point => point.At <= from));
        var last = tides.FindIndex(point => point.At >= to);
        var end = last < 0 ? tides.Count : last + 1;
        return state with { PlannedStays = [], Tides = tides.GetRange(first, end - first) };
    }

    private static BerthOption[] OpenBerths(VisitPlanner planner, HarbourState alone, Visit visit, int[] deepestFirst)
    {
        var options = deepestFirst.Select(berth => new BerthOption(berth, new ulong[Offsets.Words])).ToList();
        // Length and power do not depend on the arrival, so a berth that fails them is never open.
        options.RemoveAll(option => planner.Check(alone, visit, alone.Berths[option.Berth].Code, visit.RequestedArrival)
            .Any(code => code is ViolationCodes.BerthLength or ViolationCodes.BerthPower));
        for (var offset = 0; offset < Offsets.Count; offset++)
        {
            var arrival = visit.RequestedArrival + (offset * Offsets.Step);
            foreach (var option in options)
            {
                // Only depth differs between the remaining berths: if a deeper one fails, shallower ones do too.
                if (planner.Check(alone, visit, alone.Berths[option.Berth].Code, arrival).Count > 0)
                {
                    break;
                }

                Offsets.Add(option.Open, 0, offset, offset);
            }
        }

        return [.. options.Where(option => option.Open.Any(word => word != 0))];
    }

    private static RuleSpan[] SpansOf(IReadOnlyList<HarbourRules> rules, DateTimeOffset requested) =>
        [.. Enumerable.Range(0, Offsets.Count)
            .GroupBy(offset => RulesAt(rules, requested + (offset * Offsets.Step)))
            .Select(group => new RuleSpan(group.Min(), group.Max(), group.Key.Transit.Ticks, group.Key.Turnaround.Ticks))];
}
