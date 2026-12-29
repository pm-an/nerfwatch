using System.Globalization;
using SlackWater.Application.Data;

namespace SlackWater.Infrastructure;

/// <summary>The starting data of an empty harbour, from the application specification.</summary>
internal static class Seed
{
    public static IEnumerable<BerthEntity> Berths() =>
    [
        new() { Code = "A", Length = 120m, Depth = 6.5m, HasShorePower = true },
        new() { Code = "B", Length = 90m, Depth = 5.0m, HasShorePower = false },
        new() { Code = "C", Length = 180m, Depth = 9.0m, HasShorePower = true },
    ];

    public static RulesEntity Rules() => new()
    {
        ValidFrom = At("2027-01-01 00:00"),
        ChannelDepth = 5.0m,
        UnderKeelClearance = 1.0m,
        BerthClearance = 0.3m,
        TurnaroundMinutes = 30,
        TransitMinutes = 60,
    };

    public static IEnumerable<TidePointEntity> Tides() =>
    [
        Tide("2027-03-01 00:20", 0.6m), Tide("2027-03-01 06:30", 4.4m),
        Tide("2027-03-01 12:45", 0.8m), Tide("2027-03-01 18:55", 4.2m),
        Tide("2027-03-02 01:05", 0.7m), Tide("2027-03-02 07:15", 4.3m),
        Tide("2027-03-02 13:30", 0.9m), Tide("2027-03-02 19:40", 4.1m),
        Tide("2027-03-03 01:50", 0.8m), Tide("2027-03-03 08:00", 4.2m),
        Tide("2027-03-03 14:15", 1.0m), Tide("2027-03-03 20:25", 4.0m),
        Tide("2027-03-04 02:35", 0.9m),
    ];

    private static TidePointEntity Tide(string at, decimal height) => new() { At = At(at), Height = height };

    private static DateTimeOffset At(string text) =>
        DateTimeOffset.ParseExact(text, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
