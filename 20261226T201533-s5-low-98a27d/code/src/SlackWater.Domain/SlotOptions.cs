namespace SlackWater.Domain;

internal static class SlotOptions
{
    private static readonly TimeSpan Step = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Horizon = TimeSpan.FromHours(48);
    private static readonly string[] BerthNeverFits = [ViolationCodes.BerthLength, ViolationCodes.BerthPower];
    private static readonly string[] ArrivalNeverFits =
        [ViolationCodes.TideUnknown, ViolationCodes.ChannelDepth, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed];

    /// <summary>Every slot the call could take if no other call were added, cheapest first and then the shortest berth.</summary>
    public static IReadOnlyList<SlotOption> For(HarbourState state, DayCall call)
    {
        var planner = new VisitPlanner();
        var visit = call.Visit;
        var berths = state.Berths
            .Where(berth => !planner.Check(state, visit, berth.Code, visit.RequestedArrival).Intersect(BerthNeverFits).Any())
            .OrderBy(berth => berth.Length)
            .ThenBy(berth => berth.Code, StringComparer.Ordinal)
            .ToList();
        var options = new List<SlotOption>();
        for (var delay = TimeSpan.Zero; delay <= Horizon; delay += Step)
        {
            var arrival = visit.RequestedArrival + delay;
            var free = FreeBerths(planner, state, visit, berths, arrival);
            if (free.Count > 0)
            {
                var rules = state.Rules.Where(version => version.ValidFrom <= arrival).MaxBy(version => version.ValidFrom)!;
                options.AddRange(free.Select(berth =>
                    new SlotOption(new Slot(berth.Code, arrival), visit.Stay, rules, call.Priority * delay.TotalMinutes)));
            }
        }

        return options;
    }

    private static List<Berth> FreeBerths(VisitPlanner planner, HarbourState state, Visit visit, List<Berth> berths, DateTimeOffset arrival)
    {
        var free = new List<Berth>();
        foreach (var berth in berths)
        {
            var violations = planner.Check(state, visit, berth.Code, arrival);
            if (violations.Count == 0)
            {
                free.Add(berth);
            }
            else if (violations.Intersect(ArrivalNeverFits).Any())
            {
                break;
            }
        }

        return free;
    }
}
