using System.Diagnostics;
using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private readonly DayPlanner _planner = new();
    private readonly VisitPlanner _visits = new();

    [Test]
    public void Without_calls_there_is_nothing_to_add() => Assert.That(_planner.Plan(State, []), Is.Empty);

    [Test]
    public void One_call_waits_no_longer_than_in_its_suggested_slot()
    {
        var visit = Visit("2027-03-01 10:00", draught: 6.4m);

        var stay = _planner.Plan(State, [new DayCall(visit, 1)]).Single();

        Assert.That((stay.CallId, stay.Arrival, stay.Stay), Is.EqualTo((visit.CallId, At("2027-03-01 16:45"), visit.Stay)));
    }

    [Test]
    public void A_call_that_never_fits_is_left_out_and_does_not_disturb_the_others()
    {
        var fits = Visit("2027-03-01 10:00");
        var tooLong = Visit("2027-03-01 10:00", length: 500);
        var tooLate = Visit("2027-03-01 10:00") with { RequestedArrival = DateTimeOffset.MaxValue };

        var plan = _planner.Plan(State, [new DayCall(tooLong, 5), new DayCall(fits, 1), new DayCall(tooLate, 5)]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { fits.CallId }));
    }

    [Test]
    public void The_more_urgent_ship_goes_first()
    {
        var first = Visit("2027-03-01 10:00");
        var urgent = Visit("2027-03-01 10:05");

        var plan = _planner.Plan(State, [new DayCall(first, 1), new DayCall(urgent, 5)]);

        Assert.That(plan.Single(stay => stay.CallId == urgent.CallId).Arrival, Is.EqualTo(At("2027-03-01 10:05")));
        Assert.That(DayPlanCost.Of([new DayCall(first, 1), new DayCall(urgent, 5)], plan), Is.EqualTo(65));
    }

    [TestCase(1, 18)]
    [TestCase(2, 29)]
    [TestCase(3, 40)]
    public void A_busy_harbour_gets_a_valid_plan_that_beats_placing_ships_one_by_one(int seed, int callCount)
    {
        var harbour = new RandomHarbour(seed, callCount);
        var before = Process.GetCurrentProcess().TotalProcessorTime;

        var plan = _planner.Plan(harbour.State, harbour.Calls);

        var processorTime = Process.GetCurrentProcess().TotalProcessorTime - before;
        Assert.Multiple(() =>
        {
            Assert.That(processorTime, Is.LessThan(TimeSpan.FromSeconds(10)));
            Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
            Assert.That(plan.SelectMany(stay => BrokenRules(harbour, plan, stay)), Is.Empty);
            Assert.That(plan.Select(stay => WaitOf(harbour, stay)), Has.All.InRange(0, 48 * 60).And.All.Matches<double>(wait => wait % 5 == 0));
            Assert.That(DayPlanCost.Of(harbour.Calls, plan), Is.LessThan(DayPlanCost.Of(harbour.Calls, PlaceOneByOne(harbour))));
        });
    }

    [Test]
    public void The_same_input_gives_the_same_plan()
    {
        var harbour = new RandomHarbour(4, 12);

        Assert.That(_planner.Plan(harbour.State, harbour.Calls), Is.EqualTo(new DayPlanner().Plan(harbour.State, harbour.Calls)));
    }

    [Test]
    public void A_small_harbour_gets_the_cheapest_plan_there_is()
    {
        var state = State with { Berths = [new Berth("A", 120, 6.5m, true)] };
        DayCall[] calls =
        [
            new(Visit("2027-03-01 08:00", hours: 6), 1),
            new(Visit("2027-03-01 09:00", hours: 2), 3),
            new(Visit("2027-03-01 09:30", hours: 4), 2),
        ];

        Assert.That(DayPlanCost.Of(calls, _planner.Plan(state, calls)), Is.EqualTo(CheapestOrder(state, calls)));
    }

    /// <summary>With one berth a plan is an order of ships, so trying every order finds the cheapest plan.</summary>
    private int CheapestOrder(HarbourState state, DayCall[] calls)
    {
        int[][] orders = [[0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]];
        return orders.Min(order =>
        {
            var free = At("2027-03-01 00:00");
            return order.Sum(index =>
            {
                var (visit, priority) = calls[index];
                var arrival = visit.RequestedArrival > free ? visit.RequestedArrival : free;
                Assert.That(_visits.Check(state, visit, "A", arrival), Is.Empty);
                free = arrival + visit.Stay + (2 * Rules.Transit);
                return priority * (int)(arrival - visit.RequestedArrival).TotalMinutes;
            });
        });
    }

    private IReadOnlyList<string> BrokenRules(RandomHarbour harbour, IReadOnlyList<PlannedStay> plan, PlannedStay stay) =>
        _visits.Check(harbour.State.WithStays(plan), CallOf(harbour, stay).Visit, stay.BerthCode, stay.Arrival);

    private static double WaitOf(RandomHarbour harbour, PlannedStay stay) =>
        (stay.Arrival - CallOf(harbour, stay).Visit.RequestedArrival).TotalMinutes;

    private static DayCall CallOf(RandomHarbour harbour, PlannedStay stay) =>
        harbour.Calls.Single(call => call.Visit.CallId == stay.CallId);

    private List<PlannedStay> PlaceOneByOne(RandomHarbour harbour)
    {
        var stays = new List<PlannedStay>();
        foreach (var (visit, _) in harbour.Calls.OrderBy(call => call.Visit.RequestedArrival))
        {
            if (_visits.Suggest(harbour.State.WithStays(stays), visit) is { } slot)
            {
                stays.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return stays;
    }
}
