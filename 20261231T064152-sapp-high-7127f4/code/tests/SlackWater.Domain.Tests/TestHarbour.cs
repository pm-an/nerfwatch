namespace SlackWater.Domain.Tests;

/// <summary>The seed harbour of the specification.</summary>
internal static class TestHarbour
{
    public static readonly HarbourRules Rules = new(At("2027-01-01 00:00"), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static readonly HarbourState Seed = new(
        [new("A", 120, 6.5m, true), new("B", 90, 5.0m, false), new("C", 180, 9.0m, true)],
        [
            Tide("2027-03-01 00:20", 0.6m), Tide("2027-03-01 06:30", 4.4m), Tide("2027-03-01 12:45", 0.8m), Tide("2027-03-01 18:55", 4.2m),
            Tide("2027-03-02 01:05", 0.7m), Tide("2027-03-02 07:15", 4.3m), Tide("2027-03-02 13:30", 0.9m), Tide("2027-03-02 19:40", 4.1m),
            Tide("2027-03-03 01:50", 0.8m), Tide("2027-03-03 08:00", 4.2m), Tide("2027-03-03 14:15", 1.0m), Tide("2027-03-03 20:25", 4.0m),
            Tide("2027-03-04 02:35", 0.9m),
        ],
        [Rules],
        [],
        []);

    public static DateTimeOffset At(string time) =>
        DateTimeOffset.ParseExact(time, "yyyy-MM-dd HH:mm", formatProvider: null, System.Globalization.DateTimeStyles.AssumeUniversal);

    public static Visit Ship(
        string requested = "2027-03-01 10:00",
        double stayHours = 3,
        decimal length = 80,
        decimal draught = 6.4m,
        bool needsShorePower = false) =>
        new(Guid.NewGuid(), length, draught, needsShorePower, At(requested), TimeSpan.FromHours(stayHours));

    public static PlannedStay Planned(string berth, string arrival, double stayHours) =>
        new(Guid.NewGuid(), berth, At(arrival), TimeSpan.FromHours(stayHours));

    private static TidePoint Tide(string time, decimal height) => new(At(time), height);
}
