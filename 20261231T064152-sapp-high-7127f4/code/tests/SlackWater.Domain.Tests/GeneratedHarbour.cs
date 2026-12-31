namespace SlackWater.Domain.Tests;

/// <summary>Busy harbours of the kind that day-plan.md describes, the same for the same number.</summary>
internal static class GeneratedHarbour
{
    private static readonly DateTimeOffset Start = TestHarbour.At("2027-03-01 00:00");

    public static (HarbourState State, IReadOnlyList<DayCall> Calls) Create(int number, int callCount)
    {
        var random = new Random(number);
        var empty = new HarbourState(Berths(random), Tides(random), Rules(random), Closures(random), []);
        var fixedStays = new List<PlannedStay>();
        for (var index = 0; index < 4; index++)
        {
            var state = empty with { PlannedStays = [.. fixedStays] };
            var visit = Ship(random);
            if (new VisitPlanner().Suggest(state, visit) is { } slot)
            {
                fixedStays.Add(new(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        var calls = Enumerable.Range(0, callCount).Select(_ => new DayCall(Ship(random), random.Next(1, 6))).ToArray();
        return (empty with { PlannedStays = fixedStays }, calls);
    }

    private static Berth[] Berths(Random random) =>
        [new("A", 200, 9.5m, true), .. "BCDE".Select(code => new Berth($"{code}", random.Next(8, 20) * 10, random.Next(10, 20) / 2m, random.Next(2) == 0))];

    private static TidePoint[] Tides(Random random) =>
        [.. Enumerable.Range(-4, 34).Select(index => new TidePoint(
            Start.AddMinutes((index * 372) + random.Next(-10, 10)),
            (index % 2 == 0 ? 0.6m : 4.0m) + (random.Next(-4, 4) / 10m)))];

    private static HarbourRules[] Rules(Random random) =>
        [
            TestHarbour.Rules,
            TestHarbour.Rules with
            {
                ValidFrom = Start.AddHours(random.Next(20, 60)),
                UnderKeelClearance = 1.2m,
                Transit = TimeSpan.FromMinutes(45),
                Turnaround = TimeSpan.FromMinutes(50),
            },
        ];

    private static Closure[] Closures(Random random)
    {
        var from = Start.AddHours(random.Next(10, 60));
        return [new(from, from.AddHours(3), "Dredging")];
    }

    // Minutes that are no multiple of five put the ships on different grids.
    private static Visit Ship(Random random) => new(
        new Guid(random.Next(), 0, 0, 0, 0, 0, 0, 0, 0, 0, 0),
        random.Next(50, 150),
        random.Next(25, 75) / 10m,
        random.Next(4) == 0,
        Start.AddMinutes(random.Next(0, 2880)),
        TimeSpan.FromMinutes(random.Next(120, 721)));
}
