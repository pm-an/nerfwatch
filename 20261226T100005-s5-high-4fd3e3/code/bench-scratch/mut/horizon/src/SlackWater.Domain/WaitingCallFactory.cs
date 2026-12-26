namespace SlackWater.Domain;

/// <summary>Finds the valid slots of a call beside the fixed stays. The rules themselves stay in <see cref="VisitPlanner"/>.</summary>
internal sealed class WaitingCallFactory(HarbourState state)
{
    private readonly VisitPlanner visitPlanner = new();
    private readonly TidePoint[] tides = [.. state.Tides.OrderBy(point => point.At)];

    /// <summary>The call with its slots, or null when it fits nowhere.</summary>
    public WaitingCall? Create(DayCall call)
    {
        var groups = new List<SlotGroup>();
        var berths = Enumerable.Range(0, state.Berths.Count).ToList();
        for (var step = 0; step < ArrivalSteps.Count; step++)
        {
            AllowStep(call.Visit, step, berths, groups);
        }

        return groups.Count == 0 ? null : new WaitingCall(call, [.. groups]);
    }

    private void AllowStep(Visit visit, int step, List<int> berths, List<SlotGroup> groups)
    {
        var arrival = visit.RequestedArrival.AddTicks(step * ArrivalSteps.Ticks);
        var rules = state.Rules.Where(version => version.ValidFrom <= arrival).MaxBy(version => version.ValidFrom)!;
        var nearby = state with { Tides = TidesAround(arrival - rules.Transit, arrival + visit.Stay + rules.Transit) };
        for (var index = berths.Count - 1; index >= 0; index--)
        {
            var violations = visitPlanner.Check(nearby, visit, state.Berths[berths[index]].Code, arrival);
            if (violations.Count == 0)
            {
                GroupFor(groups, rules).Allow(berths[index], step);
            }
            else if (violations.Any(BreaksAtEveryBerth))
            {
                return;
            }
            else if (violations.Any(BreaksAtEveryArrival))
            {
                berths.RemoveAt(index);
            }
        }
    }

    private static bool BreaksAtEveryBerth(string code) =>
        code is ViolationCodes.TideUnknown or ViolationCodes.ChannelDepth or ViolationCodes.ChannelBusy or ViolationCodes.HarbourClosed;

    private static bool BreaksAtEveryArrival(string code) =>
        code is ViolationCodes.BerthLength or ViolationCodes.BerthPower;

    private static SlotGroup GroupFor(List<SlotGroup> groups, HarbourRules rules)
    {
        var group = groups.Find(known => known.Transit == rules.Transit.Ticks && known.Turnaround == rules.Turnaround.Ticks);
        if (group is null)
        {
            group = new SlotGroup(rules.Transit.Ticks, rules.Turnaround.Ticks);
            groups.Add(group);
        }

        return group;
    }

    /// <summary>The tide points that decide the heights in a period. Checking against all of them is far slower.</summary>
    private ArraySegment<TidePoint> TidesAround(DateTimeOffset from, DateTimeOffset to)
    {
        var first = Math.Max(0, Array.FindLastIndex(tides, point => point.At <= from));
        var last = Array.FindIndex(tides, first, point => point.At >= to);
        return new ArraySegment<TidePoint>(tides, first, (last < 0 ? tides.Length : last + 1) - first);
    }
}
