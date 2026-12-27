using System.Globalization;

namespace SlackWater.Domain.Tests;

/// <summary>The seed harbour of the specification and short ways to describe a visit to it.</summary>
internal static class Harbour
{
    public static HarbourState Seed { get; } = new(
        [new("A", 120m, 6.5m, true), new("B", 90m, 5.0m, false), new("C", 180m, 9.0m, true)],
        [
            Tide("2027-03-01 00:20", 0.6m), Tide("2027-03-01 06:30", 4.4m), Tide("2027-03-01 12:45", 0.8m),
            Tide("2027-03-01 18:55", 4.2m), Tide("2027-03-02 01:05", 0.7m), Tide("2027-03-02 07:15", 4.3m),
            Tide("2027-03-02 13:30", 0.9m), Tide("2027-03-02 19:40", 4.1m), Tide("2027-03-03 01:50", 0.8m),
            Tide("2027-03-03 08:00", 4.2m), Tide("2027-03-03 14:15", 1.0m), Tide("2027-03-03 20:25", 4.0m),
            Tide("2027-03-04 02:35", 0.9m),
        ],
        [Rules("2027-01-01 00:00")],
        [],
        []);

    public static DateTimeOffset At(string moment) =>
        DateTimeOffset.ParseExact(moment, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    public static HarbourRules Rules(string validFrom, int turnaround = 30, int transit = 60, decimal channelDepth = 5.0m) =>
        new(At(validFrom), channelDepth, 1.0m, 0.3m, TimeSpan.FromMinutes(turnaround), TimeSpan.FromMinutes(transit));

    /// <summary>A ship so small that neither length nor water limits it, unless told otherwise.</summary>
    public static Visit Ship(
        string requested, double hours = 3, decimal length = 80m, decimal draught = 2m, bool needsShorePower = false) =>
        new(Guid.NewGuid(), length, draught, needsShorePower, At(requested), TimeSpan.FromHours(hours));

    public static PlannedStay Stay(string berth, string arrival, double hours) =>
        new(Guid.NewGuid(), berth, At(arrival), TimeSpan.FromHours(hours));

    private static TidePoint Tide(string at, decimal height) => new(At(at), height);
}
