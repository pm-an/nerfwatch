using System.Diagnostics;
using NUnit.Framework;

namespace SlackWater.Domain.Tests;

[Parallelizable(ParallelScope.Children)]
public sealed class DayPlannerTests
{
    private const int LeftOutMinutes = 4320;
    private static readonly DateTimeOffset Start = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly VisitPlanner VisitPlanner = new();
    private static readonly HarbourRules Rules = new(
        Start.AddMonths(-2), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    private static readonly HarbourState Seed = new(
        [new Berth("A", 120, 6.5m, true), new Berth("B", 90, 5.0m, false), new Berth("C", 180, 9.0m, true)],
        Tides(days: 7),
        [Rules],
        [],
        []);

    private static readonly HarbourState OneDeepBerth = Seed with
    {
        Berths = [new Berth("A", 200, 20, true)],
        Rules = [Rules with { ChannelDepth = 20 }],
    };

    [Test]
    public void No_calls_give_an_empty_plan() =>
        Assert.That(new DayPlanner().Plan(Seed, []), Is.Empty);

    [Test]
    public void A_single_call_gets_its_suggested_slot()
    {
        var call = Call(1, requestedHour: 10, stayHours: 3, draught: 6.4m);

        var plan = new DayPlanner().Plan(Seed, [call]);

        var suggestion = VisitPlanner.Suggest(Seed, call.Visit)!;
        Assert.That(plan, Is.EqualTo(new[] { new PlannedStay(call.Visit.CallId, suggestion.BerthCode, suggestion.Arrival, call.Visit.Stay) }));
    }

    [Test]
    public void A_call_that_never_fits_is_left_out_and_the_others_are_planned()
    {
        var tooLong = Call(1, requestedHour: 10, stayHours: 3, length: 170);
        var fits = Call(2, requestedHour: 10, stayHours: 3);

        var plan = new DayPlanner().Plan(Seed, [tooLong, fits]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { fits.Visit.CallId }));
    }

    [Test]
    public void An_arrival_exactly_48_hours_after_the_request_is_used()
    {
        var call = Call(1, requestedHour: 2, stayHours: 3);
        var closedUntilTheLastArrival = OneDeepBerth with { Closures = [new Closure(Start, Start.AddHours(49), "Dredging")] };

        var plan = new DayPlanner().Plan(closedUntilTheLastArrival, [call]);

        Assert.That(plan.Single().Arrival, Is.EqualTo(Start.AddHours(50)));
    }

    [Test]
    public void The_urgent_ship_goes_first_although_it_asked_later()
    {
        var patient = Call(1, requestedHour: 10, stayHours: 6, priority: 1);
        var urgent = Call(2, requestedHour: 11, stayHours: 6, priority: 5);

        var plan = new DayPlanner().Plan(OneDeepBerth, [patient, urgent]);

        Assert.That(ArrivalOf(plan, urgent), Is.EqualTo(Start.AddHours(11)));
        Assert.That(ArrivalOf(plan, patient), Is.EqualTo(Start.AddHours(19)));
    }

    [Test]
    public void Both_ships_keep_the_turnaround_of_their_own_rules()
    {
        var longTurnaround = Rules with { ValidFrom = Start, ChannelDepth = 20, Turnaround = TimeSpan.FromHours(5) };
        var shortTurnaround = longTurnaround with { ValidFrom = Start.AddHours(14), Turnaround = TimeSpan.FromMinutes(30) };
        var state = OneDeepBerth with { Rules = [longTurnaround, shortTurnaround] };
        var first = Call(1, requestedHour: 10, stayHours: 6, priority: 5);
        var second = Call(2, requestedHour: 15, stayHours: 6, priority: 1);

        var plan = new DayPlanner().Plan(state, [first, second]);

        Assert.That(ArrivalOf(plan, first), Is.EqualTo(Start.AddHours(10)));
        Assert.That(ArrivalOf(plan, second), Is.EqualTo(Start.AddHours(21)));
    }

