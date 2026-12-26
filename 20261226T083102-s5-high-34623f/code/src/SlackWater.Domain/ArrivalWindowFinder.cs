namespace SlackWater.Domain;

internal sealed class ArrivalWindowFinder(HarbourState state)
{
    private readonly VisitPlanner _visitPlanner = new();
    private readonly int[] _preferredBerths = [.. Enumerable.Range(0, state.Berths.Count)
        .OrderBy(berth => state.Berths[berth].Length)
        .ThenBy(berth => state.Berths[berth].Code, StringComparer.Ordinal)];

    public ArrivalWindow[] Find(Visit visit)
    {
        var suitable = SuitableBerths(visit);
        var windows = new List<ArrivalWindow>();
        for (var offset = TimeSpan.Zero; offset <= DayPlanLimits.LongestDelay; offset += TimeSpan.FromTicks(DayPlanLimits.StepTicks))
        {
            var arrival = visit.RequestedArrival + offset;
            int[] open = [.. OpenBerths(visit, suitable, arrival)];
            if (open.Length > 0)
            {
                var rules = RulesAt(arrival);
                Append(windows, new ArrivalWindow(arrival.UtcTicks, arrival.UtcTicks, rules.Transit.Ticks, rules.Turnaround.Ticks, open));
            }
        }

        return [.. windows];
    }

    private static void Append(List<ArrivalWindow> windows, ArrivalWindow next)
    {
        if (windows.Count > 0
            && windows[^1] is var previous
            && previous.Last + DayPlanLimits.StepTicks == next.First
            && previous.Transit == next.Transit
            && previous.Turnaround == next.Turnaround
            && previous.Berths.SequenceEqual(next.Berths))
        {
            windows[^1] = previous with { Last = next.Last };
        }
        else
        {
            windows.Add(next);
        }
    }

    private int[] SuitableBerths(Visit visit) =>
        [.. _preferredBerths.Where(berth => !Check(visit, berth, visit.RequestedArrival)
            .Any(code => code is ViolationCodes.BerthLength or ViolationCodes.BerthPower))];

    private IEnumerable<int> OpenBerths(Visit visit, int[] suitable, DateTimeOffset arrival)
    {
        foreach (var berth in suitable)
        {
            var violations = Check(visit, berth, arrival);
            if (violations.Count == 0)
            {
                yield return berth;
            }
            else if (violations.Any(code => code is not (ViolationCodes.BerthDepth or ViolationCodes.BerthOccupied)))
            {
                yield break;
            }
        }
    }

    private IReadOnlyList<string> Check(Visit visit, int berth, DateTimeOffset arrival) =>
        _visitPlanner.Check(state, visit, state.Berths[berth].Code, arrival);

    private HarbourRules RulesAt(DateTimeOffset arrival) =>
        state.Rules.Where(rules => rules.ValidFrom <= arrival).MaxBy(rules => rules.ValidFrom)!;
}
