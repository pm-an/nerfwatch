using NUnit.Framework;
namespace SlackWater.Domain.Tests;

internal static class Harbours
{
    private const int LeftOutMinutes = 4320;
    private static readonly VisitPlanner VisitPlanner = new();

    public static HarbourRules SeedRules { get; } =
        new(At("2027-01-01 00:00"), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    public static HarbourState Seed { get; } = new(
        [new("A", 120, 6.5m, true), new("B", 90, 5.0m, false), new("C", 180, 9.0m, true)],
        Tides(("03-01 00:20", 0.6m), ("03-01 06:30", 4.4m), ("03-01 12:45", 0.8m), ("03-01 18:55", 4.2m), ("03-02 01:05", 0.7m),
            ("03-02 07:15", 4.3m), ("03-02 13:30", 0.9m), ("03-02 19:40", 4.1m), ("03-03 01:50", 0.8m), ("03-03 08:00", 4.2m),
            ("03-03 14:15", 1.0m), ("03-03 20:25", 4.0m), ("03-04 02:35", 0.9m)),
        [SeedRules],
        [],
        []);

    /// <summary>One berth and a channel that is always deep enough, so that only traffic limits a plan.</summary>
    public static HarbourState DeepSingleBerth { get; } = new(
        [new("A", 200, 20m, true)],
        Tides(("02-27 00:00", 1m), ("03-09 00:00", 1.1m)),
        [SeedRules with { ChannelDepth = 20m }],
        [],
        []);

    public static DateTimeOffset At(string time) => DateTimeOffset.Parse($"{time}Z", System.Globalization.CultureInfo.InvariantCulture);

    public static DayCall Call(string requested, double stayHours, int priority = 1, decimal draught = 4m) =>
        new(new Visit(Guid.NewGuid(), 80, draught, false, At(requested), TimeSpan.FromHours(stayHours)), priority);

    public static PlannedStay StayOf(DayCall call, string berth, string arrival) =>
        new(call.Visit.CallId, berth, At(arrival), call.Visit.Stay);

    /// <summary>A crowded harbour with fixed stays, closures and rules that change on the second day.</summary>
    public static (HarbourState State, IReadOnlyList<DayCall> Calls) Crowded(int seed, int callCount, int minuteStep)
    {
        var random = new Random(seed);
        var start = At("2027-03-01 00:00");
        TidePoint[] tides = [.. Enumerable.Range(-3, 28).Select(index => new TidePoint(start.AddMinutes(370 * index), index % 2 == 0 ? 0.8m : 4.3m))];
        var state = new HarbourState(
            [.. Seed.Berths, new("D", 100, 7.0m, true)],
            tides,
            [SeedRules, new(start.AddHours(30), 4.9m, 1.1m, 0.4m, TimeSpan.FromMinutes(45), TimeSpan.FromMinutes(40))],
            [new(start.AddHours(9), start.AddHours(11), "Dredging"), new(start.AddHours(40), start.AddHours(42), "Regatta")],
            []);
        var fixedStays = OneByOne(state, [.. Enumerable.Range(0, 3).Select(_ => RandomCall(random, start, minuteStep))]);
        return (state with { PlannedStays = fixedStays }, [.. Enumerable.Range(0, callCount).Select(_ => RandomCall(random, start, minuteStep))]);
    }

    /// <summary>The simple way to plan: each call in turn takes its suggested slot.</summary>
    public static IReadOnlyList<PlannedStay> OneByOne(HarbourState state, IEnumerable<DayCall> calls)
    {
        var added = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit))
        {
            if (VisitPlanner.Suggest(With(state, added), visit) is { } slot)
            {
                added.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return added;
    }

    public static double Cost(IEnumerable<DayCall> calls, IReadOnlyList<PlannedStay> plan) => calls.Sum(call =>
        call.Priority * (plan.SingleOrDefault(stay => stay.CallId == call.Visit.CallId) is { } stay
            ? (stay.Arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));

    public static void AssertAllowed(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var delay = stay.Arrival - visit.RequestedArrival;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
                Assert.That(VisitPlanner.Check(With(state, plan), visit, stay.BerthCode, stay.Arrival), Is.Empty);
            }
        }
    }

    private static HarbourState With(HarbourState state, IReadOnlyList<PlannedStay> added) =>
        state with { PlannedStays = [.. state.PlannedStays, .. added] };

    private static DayCall RandomCall(Random random, DateTimeOffset start, int minuteStep) => new(
        new Visit(
            new Guid(random.Next(), 0, 0, new byte[8]),
            random.Next(50, 110),
            random.Next(35, 75) / 10m,
            random.Next(4) == 0,
            start.AddMinutes(random.Next(48 * 60 / minuteStep) * minuteStep),
            TimeSpan.FromMinutes(random.Next(120 / minuteStep, 720 / minuteStep) * minuteStep)),
        random.Next(1, 6));

    private static IReadOnlyList<TidePoint> Tides(params (string Time, decimal Height)[] points) =>
        [.. points.Select(point => new TidePoint(At($"2027-{point.Time}"), point.Height))];
}
