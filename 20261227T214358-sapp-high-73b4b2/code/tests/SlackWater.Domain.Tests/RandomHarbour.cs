namespace SlackWater.Domain.Tests;

/// <summary>Harbours of the size the day plan is judged on, the same for the same seed.</summary>
internal static class RandomHarbour
{
    private static readonly DateTimeOffset Start = Seed.At("2027-03-01 00:00");

    public static (HarbourState State, IReadOnlyList<DayCall> Calls) Of(int seed, int berthCount, int callCount)
    {
        var random = new Random(seed);
        var berths = Enumerable.Range(0, berthCount)
            .Select(index => new Berth($"{(char)('A' + index)}", 90 + (random.Next(10) * 10), 5m + (random.Next(9) / 2m), index % 2 == 0))
            .ToArray();
        var rules = new[] { Seed.Rules, Seed.Rules with { ValidFrom = Start.AddHours(30), Transit = TimeSpan.FromMinutes(45) } };
        var closures = new[] { new Closure(Start.AddHours(20), Start.AddHours(23), "Survey") };
        var state = new HarbourState(berths, Tides(random), rules, closures, []);
        var calls = Enumerable.Range(1, callCount).Select(number => Call(random, number)).ToArray();
        return (WithFixedStays(state, random), calls);
    }

    private static List<TidePoint> Tides(Random random)
    {
        var tides = new List<TidePoint>();
        var high = false;
        for (var at = Start.AddDays(-1); at < Start.AddDays(9); at = at.AddMinutes(360 + random.Next(30)))
        {
            tides.Add(new TidePoint(at, (high ? 3.8m : 0.5m) + (random.Next(8) / 10m)));
            high = !high;
        }

        return tides;
    }

    private static DayCall Call(Random random, int number)
    {
        var requested = Start.AddMinutes(random.Next(48 * 12) * 5);
        var stay = TimeSpan.FromMinutes(random.Next(24, 145) * 5);
        var visit = new Visit(Seed.Id(number), 50 + random.Next(90), 3.5m + (random.Next(35) / 10m), random.Next(5) == 0, requested, stay);
        return new DayCall(visit, 1 + random.Next(5));
    }

    private static HarbourState WithFixedStays(HarbourState state, Random random)
    {
        var planner = new VisitPlanner();
        var stays = new List<PlannedStay>();
        for (var number = 1000; number < 1003; number++)
        {
            var visit = Call(random, number).Visit with { Draught = 4m, VesselLength = 60m, NeedsShorePower = false };
            var slot = planner.Suggest(state with { PlannedStays = stays }, visit);
            if (slot is not null)
            {
                stays.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return state with { PlannedStays = stays };
    }
}
