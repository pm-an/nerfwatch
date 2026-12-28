using static SlackWater.Domain.Tests.Seed;

namespace SlackWater.Domain.Tests;

/// <summary>Harbours like those the day plan is judged on.</summary>
internal static class RandomHarbour
{
    public static (HarbourState State, IReadOnlyList<DayCall> Calls) Create(int seed)
    {
        var random = new Random(seed);
        var start = March(1, 0);
        var berths = Enumerable.Range(0, random.Next(3, 7))
            .Select(index => new Berth(((char)('A' + index)).ToString(), random.Next(90, 200), random.Next(50, 95) / 10m, index % 2 == 0))
            .ToArray();
        var tides = Enumerable.Range(-2, 30)
            .Select(index => new TidePoint(
                start.AddMinutes(index * 372 + random.Next(-10, 10)),
                index % 2 == 0 ? random.Next(5, 11) / 10m : random.Next(39, 46) / 10m))
            .ToArray();
        var rules = new List<HarbourRules> { Seed.Rules };
        if (random.Next(3) == 0)
        {
            rules.Add(Seed.Rules with { ValidFrom = start.AddHours(random.Next(12, 60)), Transit = TimeSpan.FromMinutes(45), Turnaround = TimeSpan.FromMinutes(60) });
        }

        var closures = Enumerable.Range(0, random.Next(0, 3))
            .Select(_ => start.AddMinutes(random.Next(0, 72 * 60)))
            .Select(from => new Closure(from, from.AddHours(random.Next(1, 5)), "Weather"))
            .ToArray();
        var state = new HarbourState(berths, tides, rules, closures, []);

        var planner = new VisitPlanner();
        for (var fixedStay = 0; fixedStay < 4; fixedStay++)
        {
            var visit = CreateVisit(random, start);
            if (planner.Suggest(state, visit) is { } slot)
            {
                state = state with { PlannedStays = [.. state.PlannedStays, new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay)] };
            }
        }

        var calls = Enumerable.Range(0, random.Next(18, 41))
            .Select(_ => new DayCall(CreateVisit(random, start), random.Next(1, 6)))
            .ToArray();
        return (state, calls);
    }

    /// <summary>One by one in order of request, each at its suggested slot: the plan to beat.</summary>
    public static IReadOnlyList<PlannedStay> OneByOne(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var planner = new VisitPlanner();
        var added = new List<PlannedStay>();
        foreach (var call in calls.OrderBy(call => call.Visit.RequestedArrival))
        {
            var current = state with { PlannedStays = [.. state.PlannedStays, .. added] };
            if (planner.Suggest(current, call.Visit) is { } slot)
            {
                added.Add(new PlannedStay(call.Visit.CallId, slot.BerthCode, slot.Arrival, call.Visit.Stay));
            }
        }

        return added;
    }

    private static Visit CreateVisit(Random random, DateTimeOffset start) => new(
        Guid.NewGuid(),
        random.Next(50, 150),
        random.Next(35, 75) / 10m,
        random.Next(4) == 0,
        start.AddMinutes(random.Next(0, 48 * 12) * 5),
        TimeSpan.FromMinutes(random.Next(24, 145) * 5));
}
