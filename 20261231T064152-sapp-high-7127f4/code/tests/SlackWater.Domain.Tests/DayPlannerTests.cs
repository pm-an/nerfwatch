using System.Diagnostics;
using static SlackWater.Domain.Tests.TestHarbour;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private readonly DayPlanner planner = new();
    private readonly VisitPlanner visits = new();

    [Test]
    public void Nothing_to_plan_gives_an_empty_plan() => Assert.That(planner.Plan(Seed, []), Is.Empty);

    [Test]
    public void One_ship_gets_its_suggested_arrival()
    {
        var call = new DayCall(Ship(), 1);

        Assert.That(planner.Plan(Seed, [call]).Single().Arrival, Is.EqualTo(At("2027-03-01 16:45")));
    }

    [Test]
    public void A_ship_that_fits_nowhere_is_left_out()
    {
        var fits = new DayCall(Ship(), 1);
        var tooLong = new DayCall(Ship(length: 500), 5);

        Assert.That(planner.Plan(Seed, [tooLong, fits]).Select(stay => stay.CallId), Is.EqualTo(new[] { fits.Visit.CallId }));
    }

    [Test]
    public void The_dearer_ship_goes_first_even_when_it_asked_later()
    {
        var early = new DayCall(Ship("2027-03-01 06:00", 2, draught: 2), 1);
        var dear = new DayCall(Ship("2027-03-01 06:05", 2, draught: 2), 5);
        var oneBerth = Seed with { Berths = [Seed.Berths[2]] };

        var plan = planner.Plan(oneBerth, [early, dear]);

        // The dear ship at once and the other after both transits: 5 x 0 + 1 x 245 minutes. The other way round costs 5 x 235.
        Assert.That(DayPlanCost.Of([early, dear], plan), Is.EqualTo(245));
    }

    [TestCase(1, 12)]
    [TestCase(2, 18)]
    [TestCase(3, 24)]
    public void Every_stay_of_a_busy_plan_is_on_the_grid_and_breaks_no_rule(int number, int callCount)
    {
        var (state, calls) = GeneratedHarbour.Create(number, callCount);

        var plan = planner.Plan(state, calls);

        var harbour = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        Assert.Multiple(() =>
        {
            foreach (var stay in plan)
            {
                var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
                var delay = stay.Arrival - visit.RequestedArrival;
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
                Assert.That(visits.Check(harbour, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            }
        });
    }

    [Test]
    public void The_largest_harbour_beats_one_by_one_placing_within_ten_seconds()
    {
        var (state, calls) = GeneratedHarbour.Create(4, 40);
        using var process = Process.GetCurrentProcess();

        var started = process.TotalProcessorTime;
        var plan = planner.Plan(state, calls);
        process.Refresh();
        var used = process.TotalProcessorTime - started;

        Assert.Multiple(() =>
        {
            Assert.That(DayPlanCost.Of(calls, plan), Is.LessThan(0.8 * DayPlanCost.Of(calls, PlaceOneByOne(state, calls))));
            Assert.That(used, Is.LessThan(TimeSpan.FromSeconds(10)));
        });
    }

    [Test]
    public void The_same_input_gives_the_same_plan()
    {
        var (state, calls) = GeneratedHarbour.Create(5, 12);

        Assert.That(planner.Plan(state, calls), Is.EqualTo(new DayPlanner().Plan(state, calls)));
    }

    [Test]
    public void A_very_long_list_is_planned_as_a_whole()
    {
        var (state, calls) = GeneratedHarbour.Create(6, 130);

        var plan = planner.Plan(state, calls);

        var harbour = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        var broken = plan.SelectMany(stay => visits.Check(
            harbour,
            calls.Single(call => call.Visit.CallId == stay.CallId).Visit,
            stay.BerthCode,
            stay.Arrival));
        Assert.Multiple(() =>
        {
            Assert.That(plan, Has.Count.GreaterThan(20));
            Assert.That(broken, Is.Empty);
        });
    }

    [Test]
    public void A_ship_left_out_costs_three_days_times_its_priority()
    {
        var planned = new DayCall(Ship("2027-03-01 10:00"), 2);
        var leftOut = new DayCall(Ship(), 3);
        var stay = new PlannedStay(planned.Visit.CallId, "B", At("2027-03-01 11:00"), planned.Visit.Stay);

        Assert.That(DayPlanCost.Of([planned, leftOut], [stay]), Is.EqualTo((2 * 60) + (3 * 4320)));
    }

    private List<PlannedStay> PlaceOneByOne(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var added = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            if (visits.Suggest(state with { PlannedStays = [.. state.PlannedStays, .. added] }, visit) is { } slot)
            {
                added.Add(new(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return added;
    }
}
