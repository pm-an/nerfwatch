using System.Diagnostics;
using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private const int LeftOutMinutes = 4320;
    private static readonly DateTimeOffset Start = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly HarbourRules DeepRules = new(
        Start.AddYears(-1), 20m, 1m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    private readonly VisitPlanner _visitPlanner = new();
    private readonly DayPlanner _dayPlanner = new();

    [Test]
    public void No_calls_give_an_empty_plan() =>
        Assert.That(_dayPlanner.Plan(DeepHarbour(1), []), Is.Empty);

    [Test]
    public void A_free_harbour_takes_the_call_at_its_requested_arrival_with_its_own_stay()
    {
        var call = Call(1, hour: 5, stayHours: 4);

        var plan = _dayPlanner.Plan(DeepHarbour(1), [call]);

        Assert.That(plan, Is.EqualTo(new[] { new PlannedStay(call.Visit.CallId, "A", Start.AddHours(5), TimeSpan.FromHours(4)) }));
    }

    [Test]
    public void The_dearer_call_goes_first_even_when_it_asks_later()
    {
        var minor = Call(1, hour: 5, stayHours: 10, priority: 1);
        var major = Call(2, hour: 6, stayHours: 2, priority: 5);

        var plan = _dayPlanner.Plan(DeepHarbour(1), [minor, major]);

        Assert.That(ArrivalOf(plan, major), Is.EqualTo(Start.AddHours(6)));
        Assert.That(ArrivalOf(plan, minor), Is.EqualTo(Start.AddHours(10)), "the outbound and the inbound transit take an hour each");
    }

    [Test]
    public void A_call_that_fits_no_berth_is_left_out_and_the_others_are_planned()
    {
        var tooLong = Call(1, hour: 5, stayHours: 4, length: 500m);
        var fits = Call(2, hour: 5, stayHours: 4);

        var plan = _dayPlanner.Plan(DeepHarbour(1), [tooLong, fits]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { fits.Visit.CallId }));
    }

    [TestCase(48, true)]
    [TestCase(49, false)]
    public void A_call_waits_at_most_48_hours(int freeAfterHours, bool planned)
    {
        var closure = new Closure(Start, Start.AddHours(4 + freeAfterHours), "Dredging");
        var state = DeepHarbour(1) with { Closures = [closure] };

        var plan = _dayPlanner.Plan(state, [Call(1, hour: 5, stayHours: 4)]);

        Assert.That(plan, Has.Count.EqualTo(planned ? 1 : 0));
    }

    [Test]
    public void A_call_that_already_has_a_fixed_stay_gets_no_second_one()
    {
        var call = Call(1, hour: 5, stayHours: 4);
        var state = DeepHarbour(2) with
        {
            PlannedStays = [new PlannedStay(call.Visit.CallId, "A", Start.AddHours(9), call.Visit.Stay)],
        };

        Assert.That(_dayPlanner.Plan(state, [call]), Is.Empty);
    }

    [Test]
    public void The_longer_turnaround_counts_between_added_stays_under_different_rules()
    {
        var state = DeepHarbour(1) with
        {
            Rules = [DeepRules with { Turnaround = TimeSpan.FromHours(5) }, DeepRules with { ValidFrom = Start.AddHours(8) }],
        };
        var first = Call(1, hour: 5, stayHours: 4, priority: 5);
        var second = Call(2, hour: 9, stayHours: 4);

        var plan = _dayPlanner.Plan(state, [first, second]);

        Assert.That(ArrivalOf(plan, first), Is.EqualTo(Start.AddHours(5)));
        Assert.That(ArrivalOf(plan, second), Is.EqualTo(Start.AddHours(14)));
    }

    [TestCase(1)]
    [TestCase(2)]
    public void A_crowded_tidal_harbour_gets_a_valid_plan_much_cheaper_than_one_by_one(int seed)
    {
        var (state, calls) = CrowdedHarbour(seed, callCount: 25);

        var plan = _dayPlanner.Plan(state, calls);

        AssertValid(state, calls, plan);
        Assert.That(Cost(calls, plan), Is.LessThan(0.8 * Cost(calls, OneByOne(state, calls))));
    }

    [Test]
    public void The_largest_harbour_stays_within_ten_seconds_and_gives_the_same_plan_again()
    {
        var (state, calls) = CrowdedHarbour(seed: 4, callCount: 40);
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;

        var plan = _dayPlanner.Plan(state, calls);

        process.Refresh();
        Assert.That(process.TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
        Assert.That(new DayPlanner().Plan(state, calls), Is.EqualTo(plan));
    }

    private static HarbourState DeepHarbour(int berthCount) => new(
        [.. Enumerable.Range(0, berthCount).Select(index => new Berth(((char)('A' + index)).ToString(), 200m, 20m, true))],
        [new TidePoint(Start.AddDays(-2), 1m), new TidePoint(Start.AddDays(9), 1m)],
        [DeepRules],
        [],
        []);

    private static DayCall Call(int id, int hour, int stayHours, int priority = 1, decimal length = 80m) => new(
        new Visit(new Guid(id, 0, 0, new byte[8]), length, 6m, false, Start.AddHours(hour), TimeSpan.FromHours(stayHours)),
        priority);

    private static (HarbourState State, List<DayCall> Calls) CrowdedHarbour(int seed, int callCount)
    {
        var random = new Random(seed);
        var state = new HarbourState(
            [new Berth("A", 120m, 6.5m, true), new Berth("B", 90m, 5m, false), new Berth("C", 180m, 9m, true), new Berth("D", 120m, 7m, false)],
            [.. Enumerable.Range(-3, 28).Select(index => new TidePoint(Start.AddMinutes(372 * index), index % 2 == 0 ? 0.8m : 4.2m))],
            [
                new HarbourRules(Start.AddYears(-1), 5m, 1m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(40)),
                new HarbourRules(Start.AddHours(30), 5m, 1.2m, 0.3m, TimeSpan.FromMinutes(45), TimeSpan.FromMinutes(30)),
            ],
            [new Closure(Start.AddHours(20), Start.AddHours(23), "Dredging")],
            [new PlannedStay(new Guid(1000, 0, 0, new byte[8]), "C", Start.AddHours(7), TimeSpan.FromHours(3))]);
        var calls = Enumerable.Range(1, callCount).Select(id => new DayCall(
            new Visit(
                new Guid(id, 0, 0, new byte[8]),
                random.Next(50, 109),
                random.Next(35, 70) / 10m,
                random.Next(4) == 0,
                Start.AddMinutes(5 * random.Next(576)),
                TimeSpan.FromMinutes(5 * random.Next(24, 145))),
            random.Next(1, 6)));
        return (state, calls.ToList());
    }

    private static DateTimeOffset ArrivalOf(IReadOnlyList<PlannedStay> plan, DayCall call) =>
        plan.Single(stay => stay.CallId == call.Visit.CallId).Arrival;

    private void AssertValid(HarbourState state, List<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var planned = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var wait = stay.Arrival - visit.RequestedArrival;
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(wait, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(wait.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            Assert.That(_visitPlanner.Check(planned, visit, stay.BerthCode, stay.Arrival), Is.Empty);
        }
    }

    private List<PlannedStay> OneByOne(HarbourState state, List<DayCall> calls)
    {
        var plan = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            var current = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
            if (_visitPlanner.Suggest(current, visit) is { } slot)
            {
                plan.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return plan;
    }

    private static double Cost(List<DayCall> calls, IReadOnlyList<PlannedStay> plan) => calls.Sum(call =>
        call.Priority * (plan.SingleOrDefault(stay => stay.CallId == call.Visit.CallId) is { } stay
            ? (stay.Arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
}
