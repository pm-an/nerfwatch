namespace SlackWater.Domain.Tests;

internal static class SeedHarbour
{
    public static readonly IReadOnlyList<Berth> Berths =
    [
        new("A", 120m, 6.5m, true),
        new("B", 90m, 5.0m, false),
        new("C", 180m, 9.0m, true),
    ];

    public static readonly IReadOnlyList<TidePoint> Tides =
    [
        Tide(1, 0, 20, 0.6m), Tide(1, 6, 30, 4.4m), Tide(1, 12, 45, 0.8m), Tide(1, 18, 55, 4.2m),
        Tide(2, 1, 5, 0.7m), Tide(2, 7, 15, 4.3m), Tide(2, 13, 30, 0.9m), Tide(2, 19, 40, 4.1m),
        Tide(3, 1, 50, 0.8m), Tide(3, 8, 0, 4.2m), Tide(3, 14, 15, 1.0m), Tide(3, 20, 25, 4.0m),
        Tide(4, 2, 35, 0.9m),
    ];

    public static readonly HarbourRules Rules = new(
        new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero),
        5.0m,
        1.0m,
        0.3m,
        TimeSpan.FromMinutes(30),
        TimeSpan.FromMinutes(60));

    public static HarbourState State(params PlannedStay[] stays) => new(Berths, Tides, [Rules], [], stays);

    public static DateTimeOffset At(int day, int hour, int minute = 0) => new(2027, 3, day, hour, minute, 0, TimeSpan.Zero);

    public static Visit Visit(DateTimeOffset requested, double stayHours = 3, decimal length = 80m, decimal draught = 6.4m, bool power = false) =>
        new(Guid.NewGuid(), length, draught, power, requested, TimeSpan.FromHours(stayHours));

    private static TidePoint Tide(int day, int hour, int minute, decimal height) => new(At(day, hour, minute), height);
}
