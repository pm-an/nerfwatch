using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public class DayPlannerTests
{
    private readonly DayPlanner dayPlanner = new();

    [Test]
    public void Plans_nothing_for_no_calls() =>
        Assert.That(dayPlanner.Plan(Seed.State(), []), Is.Empty);

    [Test]
    public void Every_stay_obeys_every_rule_with_all_others_in_place()
    {
        var calls = BusyHarbour();
        var fixedStay = Seed.Stay("C", "03-01T06:00", 3);
        var newRules = Seed.Rules with { ValidFrom = Seed.At("03-02T00:00"), Transit = TimeSpan.FromMinutes(45), Turnaround = TimeSpan.FromHours(2) };
        var state = Seed.State(fixedStay) with
        {
            Rules = [Seed.Rules, newRules],
            Closures = [new Closure(Seed.At("03-01T18:00"), Seed.At("03-01T19:00"), "Works")],
        };

        var stays = dayPlanner.Plan(state, calls);

        var all = state with { PlannedStays = [fixedStay, .. stays] };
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
                Assert.That(new VisitPlanner().Check(all, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            }
        });
    }

    [Test]
    public void Gives_the_same_plan_for_the_same_input()
    {
        var calls = BusyHarbour();

        Assert.That(dayPlanner.Plan(Seed.State(), calls), Is.EqualTo(dayPlanner.Plan(Seed.State(), calls)));
    }

    [Test]
    public void Lets_the_urgent_ship_go_first_when_both_want_the_same_water()
    {
        DayCall[] calls = [new(Seed.Visit("03-01T06:00", 2, draught: 2), 1), new(Seed.Visit("03-01T06:00", 2, draught: 2), 5)];
        var oneBerth = Seed.State() with { Berths = [Seed.Berths[0]] };

        var stays = dayPlanner.Plan(oneBerth, calls);

        Assert.That(
            stays.Single(stay => stay.CallId == calls[1].Visit.CallId).Arrival,
            Is.EqualTo(Seed.At("03-01T06:00")));
    }

    [Test]
    public void Waits_less_than_planning_one_by_one_in_order_of_request()
    {
        var calls = BusyHarbour();
        var planner = new VisitPlanner();
        var oneByOne = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            if (planner.Suggest(Seed.State([.. oneByOne]), visit) is { } slot)
            {
                oneByOne.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        var cost = DayPlanCost.Of(calls, dayPlanner.Plan(Seed.State(), calls));

        Assert.That(cost, Is.LessThan(DayPlanCost.Of(calls, oneByOne)));
    }

    [Test]
    public void Leaves_out_a_ship_that_fits_no_berth()
    {
        DayCall[] calls = [new(Seed.Visit("03-01T06:00", 2, length: 500), 3), new(Seed.Visit("03-01T06:00", 2, draught: 2), 1)];

        var stays = dayPlanner.Plan(Seed.State(), calls);

        Assert.That(stays.Select(stay => stay.CallId), Is.EqualTo(new[] { calls[1].Visit.CallId }));
    }

    [Test]
    public void Costs_priority_times_the_wait_and_three_days_for_a_call_left_out()
    {
        DayCall[] calls = [new(Seed.Visit("03-01T06:00", 2), 2), new(Seed.Visit("03-01T06:00", 2), 3)];
        var stay = new PlannedStay(calls[0].Visit.CallId, "A", Seed.At("03-01T07:30"), TimeSpan.FromHours(2));

        Assert.That(DayPlanCost.Of(calls, [stay]), Is.EqualTo((2 * 90) + (3 * 4320)));
    }

    private static DayCall[] BusyHarbour() =>
        [.. Enumerable.Range(0, 20).Select(index => new DayCall(
            new Visit(
                new Guid(index + 1, 0, 0, new byte[8]),
                60 + (index * 37 % 70),
                3 + (index * 7 % 30 / 10m),
                index % 6 == 0,
                Seed.At("03-01T04:00").AddMinutes(index * 115),
                TimeSpan.FromHours(2 + (index * 5 % 9))),
            1 + (index % 5)))];
}
