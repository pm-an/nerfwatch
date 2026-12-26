namespace SlackWater.Domain.Tests;

/// <summary>The seed data of the specification, and short ways to build cases on it.</summary>
internal static class SeedHarbour
{
    public static readonly HarbourRules Rules = new(At(1, 0, 0).AddMonths(-2), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static readonly HarbourState State = new(
        [new("A", 120, 6.5m, true), new("B", 90, 5.0m, false), new("C", 180, 9.0m, true)],
        [
            new(At(1, 0, 20), 0.6m), new(At(1, 6, 30), 4.4m), new(At(1, 12, 45), 0.8m), new(At(1, 18, 55), 4.2m),
            new(At(2, 1, 5), 0.7m), new(At(2, 7, 15), 4.3m), new(At(2, 13, 30), 0.9m), new(At(2, 19, 40), 4.1m),
            new(At(3, 1, 50), 0.8m), new(At(3, 8, 0), 4.2m), new(At(3, 14, 15), 1.0m), new(At(3, 20, 25), 4.0m),
            new(At(4, 2, 35), 0.9m),
        ],
        [Rules],
        [],
        []);

    /// <summary>A day in March 2027.</summary>
    public static DateTimeOffset At(int day, int hour, int minute) => new(2027, 3, day, hour, minute, 0, TimeSpan.Zero);

    /// <summary>One long berth and water deep enough at any tide, so that only traffic limits a plan.</summary>
    public static HarbourState DeepWater(params string[] berthCodes) => State with
    {
        Berths = [.. berthCodes.Select(code => new Berth(code, 200, 20m, true))],
        Rules = [Rules with { ChannelDepth = 20m }],
    };

    public static DayCall Call(DateTimeOffset requested, double stayHours, int priority = 1, decimal draught = 4m, decimal length = 80) =>
        new(new Visit(Guid.NewGuid(), length, draught, false, requested, TimeSpan.FromHours(stayHours)), priority);
}
