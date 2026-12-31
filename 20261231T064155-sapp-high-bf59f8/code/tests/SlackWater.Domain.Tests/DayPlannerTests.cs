using NUnit.Framework;
using SlackWater.Domain;

namespace SlackWater.Domain.Tests;

public class DayPlannerTests
{
    private readonly VisitPlanner _visits = new();
    private readonly DayPlanner _planner = new();

    [Test]
    public void EveryAddedStayKeepsEveryRule()
    {
        var (state, calls) = BusyHarbour();

        var plan = _planner.Plan(state, calls);

        var all = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan, Is.Not.Empty);
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        Assert.Multiple(() =>
        {
            foreach (var stay in plan)
            {
                var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
                var delay = stay.Arrival - visit.RequestedArrival;
                Assert.That(_visits.Check(all, visit, stay.BerthCode, stay.Arrival), Is.Empty);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            }
        });
    }

    [Test]
    public void ItCostsClearlyLessThanPlacingOneByOne()
    {
        var (state, calls) = BusyHarbour();
        var oneByOne = new List<PlannedStay>();
        foreach (var call in calls.OrderBy(call => call.Visit.RequestedArrival))
        {
            var slot = _visits.Suggest(state with { PlannedStays = [.. state.PlannedStays, .. oneByOne] }, call.Visit);
            if (slot is not null)
            {
                oneByOne.Add(new(call.Visit.CallId, slot.BerthCode, slot.Arrival, call.Visit.Stay));
            }
        }

        var cost = DayPlanCost.Of(calls, _planner.Plan(state, calls));

        Assert.That(cost, Is.LessThan(DayPlanCost.Of(calls, oneByOne) * 0.8));
    }

    [Test]
    public void TheSameHarbourGivesTheSamePlan()
    {
        var (state, calls) = BusyHarbour();

        Assert.That(_planner.Plan(state, calls), Is.EqualTo(_planner.Plan(state, calls)));
    }

    [Test]
    public void TheMoreUrgentShipGoesFirst()
    {
        var state = Seed.State();
        DayCall[] calls =
        [
            new(Seed.Visit("2027-03-01 05:00", 2, draught: 3, id: 1), 1),
            new(Seed.Visit("2027-03-01 05:00", 2, draught: 3, id: 2), 5),
        ];

        var plan = _planner.Plan(state, calls);

        Assert.That(plan.Single(stay => stay.CallId == calls[1].Visit.CallId).Arrival, Is.EqualTo(Seed.At("2027-03-01 05:00")));
    }

    [Test]
    public void ACallThatNeverFitsIsLeftOutAndCounted()
    {
        DayCall[] calls = [new(Seed.Visit("2027-03-01 05:00", 2, length: 500), 3)];

        var plan = _planner.Plan(Seed.State(), calls);

        Assert.That(plan, Is.Empty);
        Assert.That(DayPlanCost.Of(calls, plan), Is.EqualTo(3 * 4320));
    }

    [Test]
    public void StaysKeepTheRulesAcrossAChangeOfRules()
    {
        var (state, calls) = BusyHarbour();
        state = state with { Rules = [.. state.Rules, Seed.Rules("2027-03-02 00:00", turnaround: 90, transit: 30)] };

        var plan = _planner.Plan(state, calls);

        var all = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => _visits.Check(all, calls.Single(call => call.Visit.CallId == stay.CallId).Visit, stay.BerthCode, stay.Arrival)), Has.All.Empty);
    }

    private static (HarbourState State, List<DayCall> Calls) BusyHarbour()
    {
        var state = Seed.State() with
        {
            Closures = [new(Seed.At("2027-03-01 17:00"), Seed.At("2027-03-01 19:00"), "Dredging")],
            PlannedStays = [new(new Guid(900, 0, 0, new byte[8]), "C", Seed.At("2027-03-01 06:00"), TimeSpan.FromHours(8))],
        };
        var calls = Enumerable.Range(1, 20).Select(i => new DayCall(
            Seed.Visit("2027-03-01 00:00", 2 + (i % 5), length: 60 + (i % 4 * 10), draught: 3 + (i % 3), power: i % 7 == 0, id: i)
                with { RequestedArrival = Seed.At("2027-03-01 02:00").AddHours(i % 11) },
            1 + (i % 5))).ToList();
        return (state, calls);
    }
}
