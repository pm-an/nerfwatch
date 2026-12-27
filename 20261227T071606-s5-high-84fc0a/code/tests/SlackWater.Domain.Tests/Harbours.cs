namespace SlackWater.Domain.Tests;

internal static class Harbours
{
    public const int MinutesPerStep = 5;
    public const int LeftOutMinutes = 4_320;
    public static readonly DateTimeOffset Start = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly HarbourRules SeedRules = new(
        Start.AddMonths(-2), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static HarbourState Seed { get; } = new(
        [new("A", 120, 6.5m, true), new("B", 90, 5.0m, false), new("C", 180, 9.0m, true)],
        [
            Tide(1, 0, 20, 0.6m), Tide(1, 6, 30, 4.4m), Tide(1, 12, 45, 0.8m), Tide(1, 18, 55, 4.2m),
            Tide(2, 1, 5, 0.7m), Tide(2, 7, 15, 4.3m), Tide(2, 13, 30, 0.9m), Tide(2, 19, 40, 4.1m),
            Tide(3, 1, 50, 0.8m), Tide(3, 8, 0, 4.2m), Tide(3, 14, 15, 1.0m), Tide(3, 20, 25, 4.0m),
            Tide(4, 2, 35, 0.9m),
        ],
        [SeedRules],
        [],
        []);

    /// <summary>One berth and a tide that never changes, so only the traffic decides.</summary>
    public static HarbourState Still { get; } = new(
        [new("A", 120, 6.5m, true)],
        [new(Start.AddDays(-1), 4.0m), new(Start.AddDays(9), 4.0m)],
        [SeedRules],
        [],
        []);

    public static DayCall Call(DateTimeOffset requested, double stayHours, int priority = 1, decimal draught = 3.0m) =>
        new(new Visit(Guid.NewGuid(), 80, draught, false, requested, TimeSpan.FromHours(stayHours)), priority);

    /// <summary>A harbour of the size the planner has to handle, with every rule in play.</summary>
    public static (HarbourState State, IReadOnlyList<DayCall> Calls) Busy(int seed, int berthCount, int callCount)
    {
        var random = new Random(seed);
        var berths = Enumerable.Range(0, berthCount)
            .Select(index => new Berth($"B{index}", 200 - (index * 20), 9.0m - (index * 0.7m), index % 2 == 0))
            .ToList();
        var tides = Enumerable.Range(0, 28)
            .Select(index => new TidePoint(Start.AddHours(-6).AddMinutes(index * 375), index % 2 == 0 ? 0.7m : 4.3m))
            .ToList();
        var laterRules = new HarbourRules(
            Start.AddHours(30), 4.8m, 1.2m, 0.4m, TimeSpan.FromMinutes(50), TimeSpan.FromMinutes(40));
        var closure = new Closure(Start.AddHours(20), Start.AddHours(23), "Dredging");
        var empty = new HarbourState(berths, tides, [SeedRules, laterRules], [closure], []);
        var fixedStays = PlaceInRequestOrder(empty, RandomCalls(random, 3));
        return (empty with { PlannedStays = fixedStays }, RandomCalls(random, callCount));
    }

    /// <summary>What a planner without a day plan does: every call at its suggested slot, first come first served.</summary>
    public static IReadOnlyList<PlannedStay> PlaceInRequestOrder(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var planner = new VisitPlanner();
        var added = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            if (planner.Suggest(With(state, added), visit) is { } slot)
            {
                added.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return added;
    }

    public static HarbourState With(HarbourState state, IReadOnlyList<PlannedStay> added) =>
        state with { PlannedStays = [.. state.PlannedStays, .. added] };

    public static double Cost(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan) => calls.Sum(call =>
    {
        var stay = plan.SingleOrDefault(stay => stay.CallId == call.Visit.CallId);
        return call.Priority * (stay is null ? LeftOutMinutes : (stay.Arrival - call.Visit.RequestedArrival).TotalMinutes);
    });

    private static List<DayCall> RandomCalls(Random random, int count) =>
        [.. Enumerable.Range(0, count).Select(index => new DayCall(
            new Visit(
                Guid.NewGuid(),
                random.Next(50, 130),
                random.Next(30, 75) / 10m,
                random.Next(4) == 0,
                Start.AddMinutes(random.Next(0, 2_880)).AddSeconds(index % 4 == 0 ? random.Next(60) : 0),
                TimeSpan.FromMinutes(random.Next(120, 721))),
            random.Next(1, 6)))];

    private static TidePoint Tide(int day, int hour, int minute, decimal height) =>
        new(new DateTimeOffset(2027, 3, day, hour, minute, 0, TimeSpan.Zero), height);
}
