namespace SlackWater.Domain.Tests;

internal static class Harbours
{
    public static readonly DateTimeOffset Start = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);

    public static readonly HarbourRules SeedRules = new(
        new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static HarbourState Seed => new(
        [new Berth("A", 120, 6.5m, true), new Berth("B", 90, 5.0m, false), new Berth("C", 180, 9.0m, true)],
        [
            Tide(1, 0, 20, 0.6m), Tide(1, 6, 30, 4.4m), Tide(1, 12, 45, 0.8m), Tide(1, 18, 55, 4.2m),
            Tide(2, 1, 5, 0.7m), Tide(2, 7, 15, 4.3m), Tide(2, 13, 30, 0.9m), Tide(2, 19, 40, 4.1m),
            Tide(3, 1, 50, 0.8m), Tide(3, 8, 0, 4.2m), Tide(3, 14, 15, 1.0m), Tide(3, 20, 25, 4.0m),
            Tide(4, 2, 35, 0.9m),
        ],
        [SeedRules],
        [],
        []);

    /// <summary>One deep berth and a steady tide, so that only traffic decides.</summary>
    public static HarbourState SteadyWater => new(
        [new Berth("A", 200, 20, true)],
        [new TidePoint(Start.AddDays(-2), 10), new TidePoint(Start.AddDays(8), 10)],
        [SeedRules],
        [],
        []);

    public static DateTimeOffset At(int day, int hour, int minute = 0) => new(2027, 3, day, hour, minute, 0, TimeSpan.Zero);

    public static DayCall Call(
        int id, DateTimeOffset requested, double stayHours, int priority = 1, decimal draught = 3, decimal length = 80, bool power = false) =>
        new(new Visit(IdOf(id), length, draught, power, requested, TimeSpan.FromHours(stayHours)), priority);

    public static Guid IdOf(int id) => new(id, 0, 0, new byte[8]);

    /// <summary>A crowded harbour with fixed stays, closures and a second version of the rules.</summary>
    public static (HarbourState State, IReadOnlyList<DayCall> Calls) Crowded()
    {
        var state = Seed with
        {
            Tides = [.. Enumerable.Range(-4, 32).Select(index => new TidePoint(Start.AddMinutes(375 * index), index % 2 == 0 ? 0.8m : 4.3m))],
            Rules = [SeedRules, new HarbourRules(At(2, 12), 4.8m, 1.1m, 0.4m, TimeSpan.FromMinutes(45), TimeSpan.FromMinutes(75))],
            Closures = [new Closure(At(1, 20), At(1, 23), "Dredging"), new Closure(At(3, 6), At(3, 8), "Regatta")],
            PlannedStays =
            [
                new PlannedStay(IdOf(100), "A", At(1, 6), TimeSpan.FromHours(6)),
                new PlannedStay(IdOf(101), "C", At(2, 18), TimeSpan.FromHours(4)),
            ],
        };
        var calls = Enumerable.Range(1, 24)
            .Select(id => Call(
                id,
                Start.AddMinutes(id * 617 % 2880),
                2 + (id * 7 % 11),
                1 + (id % 5),
                4 + (id * 3 % 10 / 5m),
                60 + (id * 13 % 90),
                id % 4 == 0))
            .ToList();
        return (state, calls);
    }

    private static TidePoint Tide(int day, int hour, int minute, decimal height) => new(At(day, hour, minute), height);
}
