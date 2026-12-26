namespace SlackWater.Domain.Tests;

internal static class Harbour
{
    public static readonly DateTimeOffset Start = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);

    public static readonly HarbourRules Rules = new(
        Start.AddMonths(-2), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    /// <summary>One berth and water that is always deep enough, so that only traffic decides.</summary>
    public static readonly HarbourState Still = new(
        [new Berth("A", 120, 6.5m, true)],
        [new TidePoint(Start.AddDays(-1), 4), new TidePoint(Start.AddDays(10), 4)],
        [Rules],
        [],
        []);

    public static DayCall Call(int priority, double requestedHour, double stayHours, decimal draught = 5, decimal length = 80) =>
        new(new Visit(Guid.NewGuid(), length, draught, false, Start.AddHours(requestedHour), TimeSpan.FromHours(stayHours)), priority);

    /// <summary>Tides, four berths, fixed stays, a closure, new rules half way and more ships than fit.</summary>
    public static HarbourState Crowded()
    {
        var tides = Enumerable.Range(-2, 24)
            .Select(index => new TidePoint(Start.AddMinutes(index * 373), index % 2 == 0 ? 0.7m : 4.3m));
        var laterRules = new HarbourRules(
            Start.AddHours(30), 4.9m, 1.1m, 0.4m, TimeSpan.FromMinutes(60), TimeSpan.FromMinutes(45));
        var harbour = new HarbourState(
            [new("A", 120, 6.5m, true), new("B", 90, 5.0m, false), new("C", 180, 9.0m, true), new("D", 140, 7.5m, false)],
            [.. tides],
            [laterRules, Rules],
            [new Closure(Start.AddHours(19), Start.AddHours(21), "Dredging")],
            []);
        return new[] { Call(1, 3, 6), Call(1, 26, 9) }.Aggregate(harbour, AddAtSuggestedSlot);
    }

    public static IReadOnlyList<DayCall> CrowdedCalls() =>
        [.. Enumerable.Range(0, 30).Select(index => new DayCall(
            new Visit(
                Guid.NewGuid(),
                60 + (index * 37 % 90),
                4.0m + (index * 7 % 25 / 10m),
                index % 5 == 0,
                Start.AddMinutes(index * 1117 % 2880),
                TimeSpan.FromMinutes(120 + (index * 85 % 600))),
            1 + (index * 3 % 5)))];

    public static HarbourState AddAtSuggestedSlot(HarbourState state, DayCall call) =>
        new VisitPlanner().Suggest(state, call.Visit) is { } slot
            ? state with { PlannedStays = [.. state.PlannedStays, new PlannedStay(call.Visit.CallId, slot.BerthCode, slot.Arrival, call.Visit.Stay)] }
            : state;

    public static double Cost(IEnumerable<PlannedStay> stays, IReadOnlyList<DayCall> calls)
    {
        var arrivals = stays.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => call.Priority * (arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? (arrival - call.Visit.RequestedArrival).TotalMinutes
            : 4320));
    }
}
