using System.Globalization;
using SlackWater.Domain;

namespace SlackWater.Domain.Tests;

/// <summary>The seed of the specification.</summary>
internal static class Seed
{
    public static readonly IReadOnlyList<TidePoint> Tides =
    [
        Tide("03-01 00:20", 0.6m), Tide("03-01 06:30", 4.4m), Tide("03-01 12:45", 0.8m), Tide("03-01 18:55", 4.2m),
        Tide("03-02 01:05", 0.7m), Tide("03-02 07:15", 4.3m), Tide("03-02 13:30", 0.9m), Tide("03-02 19:40", 4.1m),
        Tide("03-03 01:50", 0.8m), Tide("03-03 08:00", 4.2m), Tide("03-03 14:15", 1.0m), Tide("03-03 20:25", 4.0m),
        Tide("03-04 02:35", 0.9m),
    ];

    public static readonly HarbourRules Rules = new(
        new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static readonly HarbourState State = new(
        [new Berth("A", 120, 6.5m, true), new Berth("B", 90, 5.0m, false), new Berth("C", 180, 9.0m, true)],
        Tides,
        [Rules],
        [],
        []);

    /// <summary>A moment in 2027, written as "03-01 16:45".</summary>
    public static DateTimeOffset At(string moment) => DateTimeOffset.ParseExact(
        "2027-" + moment, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    public static Visit Visit(
        string requested, double stayHours, decimal length = 80, decimal draught = 6.4m, bool power = false) =>
        new(Guid.NewGuid(), length, draught, power, At(requested), TimeSpan.FromHours(stayHours));

    private static TidePoint Tide(string moment, decimal height) => new(At(moment), height);
}
