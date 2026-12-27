using System.Diagnostics;
using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private readonly DayPlanner planner = new();

    [TestCase(1, 3, 40)]
    [TestCase(2, 6, 18)]
    public void Every_added_stay_is_valid_on_the_step_grid(int seed, int berths, int callCount)
    {
        var (state, calls) = RandomHarbour.Of(seed, berths, callCount);

        var stays = planner.Plan(state, calls);

        var harbour = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
        var rules = new VisitPlanner();
        Assert.That(stays, Is.Not.Empty);
        Assert.That(stays.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in stays)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var delay = stay.Arrival - visit.RequestedArrival;
            Assert.That(rules.Check(harbour, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
        }
    }

    [TestCase(3)]
    [TestCase(4)]
    public void The_plan_costs_clearly_less_than_placing_ships_one_by_one(int seed)
    {
        var (state, calls) = RandomHarbour.Of(seed, 4, 30);

        var cost = DayPlanCost.Of(calls, planner.Plan(state, calls));

        Assert.That(cost, Is.LessThan(0.9 * DayPlanCost.Of(calls, OneByOne(state, calls))));
    }

    [Test]
    public void An_urgent_ship_goes_first_even_when_it_asked_later()
    {
        var state = Seed.State() with { Berths = [new Berth("C", 180m, 9m, true)] };
        var patient = new DayCall(Seed.Ship("2027-03-01 06:00", 6, id: 1), 1);
        var urgent = new DayCall(Seed.Ship("2027-03-01 07:00", 2, id: 2), 5);

        var stays = planner.Plan(state, [patient, urgent]);

        Assert.That(stays.Single(stay => stay.CallId == urgent.Visit.CallId).Arrival, Is.EqualTo(urgent.Visit.RequestedArrival));
        Assert.That(stays, Has.Count.EqualTo(2));
    }

    [Test]
    public void A_ship_that_fits_nowhere_is_left_out()
    {
        var call = new DayCall(Seed.Ship("2027-03-01 06:00", 3, length: 500m), 3);

        var stays = planner.Plan(Seed.State(), [call]);

        Assert.That(stays, Is.Empty);
        Assert.That(DayPlanCost.Of([call], stays), Is.EqualTo(3 * 4320));
    }

    [Test]
    public void Cost_is_priority_times_minutes_of_waiting()
    {
        var call = new DayCall(Seed.Ship("2027-03-01 06:00", 3, id: 1), 4);

        var cost = DayPlanCost.Of([call], [Seed.Stay("C", "2027-03-01 07:30", 3, id: 1)]);

        Assert.That(cost, Is.EqualTo(360));
    }

    [Test]
    public void The_same_harbour_gets_the_same_plan()
    {
        var (state, calls) = RandomHarbour.Of(5, 4, 25);

        Assert.That(planner.Plan(state, calls), Is.EqualTo(planner.Plan(state, calls)));
    }

    [Test]
    public void The_largest_harbour_takes_less_than_ten_seconds_of_processor_time()
    {
        var (state, calls) = RandomHarbour.Of(6, 6, 40);
        var before = Process.GetCurrentProcess().TotalProcessorTime;

        planner.Plan(state, calls);

        var spent = Process.GetCurrentProcess().TotalProcessorTime - before;
        TestContext.Out.WriteLine($"Processor time: {spent.TotalSeconds:F1} s");
        Assert.That(spent, Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    private static List<PlannedStay> OneByOne(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var rules = new VisitPlanner();
        var stays = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            var slot = rules.Suggest(state with { PlannedStays = [.. state.PlannedStays, .. stays] }, visit);
            if (slot is not null)
            {
                stays.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return stays;
    }
}
