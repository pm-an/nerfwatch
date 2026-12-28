using SlackWater.Domain;

namespace SlackWater.Infrastructure;

/// <summary>The harbour that an empty database starts with.</summary>
internal static class Seed
{
    public static readonly Berth[] Berths =
    [
        new("A", 120, 6.5m, true),
        new("B", 90, 5.0m, false),
        new("C", 180, 9.0m, true),
    ];

    public static readonly HarbourRules Rules = new(
        new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero),
        ChannelDepth: 5.0m,
        UnderKeelClearance: 1.0m,
        BerthClearance: 0.3m,
        Turnaround: TimeSpan.FromMinutes(30),
        Transit: TimeSpan.FromMinutes(60));

    public static readonly TidePoint[] TidePoints =
    [
        InMarch(1, 0, 20, 0.6m),
        InMarch(1, 6, 30, 4.4m),
        InMarch(1, 12, 45, 0.8m),
        InMarch(1, 18, 55, 4.2m),
        InMarch(2, 1, 5, 0.7m),
        InMarch(2, 7, 15, 4.3m),
        InMarch(2, 13, 30, 0.9m),
        InMarch(2, 19, 40, 4.1m),
        InMarch(3, 1, 50, 0.8m),
        InMarch(3, 8, 0, 4.2m),
        InMarch(3, 14, 15, 1.0m),
        InMarch(3, 20, 25, 4.0m),
        InMarch(4, 2, 35, 0.9m),
    ];

    private static TidePoint InMarch(int day, int hour, int minute, decimal height) =>
        new(new DateTimeOffset(2027, 3, day, hour, minute, 0, TimeSpan.Zero), height);
}
