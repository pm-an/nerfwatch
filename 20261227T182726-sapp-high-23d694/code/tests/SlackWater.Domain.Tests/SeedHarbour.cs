using System.Globalization;

namespace SlackWater.Domain.Tests;

/// <summary>The harbour of the seed in the specification, with nothing planned in it.</summary>
internal static class SeedHarbour
{
    public static readonly HarbourRules Rules = new(
        At("2027-01-01 00:00"), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static readonly HarbourState State = new(
        [new Berth("A", 120, 6.5m, true), new Berth("B", 90, 5.0m, false), new Berth("C", 180, 9.0m, true)],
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

    public static DateTimeOffset At(string text) =>
        DateTimeOffset.ParseExact(text, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>A ship that may move at any tide and fits every berth, unless the test says otherwise.</summary>
    public static Visit Visit(
        string requested, double hours = 3, decimal length = 80, decimal draught = 2, bool needsPower = false) =>
        new(Guid.NewGuid(), length, draught, needsPower, At(requested), TimeSpan.FromHours(hours));

    public static PlannedStay Stay(string berth, string arrival, double hours = 3) =>
        new(Guid.NewGuid(), berth, At(arrival), TimeSpan.FromHours(hours));

    private static TidePoint Tide(string at, decimal height) => new(At(at), height);
}
