using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

/// <summary>A harbour with too many ships, a fixed stay, a closure and rules that change halfway. The same seed gives the same harbour.</summary>
internal static class BusyHarbour
{
    private const int CallCount = 24;

    public static (HarbourState State, IReadOnlyList<DayCall> Calls) Create(int seed)
    {
        var random = new Random(seed);
        var state = State with
        {
            Tides = [.. Enumerable.Range(0, 24).Select(index =>
                new TidePoint(At("2027-02-28 12:00").AddMinutes(370 * index), index % 2 == 0 ? 0.8m : 4.2m))],
            Rules =
            [
                Rules,
                Rules with { ValidFrom = At("2027-03-02 06:00"), Turnaround = TimeSpan.FromMinutes(45), Transit = TimeSpan.FromMinutes(45) },
            ],
            Closures = [new(At("2027-03-01 20:00"), At("2027-03-01 22:00"), "Regatta")],
            PlannedStays = [Stay("C", "2027-03-01 07:00", 6)],
        };
        return (state, [.. Enumerable.Range(0, CallCount).Select(_ => CreateCall(random))]);
    }

    private static DayCall CreateCall(Random random)
    {
        var visit = Visit("2027-03-01 00:00", random.Next(2, 13), draught: random.Next(30, 75) / 10m, length: random.Next(40, 160));
        var requested = visit.RequestedArrival.AddMinutes(5 * random.Next(48 * 12));
        return new DayCall(visit with { RequestedArrival = requested }, random.Next(1, 6));
    }
}
