using SlackWater.Domain;

namespace SlackWater.Infrastructure;

/// <summary>The harbour as it is on the first start. Part of the migration, so that it is added exactly once.</summary>
internal static class HarbourSeed
{
    public static Berth[] Berths { get; } =
    [
        new("A", 120m, 6.5m, true),
        new("B", 90m, 5.0m, false),
        new("C", 180m, 9.0m, true),
    ];

    public static HarbourRules[] Rules { get; } =
    [
        new(Utc(2027, 1, 1, 0, 0), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60)),
    ];

    public static TidePoint[] Tides { get; } =
    [
        new(Utc(2027, 3, 1, 0, 20), 0.6m),
        new(Utc(2027, 3, 1, 6, 30), 4.4m),
        new(Utc(2027, 3, 1, 12, 45), 0.8m),
        new(Utc(2027, 3, 1, 18, 55), 4.2m),
        new(Utc(2027, 3, 2, 1, 5), 0.7m),
        new(Utc(2027, 3, 2, 7, 15), 4.3m),
        new(Utc(2027, 3, 2, 13, 30), 0.9m),
        new(Utc(2027, 3, 2, 19, 40), 4.1m),
        new(Utc(2027, 3, 3, 1, 50), 0.8m),
        new(Utc(2027, 3, 3, 8, 0), 4.2m),
        new(Utc(2027, 3, 3, 14, 15), 1.0m),
        new(Utc(2027, 3, 3, 20, 25), 4.0m),
        new(Utc(2027, 3, 4, 2, 35), 0.9m),
    ];

    private static DateTimeOffset Utc(int year, int month, int day, int hour, int minute) =>
        new(year, month, day, hour, minute, 0, TimeSpan.Zero);
}
