using NUnit.Framework;
using static SlackWater.Domain.Tests.Seed;

namespace SlackWater.Domain.Tests;

public class DayPlannerTests
{
    private readonly DayPlanner _planner = new();
    private readonly VisitPlanner _rules = new();

    private void AssertValid(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var delay = stay.Arrival - visit.RequestedArrival;
            Assert.Multiple(() =>
            {
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
                var others = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
                Assert.That(_rules.Check(others, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            });
        }
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    [TestCase(6)]
    public void A_busy_harbour_gets_a_valid_plan_that_beats_one_by_one(int seed)
    {
        var (state, calls) = RandomHarbour.Create(seed);

        var plan = _planner.Plan(state, calls);

        AssertValid(state, calls, plan);
        Assert.That(DayPlanCost.Of(calls, plan), Is.LessThan(DayPlanCost.Of(calls, RandomHarbour.OneByOne(state, calls))));
    }

    [Test]
    public void The_same_input_gives_the_same_plan()
    {
        var (state, calls) = RandomHarbour.Create(7);

        Assert.That(_planner.Plan(state, calls), Is.EqualTo(new DayPlanner().Plan(state, calls)));
    }

    [Test]
    public void The_urgent_ship_goes_first_through_the_channel()
    {
        var routine = new DayCall(Visit(March(1, 6), draught: 3m), 1);
        var urgent = new DayCall(Visit(March(1, 6), draught: 3m), 5);

        var plan = _planner.Plan(State(), [routine, urgent]);

        Assert.That(plan.Single(stay => stay.CallId == urgent.Visit.CallId).Arrival, Is.EqualTo(March(1, 6)));
        Assert.That(DayPlanCost.Of([routine, urgent], plan), Is.EqualTo(60));
    }

    [Test]
    public void A_call_that_fits_nowhere_is_left_out()
    {
        var tooLong = new DayCall(Visit(March(1, 6), length: 500m), 2);

        Assert.Multiple(() =>
        {
            Assert.That(_planner.Plan(State(), [tooLong]), Is.Empty);
            Assert.That(DayPlanCost.Of([tooLong], []), Is.EqualTo(8640));
        });
    }

    [Test]
    public void No_calls_give_an_empty_plan()
    {
        Assert.That(_planner.Plan(State(), []), Is.Empty);
    }

    [Test]
    public void Calls_at_the_edges_of_the_calendar_do_not_disturb_the_others()
    {
        DayCall[] calls =
        [
            new(Visit(DateTimeOffset.MinValue), 1),
            new(Visit(DateTimeOffset.MaxValue), 1),
            new(Visit(March(1, 6), draught: 3m), 1),
        ];

        var plan = _planner.Plan(State(), calls);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { calls[2].Visit.CallId }));
    }
}
