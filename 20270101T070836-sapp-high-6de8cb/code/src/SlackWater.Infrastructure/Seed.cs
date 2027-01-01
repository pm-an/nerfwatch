using System.Globalization;
using SlackWater.Domain;

namespace SlackWater.Infrastructure;

/// <summary>The harbour an empty database starts with.</summary>
internal static class Seed
{
    public static IEnumerable<Berth> Berths() =>
    [
        new("A", 120m, 6.5m, true),
        new("B", 90m, 5.0m, false),
        new("C", 180m, 9.0m, true),
    ];

    public static IEnumerable<HarbourRules> Rules() =>
    [
        new(At("2027-01-01 00:00"), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60)),
    ];

    public static IEnumerable<TidePoint> Tides() =>
    [
        Tide("2027-03-01 00:20", 0.6m),
        Tide("2027-03-01 06:30", 4.4m),
        Tide("2027-03-01 12:45", 0.8m),
        Tide("2027-03-01 18:55", 4.2m),
        Tide("2027-03-02 01:05", 0.7m),
        Tide("2027-03-02 07:15", 4.3m),
        Tide("2027-03-02 13:30", 0.9m),
        Tide("2027-03-02 19:40", 4.1m),
        Tide("2027-03-03 01:50", 0.8m),
        Tide("2027-03-03 08:00", 4.2m),
        Tide("2027-03-03 14:15", 1.0m),
        Tide("2027-03-03 20:25", 4.0m),
        Tide("2027-03-04 02:35", 0.9m),
    ];

    private static TidePoint Tide(string at, decimal height) => new(At(at), height);

    private static DateTimeOffset At(string time) => DateTimeOffset.ParseExact(
        time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
