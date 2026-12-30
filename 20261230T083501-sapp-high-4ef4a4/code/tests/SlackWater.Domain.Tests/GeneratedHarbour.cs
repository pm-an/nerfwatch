using static SlackWater.Domain.Tests.TestHarbour;

namespace SlackWater.Domain.Tests;

/// <summary>Makes busy harbours with fixed stays, a closure and a second version of the rules.</summary>
internal static class GeneratedHarbour
{
    private static readonly DateTimeOffset Start = At("2027-05-01 00:00");

    public static (HarbourState State, List<DayCall> Calls) Create(int seed, int callCount, double minuteStep)
    {
        var random = new Random(seed);
        var state = new HarbourState(
            [new("A", 100, 5.5m, true), new("B", 140, 7, false), new("C", 200, 9, true)],
            [.. Enumerable.Range(-4, 40).Select(number => new TidePoint(Start.AddMinutes(370 * number), number % 2 == 0 ? 0.7m : 4.1m))],
            [
                Rules,
                Rules with { ValidFrom = Start.AddHours(24), Turnaround = TimeSpan.FromMinutes(45), Transit = TimeSpan.FromMinutes(40) },
            ],
            [new(Start.AddHours(20), Start.AddHours(23), "Fog")],
            [OtherStay("B", "2027-05-01 09:00", 6), OtherStay("C", "2027-05-02 12:00", 4)]);
        var steps = (int)(TimeSpan.FromHours(callCount).TotalMinutes / minuteStep);
        var calls = Enumerable.Range(0, callCount)
            .Select(_ => new DayCall(CreateVisit(random, TimeSpan.FromMinutes(random.Next(steps) * minuteStep)), random.Next(1, 6)))
            .ToList();
        return (state, calls);
    }

    private static Visit CreateVisit(Random random, TimeSpan request) =>
        new(
            Guid.NewGuid(),
            random.Next(60, 180),
            random.Next(35, 65) / 10m,
            random.Next(4) == 0,
            Start + request,
            TimeSpan.FromMinutes(random.Next(24, 144) * 5));
}
