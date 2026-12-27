namespace SlackWater.Domain.Tests;

/// <summary>A harbour made up from a number: the same number always gives the same harbour.</summary>
internal sealed class GeneratedHarbour
{
    private static readonly DateTimeOffset _start = Harbours.Utc("2027-03-01 00:00");

    private readonly Random _random;
    private readonly int _minuteGrid;

    public GeneratedHarbour(int seed, int calls, int minuteGrid)
    {
        _random = new Random(seed);
        _minuteGrid = minuteGrid;
        State = new HarbourState(
            [Harbours.A, Harbours.B, Harbours.C, new Berth("D", 150, 7.5m, false)],
            Tides(),
            [
                Harbours.Rules,
                Harbours.Rules with { ValidFrom = _start.AddHours(30), Turnaround = TimeSpan.FromMinutes(45), Transit = TimeSpan.FromMinutes(75) },
            ],
            [new Closure(_start.AddHours(20), _start.AddHours(23), "Works")],
            []);
        State = State with { PlannedStays = PlaceOneByOne([.. Enumerable.Range(0, 3).Select(_ => NextCall())]) };
        Calls = [.. Enumerable.Range(0, calls).Select(_ => NextCall())];
    }

    public HarbourState State { get; }

    public IReadOnlyList<DayCall> Calls { get; }

    /// <summary>The plan of a planner who takes the calls in order of request, each at its suggested slot.</summary>
    public IReadOnlyList<PlannedStay> PlaceOneByOne(IReadOnlyList<DayCall> calls)
    {
        var planner = new VisitPlanner();
        var stays = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            var state = State with { PlannedStays = [.. State.PlannedStays, .. stays] };
            if (planner.Suggest(state, visit) is { } slot)
            {
                stays.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return stays;
    }

    private static List<TidePoint> Tides()
    {
        var points = new List<TidePoint>();
        for (var i = 0; i < 28; i++)
        {
            points.Add(new TidePoint(_start.AddHours(-24).AddMinutes(i * 372), i % 2 == 0 ? 0.8m : 4.3m));
        }

        return points;
    }

    private DayCall NextCall()
    {
        var id = new byte[16];
        _random.NextBytes(id);
        var visit = new Visit(
            new Guid(id),
            _random.Next(50, 130),
            _random.Next(35, 75) / 10m,
            _random.Next(4) == 0,
            _start.AddMinutes(_random.Next(48 * 60 / _minuteGrid) * _minuteGrid),
            TimeSpan.FromMinutes(_random.Next(120 / _minuteGrid, 720 / _minuteGrid) * _minuteGrid));
        return new DayCall(visit, _random.Next(1, 6));
    }
}
