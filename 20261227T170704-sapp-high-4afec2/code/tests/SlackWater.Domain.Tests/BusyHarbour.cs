namespace SlackWater.Domain.Tests;

/// <summary>Generates harbours as the day plan is judged on: many ships, some fixed stays, closures and a change of rules.</summary>
internal static class BusyHarbour
{
    private const int CallCount = 30;

    private static readonly DateTimeOffset Start = Harbour.At("2027-03-01 00:00");

    /// <param name="seed">Picks the harbour.</param>
    /// <param name="minuteGrid">Requested times and stays are multiples of this many minutes.</param>
    public static (HarbourState State, IReadOnlyList<DayCall> Calls) Create(int seed, int minuteGrid)
    {
        var random = new Random(seed);
        var empty = new HarbourState(
            [new("A", 120m, 6.5m, true), new("B", 90m, 5.0m, false), new("C", 180m, 9.0m, true), new("D", 140m, 7.5m, false)],
            [.. Enumerable.Range(0, 32).Select(half => new TidePoint(
                Start.AddHours(-12).AddMinutes(372 * half), half % 2 == 0 ? 0.8m : 4.2m))],
            [Harbour.Rules("2027-01-01 00:00"), Harbour.Rules("2027-03-02 06:00", turnaround: 45, transit: 50, channelDepth: 4.8m)],
            [new Closure(Start.AddHours(20), Start.AddHours(23), "Fog")],
            []);
        var planner = new VisitPlanner();
        var state = Enumerable.Range(0, 4).Aggregate(empty, (harbour, _) =>
        {
            var visit = NextVisit(random, minuteGrid);
            return planner.Suggest(harbour, visit) is { } slot
                ? harbour with { PlannedStays = [.. harbour.PlannedStays, new(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay)] }
                : harbour;
        });
        return (state, [.. Enumerable.Range(0, CallCount).Select(_ => new DayCall(NextVisit(random, minuteGrid), random.Next(1, 6)))]);
    }

    private static Visit NextVisit(Random random, int minuteGrid)
    {
        var id = new byte[16];
        random.NextBytes(id);
        return new Visit(
            new Guid(id),
            random.Next(40, 160),
            random.Next(30, 75) / 10m,
            random.Next(4) == 0,
            Start.AddMinutes(random.Next(48 * 60 / minuteGrid) * minuteGrid),
            TimeSpan.FromMinutes(random.Next(120 / minuteGrid, 720 / minuteGrid) * minuteGrid));
    }
}
