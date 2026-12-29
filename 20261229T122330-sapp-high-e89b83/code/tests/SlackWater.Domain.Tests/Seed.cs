using System.Globalization;

namespace SlackWater.Domain.Tests;

/// <summary>The seed of the specification, and short ways to write ships and times.</summary>
internal static class Seed
{
    public static HarbourRules Rules { get; } =
        new(At("2027-01-01 00:00"), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static HarbourState Harbour { get; } = new(
        [new("A", 120, 6.5m, true), new("B", 90, 5.0m, false), new("C", 180, 9.0m, true)],
        [
            new(At("2027-03-01 00:20"), 0.6m), new(At("2027-03-01 06:30"), 4.4m), new(At("2027-03-01 12:45"), 0.8m),
            new(At("2027-03-01 18:55"), 4.2m), new(At("2027-03-02 01:05"), 0.7m), new(At("2027-03-02 07:15"), 4.3m),
            new(At("2027-03-02 13:30"), 0.9m), new(At("2027-03-02 19:40"), 4.1m), new(At("2027-03-03 01:50"), 0.8m),
            new(At("2027-03-03 08:00"), 4.2m), new(At("2027-03-03 14:15"), 1.0m), new(At("2027-03-03 20:25"), 4.0m),
            new(At("2027-03-04 02:35"), 0.9m),
        ],
        [Rules],
        [],
        []);

    public static DateTimeOffset At(string text) =>
        DateTimeOffset.ParseExact(text, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>Needs no tide in the channel or at a berth, so only the rule under test can fail.</summary>
    public static Visit ShallowShip(string requested, double hours = 3) =>
        new(Guid.NewGuid(), 80, 3.0m, false, At(requested), TimeSpan.FromHours(hours));

    public static Visit DeepShip(string requested, double hours) => ShallowShip(requested, hours) with { Draught = 6.4m };

    public static PlannedStay At(this Visit visit, string berth, string arrival) =>
        new(visit.CallId, berth, At(arrival), visit.Stay);
}
