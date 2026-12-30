using SlackWater.Domain;

namespace SlackWater.Infrastructure;

internal static class HarbourSeed
{
    public static IReadOnlyList<Berth> Berths { get; } =
    [
        new("A", 120, 6.5m, true),
        new("B", 90, 5.0m, false),
        new("C", 180, 9.0m, true),
    ];

    public static HarbourRules Rules { get; } = new(
        new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero),
        ChannelDepth: 5.0m,
        UnderKeelClearance: 1.0m,
        BerthClearance: 0.3m,
        Turnaround: TimeSpan.FromMinutes(30),
        Transit: TimeSpan.FromMinutes(60));

    public static IReadOnlyList<TidePoint> Tides { get; } =
    [
        Tide(1, 0, 20, 0.6m),
        Tide(1, 6, 30, 4.4m),
        Tide(1, 12, 45, 0.8m),
        Tide(1, 18, 55, 4.2m),
        Tide(2, 1, 5, 0.7m),
        Tide(2, 7, 15, 4.3m),
        Tide(2, 13, 30, 0.9m),
        Tide(2, 19, 40, 4.1m),
        Tide(3, 1, 50, 0.8m),
        Tide(3, 8, 0, 4.2m),
        Tide(3, 14, 15, 1.0m),
        Tide(3, 20, 25, 4.0m),
        Tide(4, 2, 35, 0.9m),
    ];

    private static TidePoint Tide(int day, int hour, int minute, decimal height) =>
        new(new DateTimeOffset(2027, 3, day, hour, minute, 0, TimeSpan.Zero), height);
}
