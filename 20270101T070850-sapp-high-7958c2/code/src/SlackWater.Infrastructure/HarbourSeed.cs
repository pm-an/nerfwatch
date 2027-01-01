using SlackWater.Domain;

namespace SlackWater.Infrastructure;

/// <summary>What a new harbour starts with.</summary>
internal static class HarbourSeed
{
    public static readonly Berth[] Berths =
    [
        new("A", 120, 6.5m, true),
        new("B", 90, 5.0m, false),
        new("C", 180, 9.0m, true),
    ];

    public static readonly HarbourRules Rules = new(
        ValidFrom: new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero),
        ChannelDepth: 5.0m,
        UnderKeelClearance: 1.0m,
        BerthClearance: 0.3m,
        Turnaround: TimeSpan.FromMinutes(30),
        Transit: TimeSpan.FromMinutes(60));

    public static readonly TidePoint[] TidePoints =
    [
        Tide(1, "00:20", 0.6m),
        Tide(1, "06:30", 4.4m),
        Tide(1, "12:45", 0.8m),
        Tide(1, "18:55", 4.2m),
        Tide(2, "01:05", 0.7m),
        Tide(2, "07:15", 4.3m),
        Tide(2, "13:30", 0.9m),
        Tide(2, "19:40", 4.1m),
        Tide(3, "01:50", 0.8m),
        Tide(3, "08:00", 4.2m),
        Tide(3, "14:15", 1.0m),
        Tide(3, "20:25", 4.0m),
        Tide(4, "02:35", 0.9m),
    ];

    private static TidePoint Tide(int dayOfMarch, string time, decimal height) =>
        new(new DateTimeOffset(new DateOnly(2027, 3, dayOfMarch), TimeOnly.ParseExact(time, "HH:mm", null), TimeSpan.Zero), height);
}
