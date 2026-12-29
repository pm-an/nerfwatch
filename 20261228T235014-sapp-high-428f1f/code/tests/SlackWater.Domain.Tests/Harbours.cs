namespace SlackWater.Domain.Tests;

/// <summary>The seed of the specification, and shortcuts to change it.</summary>
internal static class Harbours
{
    public static readonly HarbourRules Rules =
        new(At("2027-01-01 00:00"), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static readonly HarbourState Seed = new(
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
        DateTimeOffset.Parse($"{time}Z", System.Globalization.CultureInfo.InvariantCulture);

    public static Visit Ship(
        string requested = "2027-03-01 10:00",
        double hours = 3,
        decimal length = 80,
        decimal draught = 6.4m,
        bool needsShorePower = false) =>
        new(Guid.NewGuid(), length, draught, needsShorePower, At(requested), TimeSpan.FromHours(hours));

    public static PlannedStay Stay(string berth, string arrival, double hours) =>
        new(Guid.NewGuid(), berth, At(arrival), TimeSpan.FromHours(hours));

    /// <summary>The seed with high water all the time, so that only traffic decides.</summary>
    public static HarbourState AlwaysDeep(params PlannedStay[] planned) => Seed with
    {
        Tides = [new(At("2027-02-01 00:00"), 9m), new(At("2027-04-01 00:00"), 9m)],
        PlannedStays = planned,
    };
}
