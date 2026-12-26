namespace SlackWater.Domain.Tests;

internal static class TestHarbour
{
    public static readonly DateTimeOffset Start = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);

    public static readonly HarbourRules Rules = new(
        new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static DateTimeOffset At(int hour, int minute = 0) => Start + new TimeSpan(hour, minute, 0);

    /// <summary>Water that never falls, so only berths, the channel and closures can stand in the way.</summary>
    public static HarbourState Deep(params string[] berthCodes) => new(
        [.. berthCodes.Select(code => new Berth(code, 120m, 9.0m, true))],
        [.. Enumerable.Range(-4, 44).Select(index => new TidePoint(At(6 * index), 4.0m))],
        [Rules],
        [],
        []);

    public static DayCall Call(int id, DateTimeOffset requested, int hours, int priority = 1, decimal draught = 3.0m) =>
        new(new Visit(Id(id), 80m, draught, false, requested, TimeSpan.FromHours(hours)), priority);

    public static Guid Id(int id) => new(id, 0, 0, new byte[8]);

    /// <summary>A tidal harbour with far more ships than it can take at the times they ask for.</summary>
    public static (HarbourState State, IReadOnlyList<DayCall> Calls) Crowded(int seed, int callCount, int tideDays = 7)
    {
        var random = new Random(seed);
        var berths = Enumerable.Range(0, 6)
            .Select(index => new Berth($"{(char)('A' + index)}", 100 + (20 * index), 5.0m + index, index % 2 == 0))
            .ToList();
        var tides = Enumerable.Range(-2, tideDays * 4)
            .Select(index => new TidePoint(
                Start.AddMinutes(375 * index), (index % 2 == 0 ? 0.5m : 4.0m) + (random.Next(5) / 10m)))
            .ToList();
        var later = Rules with { ValidFrom = At(30), Turnaround = TimeSpan.FromMinutes(45), Transit = TimeSpan.FromMinutes(45) };
        var state = new HarbourState(
            berths,
            tides,
            [Rules, later],
            [new Closure(At(14), At(17), "dredging"), new Closure(At(40), At(42), "swell")],
            [new PlannedStay(Id(1000), "C", At(9), TimeSpan.FromHours(6))]);
        var calls = Enumerable.Range(1, callCount)
            .Select(id => new DayCall(
                new Visit(
                    Id(id),
                    random.Next(50, 150),
                    random.Next(30, 66) / 10m,
                    random.Next(5) == 0,
                    Start.AddMinutes(5 * random.Next(576)),
                    TimeSpan.FromMinutes(15 * random.Next(8, 49))),
                random.Next(1, 6)))
            .ToList();
        return (state, calls);
    }
}
