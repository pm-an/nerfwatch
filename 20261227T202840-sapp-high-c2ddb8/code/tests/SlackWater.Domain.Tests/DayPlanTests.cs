using System.Diagnostics;
using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

internal sealed class DayPlanTests
{
    private readonly DayPlanner planner = new();
    private readonly VisitPlanner rules = new();

    [Test]
    public void Without_calls_there_is_nothing_to_add() =>
        Assert.That(planner.Plan(State, []), Is.Empty);

    [Test]
    public void A_ship_that_fits_at_once_arrives_when_it_asked()
    {
        var ship = Ship();

        var stay = planner.Plan(State, [new DayCall(ship, 1)]).Single();

        Assert.That((stay.CallId, stay.Arrival, stay.Stay), Is.EqualTo((ship.CallId, ship.RequestedArrival, ship.Stay)));
    }

    [Test]
    public void The_ship_with_the_highest_priority_goes_first()
    {
        var often = new DayCall(Ship(), 1);
        var urgent = new DayCall(Ship(), 5);

        var stays = planner.Plan(State, [often, urgent]);

        // The other ship follows as soon as the channel is free again.
        Assert.That(ArrivalOf(stays, urgent), Is.EqualTo(At("2027-03-01 08:00")));
        Assert.That(ArrivalOf(stays, often), Is.EqualTo(At("2027-03-01 09:00")));
        Assert.That(DayPlanCost.Of([often, urgent], stays), Is.EqualTo(60));
    }

    [Test]
    public void A_ship_that_cannot_fit_is_left_out_at_its_price()
    {
        var fits = new DayCall(Ship(), 1);
        var tooDeep = new DayCall(Ship(draught: 20), 2);

        var stays = planner.Plan(State, [tooDeep, fits]);

        Assert.That(stays.Single().CallId, Is.EqualTo(fits.Visit.CallId));
        Assert.That(DayPlanCost.Of([tooDeep, fits], stays), Is.EqualTo(2 * 4320));
    }

    [Test]
    public void It_beats_planning_one_by_one_when_an_early_ship_is_in_the_way()
    {
        // Only berth A has power and room. The first ship asks a little earlier, but would keep it for twelve hours.
        var state = State with { Berths = [State.Berths[0]] };
        var slow = new DayCall(Ship("2027-03-01 07:55", 12, power: true), 1);
        var quick = new DayCall(Ship("2027-03-01 08:00", 2, power: true), 5);

        var stays = planner.Plan(state, [slow, quick]);

        Assert.That(ArrivalOf(stays, quick), Is.EqualTo(quick.Visit.RequestedArrival));
        Assert.That(DayPlanCost.Of([slow, quick], stays), Is.LessThan(DayPlanCost.Of([slow, quick], OneByOne(state, [slow, quick]))));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void A_busy_harbour_gets_a_valid_and_cheaper_plan(int seed)
    {
        var (state, calls) = BusyHarbour.Create(seed, 18);

        var stays = planner.Plan(state, calls);

        AssertValid(state, calls, stays);
        Assert.That(DayPlanCost.Of(calls, stays), Is.LessThan(DayPlanCost.Of(calls, OneByOne(state, calls))));
    }

    [Test]
    public void The_same_harbour_gives_the_same_plan()
    {
        var (state, calls) = BusyHarbour.Create(5, 12);

        Assert.That(new DayPlanner().Plan(state, calls), Is.EqualTo(planner.Plan(state, calls)));
    }

    [Test]
    [NonParallelizable]
    public void The_largest_harbour_takes_less_than_ten_seconds_of_processor_time()
    {
        var (state, calls) = BusyHarbour.Create(6, 40);
        var before = Process.GetCurrentProcess().TotalProcessorTime;

        planner.Plan(state, calls);

        Assert.That(Process.GetCurrentProcess().TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    private static DateTimeOffset ArrivalOf(IReadOnlyList<PlannedStay> stays, DayCall call) =>
        stays.Single(stay => stay.CallId == call.Visit.CallId).Arrival;

    private List<PlannedStay> OneByOne(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var stays = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            var harbour = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
            if (rules.Suggest(harbour, visit) is { } slot)
            {
                stays.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return stays;
    }

    private void AssertValid(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var planned = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
        var visits = calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);

        Assert.That(stays.Select(stay => stay.CallId), Is.Unique);
        using (Assert.EnterMultipleScope())
        {
            foreach (var stay in stays)
            {
                var visit = visits[stay.CallId];
                var minutes = (stay.Arrival - visit.RequestedArrival).TotalMinutes;
                Assert.That(rules.Check(planned, visit, stay.BerthCode, stay.Arrival), Is.Empty);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(minutes, Is.InRange(0, 48 * 60));
                Assert.That(minutes % 5, Is.Zero);
            }
        }
    }
}
