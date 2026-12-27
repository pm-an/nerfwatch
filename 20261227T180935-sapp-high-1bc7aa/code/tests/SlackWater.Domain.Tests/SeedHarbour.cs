using System.Globalization;
using SlackWater.Domain;

namespace SlackWater.Domain.Tests;

internal static class SeedHarbour
{
    public static readonly HarbourRules Rules =
        new(At("2027-01-01 00:00"), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static readonly HarbourState State = new(
        [new("A", 120m, 6.5m, true), new("B", 90m, 5.0m, false), new("C", 180m, 9.0m, true)],
        [
            new(At("2027-03-01 00:20"), 0.6m),
            new(At("2027-03-01 06:30"), 4.4m),
            new(At("2027-03-01 12:45"), 0.8m),
            new(At("2027-03-01 18:55"), 4.2m),
            new(At("2027-03-02 01:05"), 0.7m),
            new(At("2027-03-02 07:15"), 4.3m),
            new(At("2027-03-02 13:30"), 0.9m),
            new(At("2027-03-02 19:40"), 4.1m),
            new(At("2027-03-03 01:50"), 0.8m),
            new(At("2027-03-03 08:00"), 4.2m),
            new(At("2027-03-03 14:15"), 1.0m),
            new(At("2027-03-03 20:25"), 4.0m),
            new(At("2027-03-04 02:35"), 0.9m),
        ],
        [Rules],
        [],
        []);

    public static DateTimeOffset At(string time) =>
        DateTimeOffset.ParseExact(time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    public static Visit Ship(string requested, double stayHours, decimal length = 80m, decimal draught = 3m, bool power = false) =>
        new(Guid.NewGuid(), length, draught, power, At(requested), TimeSpan.FromHours(stayHours));

    public static PlannedStay Stay(string berth, string arrival, double hours) =>
        new(Guid.NewGuid(), berth, At(arrival), TimeSpan.FromHours(hours));
}
