using NUnit.Framework;
using SlackWater.Domain;
using static SlackWater.Domain.Tests.Harbours;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private readonly DayPlanner _planner = new();
    private readonly VisitPlanner _visits = new();

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void Adds_only_stays_that_keep_every_rule(int seed)
    {
        var (state, calls) = Harbours.Random(seed);

        var stays = _planner.Plan(state, calls);

        var planned = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
        var visits = calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);
        Assert.Multiple(() =>
        {
            Assert.That(stays, Is.Not.Empty);
            Assert.That(stays.Select(stay => stay.CallId), Is.Unique);
            foreach (var stay in stays)
            {
                var visit = visits[stay.CallId];
                var wait = stay.Arrival - visit.RequestedArrival;
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(wait, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(wait.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
                Assert.That(_visits.Check(planned, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            }
        });
    }

    [TestCase(1)]
    [TestCase(2)]
    public void Costs_less_than_taking_each_suggestion_in_turn(int seed)
    {
        var (state, calls) = Harbours.Random(seed);

        var cost = DayPlanCost.Of(calls, _planner.Plan(state, calls));

        Assert.That(cost, Is.LessThan(DayPlanCost.Of(calls, OneByOne(state, calls))));
    }

    [Test]
    public void Gives_the_same_plan_for_the_same_input()
    {
        var (state, calls) = Harbours.Random(4);

        Assert.That(_planner.Plan(state, calls), Is.EqualTo(_planner.Plan(state, calls)));
    }

    [Test]
    public void Lets_the_urgent_ship_go_first()
    {
        var routine = new DayCall(Visit("2027-03-01 06:00", 2, draught: 3), 1);
        var urgent = new DayCall(Visit("2027-03-01 06:00", 2, draught: 3), 5);

        var stays = _planner.Plan(Seed(), [routine, urgent]);

        Assert.That(stays.Single(stay => stay.CallId == urgent.Visit.CallId).Arrival, Is.EqualTo(At("2027-03-01 06:00")));
        Assert.That(DayPlanCost.Of([routine, urgent], stays), Is.EqualTo(60));
    }

    [Test]
    public void Leaves_out_a_ship_no_berth_takes()
    {
        var giant = new DayCall(Visit("2027-03-01 06:00", 2, length: 300), 2);

        var stays = _planner.Plan(Seed(), [giant]);

        Assert.That(stays, Is.Empty);
        Assert.That(DayPlanCost.Of([giant], stays), Is.EqualTo(2 * 4320));
    }

    private List<PlannedStay> OneByOne(HarbourState state, List<DayCall> calls)
    {
        var stays = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            var harbour = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
            if (_visits.Suggest(harbour, visit) is { } slot)
            {
                stays.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return stays;
    }
}