    [Test]
    public void A_call_that_already_has_a_fixed_stay_is_not_planned_again()
    {
        var call = Call(1, requestedHour: 10, stayHours: 3);
        var state = OneDeepBerth with { PlannedStays = [new PlannedStay(call.Visit.CallId, "A", Start.AddHours(12), call.Visit.Stay)] };

        Assert.That(new DayPlanner().Plan(state, [call]), Is.Empty);
    }

    [TestCase(1)]
    [TestCase(2)]
    public void A_busy_harbour_gets_a_valid_plan_that_is_cheaper_than_one_by_one(int seed)
    {
        var (state, calls) = BusyHarbour(seed, callCount: 30);

        var plan = new DayPlanner().Plan(state, calls);

        AssertValid(state, calls, plan);
        Assert.That(Cost(calls, plan), Is.LessThan(0.9 * Cost(calls, OneByOne(state, calls))));
    }

    [Test]
    public void The_same_input_gives_the_same_plan()
    {
        var (state, calls) = BusyHarbour(seed: 3, callCount: 18);

        Assert.That(new DayPlanner().Plan(state, calls), Is.EqualTo(new DayPlanner().Plan(state, calls)));
    }

    [Test]
    [NonParallelizable]
    public void The_largest_harbour_stays_within_ten_seconds_of_processor_time()
    {
        var (state, calls) = BusyHarbour(seed: 4, callCount: 40);
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;

        new DayPlanner().Plan(state, calls);

        process.Refresh();
        Assert.That(process.TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    private static DayCall Call(
        int id, double requestedHour, double stayHours, int priority = 1, decimal length = 80, decimal draught = 4, bool power = false) =>
        new(new Visit(new Guid(id, 0, 0, new byte[8]), length, draught, power, Start.AddHours(requestedHour), TimeSpan.FromHours(stayHours)), priority);

    private static List<TidePoint> Tides(int days) =>
        [.. Enumerable.Range(-2, days * 4).Select(index => new TidePoint(Start.AddMinutes(20 + (index * 370)), index % 2 == 0 ? 0.6m : 4.4m))];

    private static (HarbourState State, List<DayCall> Calls) BusyHarbour(int seed, int callCount)
    {
        var random = new Random(seed);
        var state = Seed with
        {
            Berths = [.. Seed.Berths, new Berth("D", 150, 7.0m, false), new Berth("E", 100, 5.5m, true), new Berth("F", 200, 8.0m, true)],
            Rules = [Rules, Rules with { ValidFrom = Start.AddHours(30), Turnaround = TimeSpan.FromMinutes(45), Transit = TimeSpan.FromMinutes(50) }],
            Closures = [new Closure(Start.AddHours(20), Start.AddHours(23), "Dredging")],
            PlannedStays =
            [
                new PlannedStay(Guid.NewGuid(), "A", Start.AddHours(7), TimeSpan.FromHours(10)),
                new PlannedStay(Guid.NewGuid(), "C", Start.AddHours(31), TimeSpan.FromHours(12)),
            ],
        };
        var calls = Enumerable.Range(1, callCount).Select(id => Call(
            id,
            random.Next(48 * 12) / 12.0,
            random.Next(4, 25) / 2.0,
            random.Next(1, 6),
            random.Next(50, 180),
            random.Next(30, 75) / 10m,
            random.Next(3) == 0));
        return (state, [.. calls]);
    }

    private static DateTimeOffset ArrivalOf(IEnumerable<PlannedStay> plan, DayCall call) =>
        plan.Single(stay => stay.CallId == call.Visit.CallId).Arrival;

    private static List<PlannedStay> OneByOne(HarbourState state, List<DayCall> calls)
    {
        var added = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            if (VisitPlanner.Suggest(state with { PlannedStays = [.. state.PlannedStays, .. added] }, visit) is { } slot)
            {
                added.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return added;
    }

    private static double Cost(List<DayCall> calls, IReadOnlyList<PlannedStay> plan) =>
        calls.Sum(call => call.Priority * (plan.SingleOrDefault(stay => stay.CallId == call.Visit.CallId) is { } stay
            ? (stay.Arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));

    private static void AssertValid(HarbourState state, List<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var complete = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var wait = stay.Arrival - visit.RequestedArrival;
            Assert.That(VisitPlanner.Check(complete, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(wait, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(wait.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
        }
    }
}
