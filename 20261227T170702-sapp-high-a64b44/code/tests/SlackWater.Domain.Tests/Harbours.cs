using System.Globalization;

namespace SlackWater.Domain.Tests;

/// <summary>The seed of the specification and short ways to vary it.</summary>
internal static class Harbours
{
    public static readonly Berth A = new("A", 120, 6.5m, true);
    public static readonly Berth B = new("B", 90, 5.0m, false);
    public static readonly Berth C = new("C", 180, 9.0m, true);

    public static readonly HarbourRules Rules =
        new(Utc("2027-01-01 00:00"), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static HarbourState Seed { get; } = new(
        [A, B, C],
        [
            Tide("2027-03-01 00:20", 0.6m), Tide("2027-03-01 06:30", 4.4m), Tide("2027-03-01 12:45", 0.8m),
            Tide("2027-03-01 18:55", 4.2m), Tide("2027-03-02 01:05", 0.7m), Tide("2027-03-02 07:15", 4.3m),
            Tide("2027-03-02 13:30", 0.9m), Tide("2027-03-02 19:40", 4.1m), Tide("2027-03-03 01:50", 0.8m),
            Tide("2027-03-03 08:00", 4.2m), Tide("2027-03-03 14:15", 1.0m), Tide("2027-03-03 20:25", 4.0m),
            Tide("2027-03-04 02:35", 0.9m),
        ],
        [Rules],
        [],
        []);

    public static DateTimeOffset Utc(string time) => DateTimeOffset.Parse(time, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    public static Visit Visit(
        string requested, double stayHours = 3, decimal draught = 6.4m, decimal length = 80, bool power = false) =>
        new(Guid.NewGuid(), length, draught, power, Utc(requested), TimeSpan.FromHours(stayHours));

    public static PlannedStay Stay(string berth, string arrival, double hours = 3) =>
        new(Guid.NewGuid(), berth, Utc(arrival), TimeSpan.FromHours(hours));

    private static TidePoint Tide(string at, decimal height) => new(Utc(at), height);
}
