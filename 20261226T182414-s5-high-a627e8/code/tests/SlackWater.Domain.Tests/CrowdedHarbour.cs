namespace SlackWater.Domain.Tests;

/// <summary>A repeatable harbour with more ships than it can take without waiting, closures, fixed stays and two versions of the rules.</summary>
internal sealed class CrowdedHarbour
{
    private const int CallCount = 40;
    private const int FixedCount = 3;
    private static readonly DateTimeOffset Start = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);
    private readonly VisitPlanner planner = new();
    private readonly Random random;

    public CrowdedHarbour(int seed)
    {
        random = new Random(seed);
        var empty = new HarbourState(
            [
                new Berth("A", 120, 6.5m, true), new Berth("B", 90, 5.0m, false), new Berth("C", 180, 9.0m, true),
                new Berth("D", 140, 7.5m, false), new Berth("E", 100, 5.5m, true), new Berth("F", 160, 8.0m, false),
            ],
            [.. Enumerable.Range(-3, 26).Select(index => new TidePoint(Start.AddMinutes(375 * index), index % 2 == 0 ? 0.8m : 4.2m))],
            [Rules(-24, 30, 30), Rules(30, 60, 45)],
            [new Closure(Start.AddHours(8), Start.AddHours(10), "Survey"), new Closure(Start.AddHours(40), Start.AddHours(43), "Wind")],
            []);
        State = Enumerable.Range(0, FixedCount).Aggregate(empty, (state, _) => AddAtSuggestedSlot(state, NextVisit()));
        Calls = [.. Enumerable.Range(0, CallCount).Select(_ => new DayCall(NextVisit(), random.Next(1, 6)))];
    }

    public HarbourState State { get; }

    public IReadOnlyList<DayCall> Calls { get; }

    public IReadOnlyList<PlannedStay> PlanOneByOne() =>
        [.. Calls.OrderBy(call => call.Visit.RequestedArrival)
            .Aggregate(State, (state, call) => AddAtSuggestedSlot(state, call.Visit))
            .PlannedStays.Skip(State.PlannedStays.Count)];

    public double CostOf(IReadOnlyList<PlannedStay> plan) => Calls.Sum(call => call.Priority * MinutesLost(call.Visit, plan));

    private static double MinutesLost(Visit visit, IReadOnlyList<PlannedStay> plan) =>
        plan.SingleOrDefault(stay => stay.CallId == visit.CallId) is { } planned
            ? (planned.Arrival - visit.RequestedArrival).TotalMinutes
            : 4320;

    private static HarbourRules Rules(int from, int turnaround, int transit) =>
        new(Start.AddHours(from), 5, 1, 0.3m, TimeSpan.FromMinutes(turnaround), TimeSpan.FromMinutes(transit));

    private HarbourState AddAtSuggestedSlot(HarbourState state, Visit visit) =>
        planner.Suggest(state, visit) is { } slot
            ? state with { PlannedStays = [.. state.PlannedStays, new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay)] }
            : state;

    private Visit NextVisit() => new(
        Guid.NewGuid(),
        random.Next(50, 160),
        random.Next(35, 80) / 10m,
        random.Next(4) == 0,
        Start.AddMinutes(random.Next(0, 2880)),
        TimeSpan.FromMinutes(30 * random.Next(4, 25)));
}
