namespace SlackWater.Domain.Tests;

/// <summary>Tidal harbours with fixed stays, closures and a rule change, the same for the same seed.</summary>
internal static class RandomHarbour
{
    private static readonly DateTimeOffset Start = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);

    public static (HarbourState Harbour, IReadOnlyList<DayCall> Calls) Create(int seed, int callCount)
    {
        var random = new Random(seed);
        var harbour = new HarbourState(
            [new Berth("A", 120, 6.5m, true), new Berth("B", 90, 5.0m, false), new Berth("C", 180, 9.0m, true), new Berth("D", 140, 7.0m, false)],
            [.. Enumerable.Range(0, 24).Select(index => Tide(random, index))],
            [Rules(-60, 0.9m, 30, 45), Rules(30, 1.0m, 50, 60)],
            [new Closure(Start.AddHours(14), Start.AddHours(17), "Dredging"), new Closure(Start.AddHours(39), Start.AddHours(41), "Regatta")],
            []);
        for (var index = 0; index < 3; index++)
        {
            var visit = Visit(random);
            if (new VisitPlanner().Suggest(harbour, visit) is { } slot)
            {
                var stay = new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay);
                harbour = harbour with { PlannedStays = [.. harbour.PlannedStays, stay] };
            }
        }

        return (harbour, [.. Enumerable.Range(0, callCount).Select(_ => new DayCall(Visit(random), random.Next(1, 6)))]);
    }

    private static TidePoint Tide(Random random, int index) =>
        new(Start.AddHours(-8).AddMinutes(index * 373), (index % 2 == 0 ? 0.6m : 4.1m) + (random.Next(0, 5) / 10m));

    private static HarbourRules Rules(int validFromHour, decimal clearance, int turnaround, int transit) =>
        new(Start.AddHours(validFromHour), 5.5m, clearance, 0.3m, TimeSpan.FromMinutes(turnaround), TimeSpan.FromMinutes(transit));

    private static Visit Visit(Random random)
    {
        var id = new byte[16];
        random.NextBytes(id);
        return new Visit(
            new Guid(id),
            random.Next(45, 160),
            random.Next(30, 70) / 10m,
            random.Next(4) == 0,
            Start.AddMinutes(random.Next(0, 48 * 60)),
            TimeSpan.FromMinutes(random.Next(4, 25) * 30));
    }
}
