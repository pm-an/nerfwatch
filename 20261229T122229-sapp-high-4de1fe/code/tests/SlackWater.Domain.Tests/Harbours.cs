using System.Globalization;
using SlackWater.Domain;

namespace SlackWater.Domain.Tests;

/// <summary>The seed harbour of the specification, and random harbours for the day plan.</summary>
internal static class Harbours
{
    public static readonly HarbourRules SeedRules = new(
        At("2027-01-01 00:00"), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static DateTimeOffset At(string text) =>
        DateTimeOffset.ParseExact(text, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    public static HarbourState Seed(params PlannedStay[] stays) => new(
        [new("A", 120, 6.5m, true), new("B", 90, 5.0m, false), new("C", 180, 9.0m, true)],
        SeedTides(),
        [SeedRules],
        [],
        stays);

    /// <summary>The vessel of the worked examples: 80 m long, 6.4 m draught.</summary>
    public static Visit Visit(string requested, double hours, decimal length = 80, decimal draught = 6.4m, bool power = false) =>
        new(Guid.NewGuid(), length, draught, power, At(requested), TimeSpan.FromHours(hours));

    public static (HarbourState State, List<DayCall> Calls) Random(int seed)
    {
        var random = new Random(seed);
        var start = At("2027-03-01 00:00");
        var tides = Enumerable.Range(-4, 26)
            .Select(index => new TidePoint(start.AddMinutes(index * 373), index % 2 == 0 ? 0.6m : 4.3m))
            .ToList();
        var berths = Enumerable.Range(0, random.Next(3, 7))
            .Select(index => new Berth($"{(char)('A' + index)}", 100 + (20 * index), 5.0m + index, index % 2 == 0))
            .ToList();
        var later = SeedRules with { ValidFrom = start.AddHours(30), Turnaround = TimeSpan.FromMinutes(45), Transit = TimeSpan.FromMinutes(75) };
        var closure = new Closure(start.AddHours(random.Next(40)), start.AddHours(41), "Survey");
        var state = new HarbourState(berths, tides, [SeedRules, later], [closure with { To = closure.From.AddHours(3) }], []);

        var fixedVisit = new Visit(NextId(random), 80, 5.0m, false, start.AddHours(8), TimeSpan.FromHours(10));
        var slot = new VisitPlanner().Suggest(state, fixedVisit)!;
        state = state with { PlannedStays = [new PlannedStay(fixedVisit.CallId, slot.BerthCode, slot.Arrival, fixedVisit.Stay)] };

        var calls = Enumerable.Range(0, random.Next(18, 41)).Select(_ => new DayCall(
            new Visit(
                NextId(random),
                random.Next(50, 130),
                3.5m + (random.Next(35) / 10m),
                random.Next(5) == 0,
                start.AddMinutes(random.Next(2880)),
                TimeSpan.FromMinutes(random.Next(24, 145) * 5)),
            random.Next(1, 6))).ToList();
        return (state, calls);
    }

    private static Guid NextId(Random random)
    {
        var bytes = new byte[16];
        random.NextBytes(bytes);
        return new Guid(bytes);
    }

    private static List<TidePoint> SeedTides() =>
    [
        new(At("2027-03-01 00:20"), 0.6m), new(At("2027-03-01 06:30"), 4.4m),
        new(At("2027-03-01 12:45"), 0.8m), new(At("2027-03-01 18:55"), 4.2m),
        new(At("2027-03-02 01:05"), 0.7m), new(At("2027-03-02 07:15"), 4.3m),
        new(At("2027-03-02 13:30"), 0.9m), new(At("2027-03-02 19:40"), 4.1m),
        new(At("2027-03-03 01:50"), 0.8m), new(At("2027-03-03 08:00"), 4.2m),
        new(At("2027-03-03 14:15"), 1.0m), new(At("2027-03-03 20:25"), 4.0m),
        new(At("2027-03-04 02:35"), 0.9m),
    ];
}
