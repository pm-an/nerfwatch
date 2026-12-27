using System.Globalization;

namespace SlackWater.Domain.Tests;

/// <summary>The harbour of the specification.</summary>
internal static class SeedHarbour
{
    public static HarbourRules Rules { get; } =
        new(At("2027-01-01 00:00"), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static HarbourState State { get; } = new(
        [new Berth("A", 120, 6.5m, true), new Berth("B", 90, 5.0m, false), new Berth("C", 180, 9.0m, true)],
        [
            new TidePoint(At("2027-03-01 00:20"), 0.6m),
            new TidePoint(At("2027-03-01 06:30"), 4.4m),
            new TidePoint(At("2027-03-01 12:45"), 0.8m),
            new TidePoint(At("2027-03-01 18:55"), 4.2m),
            new TidePoint(At("2027-03-02 01:05"), 0.7m),
            new TidePoint(At("2027-03-02 07:15"), 4.3m),
            new TidePoint(At("2027-03-02 13:30"), 0.9m),
            new TidePoint(At("2027-03-02 19:40"), 4.1m),
            new TidePoint(At("2027-03-03 01:50"), 0.8m),
            new TidePoint(At("2027-03-03 08:00"), 4.2m),
            new TidePoint(At("2027-03-03 14:15"), 1.0m),
            new TidePoint(At("2027-03-03 20:25"), 4.0m),
            new TidePoint(At("2027-03-04 02:35"), 0.9m),
        ],
        [Rules],
        [],
        []);

    public static DateTimeOffset At(string time) =>
        DateTimeOffset.ParseExact(time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    public static Visit Ship(string requested, double hours, decimal length = 80, decimal draught = 6.4m, bool power = false) =>
        new(Guid.NewGuid(), length, draught, power, At(requested), TimeSpan.FromHours(hours));

    /// <summary>A ship so shallow that the tide never holds it back.</summary>
    public static Visit Barge(string requested, double hours) => Ship(requested, hours, draught: 2m);

    public static PlannedStay Stay(Visit visit, string berth, string arrival) => new(visit.CallId, berth, At(arrival), visit.Stay);

    public static HarbourState With(this HarbourState state, params PlannedStay[] stays) => state with { PlannedStays = stays };

    public static HarbourState Closed(this HarbourState state, string from, string to) =>
        state with { Closures = [new Closure(At(from), At(to), "Dredging")] };
}
