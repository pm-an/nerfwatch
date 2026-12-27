namespace SlackWater.Domain.Tests;

/// <summary>Makes busy harbours like the ones a day plan is for. The same seed gives the same harbour.</summary>
internal sealed class RandomHarbour
{
    private static readonly DateTimeOffset Start = SeedHarbour.At("2027-03-01 00:00");

    private readonly Random _random;

    public RandomHarbour(int seed, int callCount)
    {
        _random = new Random(seed);
        State = AddFixedStays(new HarbourState(Berths(), Tides(), Rules(), Closures(), []));
        Calls = [.. Enumerable.Range(0, callCount).Select(_ => new DayCall(NextVisit(), _random.Next(1, 6)))];
    }

    public HarbourState State { get; }

    public IReadOnlyList<DayCall> Calls { get; }

    private Berth[] Berths() =>
    [
        new Berth("A", 190, 9, true),
        .. Enumerable.Range(1, _random.Next(2, 6)).Select(i =>
            new Berth(((char)('A' + i)).ToString(), _random.Next(8, 20) * 10, _random.Next(9, 19) * 0.5m, _random.Next(2) == 0)),
    ];

    private static TidePoint[] Tides() =>
        [.. Enumerable.Range(0, 34).Select(i => new TidePoint(Start.AddHours(-12).AddMinutes(i * 373), i % 2 == 0 ? 0.8m : 4.2m))];

    private static HarbourRules[] Rules() =>
    [
        SeedHarbour.Rules,
        SeedHarbour.Rules with
        {
            ValidFrom = Start.AddHours(30), UnderKeelClearance = 1.2m, Turnaround = TimeSpan.FromMinutes(45), Transit = TimeSpan.FromMinutes(40),
        },
    ];

    private Closure[] Closures()
    {
        var from = Start.AddMinutes(_random.Next(0, 200) * 15);
        return [new Closure(from, from.AddHours(3), "Dredging")];
    }

    private HarbourState AddFixedStays(HarbourState state)
    {
        for (var i = 0; i < 3; i++)
        {
            var visit = NextVisit();
            if (new VisitPlanner().Suggest(state, visit) is { } slot)
            {
                state = state.WithStays([new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay)]);
            }
        }

        return state;
    }

    private Visit NextVisit()
    {
        var id = new byte[16];
        _random.NextBytes(id);
        return new Visit(
            new Guid(id),
            _random.Next(50, 170),
            _random.Next(30, 75) * 0.1m,
            _random.Next(4) == 0,
            Start.AddMinutes(_random.Next(0, 48 * 60)),
            TimeSpan.FromMinutes(_random.Next(8, 49) * 15));
    }
}
