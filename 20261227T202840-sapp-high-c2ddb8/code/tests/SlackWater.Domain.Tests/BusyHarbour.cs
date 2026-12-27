using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

/// <summary>Harbours with more ships than the channel can take at once, a closure, fixed stays and a change of the rules.</summary>
internal static class BusyHarbour
{
    private static readonly DateTimeOffset Start = At("2027-03-01 00:00");

    public static (HarbourState State, IReadOnlyList<DayCall> Calls) Create(int seed, int count)
    {
        var random = new Random(seed);
        var changed = Rules with
        {
            ValidFrom = Start.AddHours(random.Next(20, 40)),
            Transit = TimeSpan.FromMinutes(45),
            Turnaround = TimeSpan.FromMinutes(60),
        };
        var state = State with
        {
            Tides = [.. Enumerable.Range(-2, 28).Select(index => new TidePoint(Start.AddMinutes(index * 372), index % 2 == 0 ? 0.8m : 4.2m))],
            Rules = [Rules, changed],
        };
        state = state.ClosedDuring("2027-03-01 15:00", "2027-03-01 18:00");
        var fixedShip = NextShip(random);
        var slot = new VisitPlanner().Suggest(state, fixedShip);
        state = slot is null
            ? state
            : state with { PlannedStays = [new PlannedStay(fixedShip.CallId, slot.BerthCode, slot.Arrival, fixedShip.Stay)] };
        return (state, [.. Enumerable.Range(0, count).Select(_ => new DayCall(NextShip(random), random.Next(1, 6)))]);
    }

    private static Visit NextShip(Random random) => new(
        Guid.NewGuid(),
        random.Next(40, 160),
        random.Next(30, 75) / 10m,
        random.Next(4) == 0,
        Start.AddMinutes(random.Next(0, 48 * 60)),
        TimeSpan.FromMinutes(random.Next(120, 720)));
}
