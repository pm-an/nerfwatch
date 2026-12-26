namespace SlackWater.Domain.Tests;

/// <summary>A busy two-day harbour with fixed stays, closures and a second version of the rules. The same seed gives the same harbour.</summary>
internal sealed class RandomHarbour
{
    private static readonly DateTimeOffset Start = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);
    private readonly Random _random;

    public RandomHarbour(int seed, int berthCount, int callCount)
    {
        _random = new Random(seed);
        var berths = Enumerable.Range(0, berthCount)
            .Select(index => new Berth($"{(char)('A' + index)}", 90 + (30 * index), 5.0m + index, index % 2 == 0))
            .ToList();
        State = new HarbourState(berths, Tides(), Rules(), Closures(), []);
        for (var index = 0; index < 3; index++)
        {
            State = WithSuggested(State, NextVisit());
        }

        Calls = [.. Enumerable.Range(0, callCount).Select(_ => new DayCall(NextVisit(), _random.Next(1, 6)))];
    }

    public HarbourState State { get; }

    public IReadOnlyList<DayCall> Calls { get; }

    public static HarbourState WithSuggested(HarbourState state, Visit visit) =>
        new VisitPlanner().Suggest(state, visit) is { } slot
            ? state with { PlannedStays = [.. state.PlannedStays, new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay)] }
            : state;

    private static List<TidePoint> Tides() =>
        [.. Enumerable.Range(0, 28).Select(index => new TidePoint(Start.AddHours(-12).AddMinutes(373 * index), index % 2 == 0 ? 4.2m : 0.8m))];

    private static List<HarbourRules> Rules() =>
    [
        new(Start.AddYears(-1), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60)),
        new(Start.AddHours(30), 4.8m, 1.1m, 0.4m, TimeSpan.FromMinutes(45), TimeSpan.FromMinutes(50)),
    ];

    private static List<Closure> Closures() =>
    [
        new(Start.AddHours(14), Start.AddHours(17), "Dredging"),
        new(Start.AddHours(40), Start.AddHours(42), "Regatta"),
    ];

    private Visit NextVisit() => new(
        new Guid(_random.Next(), 0, 0, new byte[8]),
        _random.Next(50, 110),
        _random.Next(35, 68) / 10m,
        _random.Next(4) == 0,
        Start.AddMinutes(_random.Next(0, 2880)),
        TimeSpan.FromMinutes(30 * _random.Next(4, 25)));
}
