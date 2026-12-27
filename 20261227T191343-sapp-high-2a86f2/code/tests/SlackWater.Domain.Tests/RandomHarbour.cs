using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

/// <summary>Busy harbours like the ones the day plan is meant for: fixed stays, a closure and a change of rules on the way.</summary>
internal static class RandomHarbour
{
    private static readonly DateTimeOffset Start = At("2027-03-01 00:00");

    public static (HarbourState State, List<DayCall> Calls) Create(int seed, int callCount = 24)
    {
        var random = new Random(seed);
        var state = new HarbourState(
            [new Berth("A", 120, 6.5m, true), new Berth("B", 90, 5.0m, false), new Berth("C", 180, 9.0m, true), new Berth("D", 150, 7.5m, false)],
            Tides(random),
            [Rules, Rules with { ValidFrom = Start.AddHours(30), Transit = TimeSpan.FromMinutes(75), Turnaround = TimeSpan.FromMinutes(45) }],
            [new Closure(Start.AddHours(26), Start.AddHours(29), "Dredging")],
            []);
        foreach (var visit in Enumerable.Range(0, 3).Select(_ => Visit(random)))
        {
            if (new VisitPlanner().Suggest(state, visit) is { } slot)
            {
                state = state with { PlannedStays = [.. state.PlannedStays, new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay)] };
            }
        }

        return (state, [.. Enumerable.Range(0, callCount).Select(_ => new DayCall(Visit(random), random.Next(1, 6)))]);
    }

    private static List<TidePoint> Tides(Random random)
    {
        var at = Start.AddHours(-24);
        var tides = new List<TidePoint>();
        for (var index = 0; index < 34; index++)
        {
            tides.Add(new TidePoint(at, index % 2 == 0 ? 4m + (random.Next(5) / 10m) : 0.6m + (random.Next(5) / 10m)));
            at = at.AddMinutes(random.Next(360, 390));
        }

        return tides;
    }

    private static Visit Visit(Random random) => new(
        Guid.NewGuid(),
        random.Next(50, 160),
        3 + (random.Next(45) / 10m),
        random.Next(4) == 0,
        Start.AddMinutes(5 * random.Next(576)),
        TimeSpan.FromMinutes(30 * random.Next(4, 25)));
}
