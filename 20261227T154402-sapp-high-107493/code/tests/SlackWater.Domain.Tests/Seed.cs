namespace SlackWater.Domain.Tests;

/// <summary>The seed harbour of the specification.</summary>
internal static class Seed
{
    public static readonly IReadOnlyList<Berth> Berths =
    [
        new("A", 120, 6.5m, true),
        new("B", 90, 5.0m, false),
        new("C", 180, 9.0m, true),
    ];

    public static readonly IReadOnlyList<TidePoint> Tides =
    [
        Tide("03-01T00:20", 0.6m), Tide("03-01T06:30", 4.4m), Tide("03-01T12:45", 0.8m), Tide("03-01T18:55", 4.2m),
        Tide("03-02T01:05", 0.7m), Tide("03-02T07:15", 4.3m), Tide("03-02T13:30", 0.9m), Tide("03-02T19:40", 4.1m),
        Tide("03-03T01:50", 0.8m), Tide("03-03T08:00", 4.2m), Tide("03-03T14:15", 1.0m), Tide("03-03T20:25", 4.0m),
        Tide("03-04T02:35", 0.9m),
    ];

    public static readonly HarbourRules Rules = new(
        At("01-01T00:00"), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static HarbourState State(params PlannedStay[] stays) => new(Berths, Tides, [Rules], [], stays);

    /// <summary>A moment in 2027, written as <c>MM-ddTHH:mm</c>.</summary>
    public static DateTimeOffset At(string monthDayTime) =>
        DateTimeOffset.Parse($"2027-{monthDayTime}Z", System.Globalization.CultureInfo.InvariantCulture);

    public static Visit Visit(
        string requested,
        double stayHours,
        decimal length = 80,
        decimal draught = 6.4m,
        bool power = false) =>
        new(Guid.NewGuid(), length, draught, power, At(requested), TimeSpan.FromHours(stayHours));

    public static PlannedStay Stay(string berth, string arrival, double hours) =>
        new(Guid.NewGuid(), berth, At(arrival), TimeSpan.FromHours(hours));

    private static TidePoint Tide(string at, decimal height) => new(At(at), height);
}
