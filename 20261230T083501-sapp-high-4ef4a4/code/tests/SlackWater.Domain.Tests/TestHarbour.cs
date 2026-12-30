namespace SlackWater.Domain.Tests;

/// <summary>The harbour of the seed and short ways to write times, visits and stays in it.</summary>
internal static class TestHarbour
{
    public static readonly HarbourRules Rules = new(
        At("2027-01-01 00:00"), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static readonly HarbourState Seed = new(
        [new("A", 120, 6.5m, true), new("B", 90, 5.0m, false), new("C", 180, 9.0m, true)],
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
        DateTimeOffset.Parse(time, null, System.Globalization.DateTimeStyles.AssumeUniversal);

    /// <summary>A ship of 80 metres that the channel always lets pass, unless it is given more draught.</summary>
    public static Visit Ship(string requested, double hours = 3, decimal draught = 3, decimal length = 80, bool needsPower = false) =>
        new(Guid.NewGuid(), length, draught, needsPower, At(requested), TimeSpan.FromHours(hours));

    public static HarbourState With(this HarbourState state, params PlannedStay[] stays) =>
        state with { PlannedStays = [.. state.PlannedStays, .. stays] };

    public static PlannedStay OtherStay(string berth, string arrival, double hours = 3) =>
        new(Guid.NewGuid(), berth, At(arrival), TimeSpan.FromHours(hours));
}
