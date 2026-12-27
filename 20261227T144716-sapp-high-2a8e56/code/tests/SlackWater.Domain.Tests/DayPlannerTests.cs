using System.Diagnostics;
using NUnit.Framework;
using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private const int LeftOutMinutes = 4320;

    private readonly DayPlanner _planner = new();
    private readonly VisitPlanner _rules = new();

    [Test]
    public void No_calls_give_no_stays() => Assert.That(_planner.Plan(State, []), Is.Empty);

    [Test]
    public void One_call_gets_the_earliest_place_that_fits()
    {
        var ship = Ship("2027-03-01 10:00", 3);

        var stay = _planner.Plan(State, [new DayCall(ship, 1)]).Single();

        Assert.Multiple(() =>
        {
            Assert.That(stay.CallId, Is.EqualTo(ship.CallId));
            Assert.That(stay.Arrival, Is.EqualTo(At("2027-03-01 16:45")));
            Assert.That(stay.Stay, Is.EqualTo(ship.Stay));
        });
    }

    [Test]
    public void A_call_without_any_place_is_left_out_and_the_others_are_planned()
    {
        var tooLong = Ship("2027-03-01 08:00", 3, length: 500);
        var fits = Ship("2027-03-01 08:00", 3);

        var stays = _planner.Plan(State, [new DayCall(tooLong, 5), new DayCall(fits, 1)]);

        Assert.That(stays.Select(stay => stay.CallId), Is.EqualTo(new[] { fits.CallId }));
    }

    [Test]
    public void An_urgent_call_goes_before_one_that_asked_earlier()
    {
        var early = Ship("2027-03-01 07:55", 2, draught: 3);
        var urgent = Ship("2027-03-01 08:00", 2, draught: 3);

        var stays = _planner.Plan(State, [new DayCall(early, 1), new DayCall(urgent, 5)]);

        Assert.That(stays.Single(stay => stay.CallId == urgent.CallId).Arrival, Is.EqualTo(urgent.RequestedArrival));
    }

    [Test]
    public void Requests_off_the_five_minute_grid_keep_whole_steps_and_all_rules()
    {
        DayCall[] calls = [.. Enumerable.Range(0, 8).Select(index =>
            new DayCall(Ship("2027-03-01 06:00", 2, draught: 4) with { RequestedArrival = At("2027-03-01 06:00").AddSeconds(97 * index) }, 2))];

        AssertKeepsLimits(State, calls, _planner.Plan(State, calls));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void A_busy_harbour_gets_a_valid_plan_that_beats_placing_ships_one_by_one(int seed)
    {
        var (state, calls) = BusyHarbour(seed);

        var before = Process.GetCurrentProcess().TotalProcessorTime;
        var stays = _planner.Plan(state, calls);
        var spent = Process.GetCurrentProcess().TotalProcessorTime - before;

        AssertKeepsLimits(state, calls, stays);
        Assert.Multiple(() =>
        {
            Assert.That(Cost(calls, stays), Is.LessThan(Cost(calls, OneByOne(state, calls))));
            Assert.That(spent, Is.LessThan(TimeSpan.FromSeconds(10)));
        });
    }

    [Test]
    public void The_same_harbour_gets_the_same_plan()
    {
        var (state, calls) = BusyHarbour(4);
        var few = calls.Take(12).ToArray();

        Assert.That(_planner.Plan(state, few), Is.EqualTo(new DayPlanner().Plan(state, few)));
    }

    private void AssertKeepsLimits(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var full = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
        var visits = calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);
        Assert.Multiple(() =>
        {
            Assert.That(stays, Is.Not.Empty);
            Assert.That(stays.Select(stay => stay.CallId), Is.Unique);
            foreach (var stay in stays)
            {
                var visit = visits[stay.CallId];
                var wait = stay.Arrival - visit.RequestedArrival;
                Assert.That(wait, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(wait.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(_rules.Check(full, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            }
        });
    }

    private List<PlannedStay> OneByOne(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var stays = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            var current = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
            if (_rules.Suggest(current, visit) is { } slot)
            {
                stays.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return stays;
    }

    private static double Cost(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays) => calls.Sum(call =>
    {
        var stay = stays.SingleOrDefault(stay => stay.CallId == call.Visit.CallId);
        return call.Priority * (stay is null ? LeftOutMinutes : (stay.Arrival - call.Visit.RequestedArrival).TotalMinutes);
    });

    private static (HarbourState State, IReadOnlyList<DayCall> Calls) BusyHarbour(int seed)
    {
        var random = new Random(seed);
        var start = At("2027-03-01 00:00");
        var state = State with
        {
            Berths = [.. State.Berths, new("D", 150, 7.5m, true)],
            Tides = [.. Enumerable.Range(0, 24).Select(index => new TidePoint(start.AddMinutes(-240 + (370 * index)), index % 2 == 0 ? 0.8m : 4.2m))],
            Rules = [Rules, Rules with { ValidFrom = start.AddHours(30), Transit = TimeSpan.FromMinutes(45), Turnaround = TimeSpan.FromMinutes(45) }],
            Closures = [new(start.AddHours(20), start.AddHours(23), "Dredging")],
            PlannedStays = [Stay("A", "2027-03-01 09:00", 6), Stay("C", "2027-03-02 08:00", 10)],
        };
        var calls = Enumerable.Range(0, 24).Select(_ => new DayCall(
            new Visit(
                Guid.NewGuid(),
                random.Next(40, 130),
                3 + (random.Next(0, 38) * 0.1m),
                random.Next(4) == 0,
                start.AddMinutes(5 * random.Next(0, 576)),
                TimeSpan.FromMinutes(30 * random.Next(4, 25))),
            random.Next(1, 6)));
        return (state, [.. calls]);
    }
}
