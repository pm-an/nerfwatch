using System.Diagnostics;
using NUnit.Framework;

namespace SlackWater.Domain.Tests;

[Parallelizable(ParallelScope.All)]
public sealed class DayPlannerTests
{
    private const int LeftOutMinutes = 4_320;
    private static readonly DateTimeOffset Day = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly HarbourRules SeedRules =
        new(Day.AddMonths(-2), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    private static readonly Berth BerthA = new("A", 120, 6.5m, true);
    private static readonly Berth BerthB = new("B", 90, 5.0m, false);
    private static readonly Berth BerthC = new("C", 180, 9.0m, true);

    [Test]
    public void A_single_call_gets_the_suggested_arrival()
    {
        var call = Call(1, At(10), 3, draught: 6.4m);

        var plan = Plan(Harbour(), call);

        Assert.That(plan, Is.EqualTo(new[] { new PlannedStay(call.Visit.CallId, "B", At(16, 40), TimeSpan.FromHours(3)) }));
    }

    [Test]
    public void No_calls_give_an_empty_plan() => Assert.That(Plan(Harbour()), Is.Empty);

    [Test]
    public void A_call_without_a_valid_slot_is_left_out_and_the_rest_is_planned()
    {
        var tooLong = Call(1, At(8), 3, length: 170);
        var fits = Call(2, At(8), 3);

        var plan = Plan(Harbour(), tooLong, fits);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { fits.Visit.CallId }));
    }

    [Test]
    public void The_urgent_call_goes_first_even_when_it_asks_later()
    {
        var early = Call(1, At(8), 10, priority: 1);
        var urgent = Call(2, At(8, 30), 2, priority: 5);
        var state = Harbour() with { Berths = [BerthC] };

        var plan = Plan(state, early, urgent);

        // The next ship needs the turnaround and two transits between the stays.
        Assert.That(plan.Single(stay => stay.CallId == urgent.Visit.CallId).Arrival, Is.EqualTo(At(8, 30)));
        Assert.That(plan.Single(stay => stay.CallId == early.Visit.CallId).Arrival, Is.EqualTo(At(12, 30)));
    }

    [Test]
    public void A_call_is_left_out_when_that_is_cheaper_for_the_harbour()
    {
        var blocker = Call(1, At(8), 60, priority: 1);
        var urgent = Enumerable.Range(2, 3).Select(id => Call(id, At(9 + (6 * (id - 2))), 3, priority: 5)).ToArray();
        var state = Harbour() with { Berths = [BerthC], Closures = [new Closure(At(25), At(66), "Dredging")] };

        var plan = Plan(state, [blocker, .. urgent]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EquivalentTo(urgent.Select(call => call.Visit.CallId)));
    }

    [TestCase(48 * 60, true)]
    [TestCase((48 * 60) + 5, false)]
    public void The_arrival_is_at_most_48_hours_late(int opensAfterMinutes, bool planned)
    {
        var opens = At(8) + TimeSpan.FromMinutes(opensAfterMinutes) - SeedRules.Transit;
        var state = Harbour() with { Closures = [new Closure(At(0), opens, "Ice")] };

        Assert.That(Plan(state, Call(1, At(8), 3)), Has.Count.EqualTo(planned ? 1 : 0));
    }

    [Test]
    public void The_longer_turnaround_counts_between_two_added_stays_under_different_rules()
    {
        var state = Harbour() with
        {
            Berths = [BerthC],
            Rules = [SeedRules with { Turnaround = TimeSpan.FromHours(5) }, SeedRules with { ValidFrom = At(12) }],
        };
        var first = Call(1, At(8), 3, priority: 5);
        var second = Call(2, At(12), 3, priority: 1);

        var plan = Plan(state, first, second);

        Assert.That(plan.Single(stay => stay.CallId == second.Visit.CallId).Arrival, Is.EqualTo(At(16)));
    }

    [Test]
    public void A_call_that_already_has_a_fixed_stay_is_not_planned_again()
    {
        var call = Call(1, At(8), 3);
        var state = Harbour() with { PlannedStays = [new PlannedStay(call.Visit.CallId, "C", At(8), call.Visit.Stay)] };

        Assert.That(Plan(state, call), Is.Empty);
    }

    [Test]
    public void A_repeated_call_is_planned_once()
    {
        var call = Call(1, At(8), 3);

        Assert.That(Plan(Harbour(), call, call), Has.Count.EqualTo(1));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void A_busy_harbour_gets_a_valid_plan_that_beats_placing_calls_one_by_one(int seed)
    {
        var (state, calls) = BusyHarbour(seed);

        var plan = Plan(state, calls);

        AssertValid(state, calls, plan);
        Assert.That(CostOf(calls, plan), Is.LessThan(CostOf(calls, OneByOne(state, calls))));
    }

    [Test]
    public void The_same_input_gives_the_same_plan()
    {
        var (state, calls) = BusyHarbour(4);

        Assert.That(Plan(state, calls), Is.EqualTo(Plan(state, calls)));
    }

    [Test]
    [NonParallelizable]
    public void The_largest_harbour_stays_within_the_processor_limit()
    {
        var (state, calls) = BusyHarbour(5, berthCount: 6, callCount: 40, deepest: 45);
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;

        Plan(state, calls);

        process.Refresh();
        Assert.That(process.TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    private static IReadOnlyList<PlannedStay> Plan(HarbourState state, params DayCall[] calls) => new DayPlanner().Plan(state, calls);

    private static DateTimeOffset At(int hour, int minute = 0) => Day.AddHours(hour).AddMinutes(minute);

    private static DayCall Call(
        int id, DateTimeOffset requested, int stayHours, int priority = 1, decimal length = 80, decimal draught = 3.0m) =>
        new(new Visit(new Guid(id, 0, 0, new byte[8]), length, draught, false, requested, TimeSpan.FromHours(stayHours)), priority);

    private static HarbourState Harbour() => new([BerthA, BerthB, BerthC], Tides(), [SeedRules], [], []);

    private static List<TidePoint> Tides() =>
        [.. Enumerable.Range(-3, 26).Select(index =>
            new TidePoint(At(0, 20).AddMinutes(370 * index), index % 2 == 0 ? 0.6m : 4.4m))];

    private static (HarbourState State, DayCall[] Calls) BusyHarbour(int seed, int berthCount = 4, int callCount = 28, int deepest = 75)
    {
        var random = new Random(seed);
        var berths = Enumerable.Range(0, berthCount)
            .Select(index => new Berth($"{(char)('A' + index)}", 100 + (20 * index), 5.0m + index, index % 2 == 0));
        var state = Harbour() with
        {
            Berths = [.. berths],
            Rules = [SeedRules, SeedRules with { ValidFrom = At(30), Turnaround = TimeSpan.FromMinutes(45), Transit = TimeSpan.FromMinutes(45) }],
            Closures = [new Closure(At(20), At(22), "Regatta")],
            PlannedStays = [new PlannedStay(new Guid(1_000, 0, 0, new byte[8]), "A", At(7), TimeSpan.FromHours(11))],
        };
        var calls = Enumerable.Range(1, callCount).Select(id => Call(
            id,
            At(0, 5 * random.Next(576)),
            random.Next(2, 13),
            random.Next(1, 6),
            random.Next(50, 120),
            random.Next(35, deepest) / 10m));
        return (state, [.. calls]);
    }

    private static List<PlannedStay> OneByOne(HarbourState state, DayCall[] calls)
    {
        var added = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            var current = state with { PlannedStays = [.. state.PlannedStays, .. added] };
            if (new VisitPlanner().Suggest(current, visit) is { } slot)
            {
                added.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return added;
    }

    private static void AssertValid(HarbourState state, DayCall[] calls, IReadOnlyList<PlannedStay> plan)
    {
        var full = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var delay = stay.Arrival - visit.RequestedArrival;
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            Assert.That(new VisitPlanner().Check(full, visit, stay.BerthCode, stay.Arrival), Is.Empty);
        }
    }

    private static double CostOf(DayCall[] calls, IReadOnlyList<PlannedStay> plan) =>
        calls.Sum(call => call.Priority * (plan.SingleOrDefault(stay => stay.CallId == call.Visit.CallId) is { } stay
            ? (stay.Arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
}
