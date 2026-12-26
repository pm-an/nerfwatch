namespace SlackWater.Domain.Tests;

/// <summary>Builds busy harbours of the size the day plan is meant for, the same one for the same seed.</summary>
internal sealed class HarbourGenerator(int seed)
{
    private static readonly DateTimeOffset Start = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);
    private readonly Random _random = new(seed);

    public (HarbourState State, List<DayCall> Calls) Create(int berthCount, int callCount)
    {
        var berths = Enumerable.Range(0, berthCount)
            .Select(index => new Berth($"B{index}", _random.Next(9, 20) * 10, 4.5m + (_random.Next(10) * 0.5m), index == 0 || _random.Next(2) == 0))
            .ToList();
        var state = new HarbourState(berths, Tides(), Rules(), [Closure(), Closure()], []);
        var planner = new VisitPlanner();
        for (var index = 0; index < 3; index++)
        {
            var visit = Visit(berths);
            if (planner.Suggest(state, visit) is { } slot)
            {
                state = state with { PlannedStays = [.. state.PlannedStays, new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay)] };
            }
        }

        return (state, [.. Enumerable.Range(0, callCount).Select(_ => new DayCall(Visit(berths), _random.Next(1, 6)))]);
    }

    private static List<TidePoint> Tides() =>
        [.. Enumerable.Range(0, 28).Select(index => new TidePoint(Start.AddHours(-24).AddMinutes(index * 370), index % 2 == 0 ? 0.8m : 4.2m))];

    private static List<HarbourRules> Rules() =>
    [
        new(Start.AddYears(-1), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60)),
        new(Start.AddHours(30), 4.8m, 1.2m, 0.4m, TimeSpan.FromMinutes(45), TimeSpan.FromMinutes(75)),
    ];

    private Closure Closure()
    {
        var from = Start.AddMinutes(_random.Next(60 * 12) * 5);
        return new Closure(from, from.AddMinutes(_random.Next(12, 72) * 5), "Dredging");
    }

    private Visit Visit(List<Berth> berths)
    {
        var id = new byte[16];
        _random.NextBytes(id);
        var berth = berths[_random.Next(berths.Count)];
        return new Visit(
            new Guid(id),
            Math.Floor(berth.Length * _random.Next(50, 90) / 100),
            Math.Min(3.5m + (_random.Next(30) * 0.1m), berth.Depth),
            berth.HasShorePower && _random.Next(3) == 0,
            Start.AddMinutes(_random.Next(48 * 60)),
            TimeSpan.FromMinutes(_random.Next(8, 49) * 15));
    }
}
