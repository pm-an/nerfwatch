using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private const int LeftOutMinutes = 4320;

    private readonly DayPlanner planner = new();
    private readonly VisitPlanner rules = new();

    [Test]
    public void Gives_a_single_call_its_suggested_slot()
    {
        var call = new DayCall(Visit("2027-03-01 10:00", 3), 2);

        Assert.That(planner.Plan(State, [call]), Is.EqualTo(new[] { new PlannedStay(call.Visit.CallId, "B", At("2027-03-01 16:45"), call.Visit.Stay) }));
    }

    [Test]
    public void Plans_nothing_without_calls() =>
        Assert.That(planner.Plan(State, []), Is.Empty);

    [Test]
    public void Leaves_out_calls_that_fit_nowhere_and_plans_the_others()
    {
        var possible = new DayCall(Visit("2027-03-01 08:00", 9), 1);
        var tooDeep = new DayCall(Visit("2027-03-01 08:00", 9, draught: 30), 5);
        var tooLate = new DayCall(Visit("2027-03-01 08:00", 9) with { RequestedArrival = DateTimeOffset.MaxValue }, 5);

        var plan = planner.Plan(State, [tooDeep, possible, tooLate]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { possible.Visit.CallId }));
    }

    [Test]
    public void Lets_an_urgent_ship_go_before_one_that_asked_earlier()
    {
        var calm = new DayCall(Visit("2027-03-01 14:00", 4, draught: 3, length: 150), 1);
        var urgent = new DayCall(Visit("2027-03-01 14:05", 4, draught: 3, length: 150), 5);

        var plan = planner.Plan(State, [calm, urgent]);

        Assert.That(plan.Single(stay => stay.CallId == urgent.Visit.CallId).Arrival, Is.EqualTo(urgent.Visit.RequestedArrival));
        AssertValid(State, [calm, urgent], plan);
    }

    [TestCase(1)]
    [TestCase(2)]
    public void Plans_a_busy_harbour_within_the_rules_and_cheaper_than_one_by_one(int seed)
    {
        var (state, calls) = BusyHarbour.Create(seed);

        var plan = planner.Plan(state, calls);

        AssertValid(state, calls, plan);
        Assert.That(Cost(calls, plan), Is.LessThan(Cost(calls, PlanOneByOne(state, calls))));
    }

    [Test]
    public void Stays_valid_when_requested_arrivals_share_no_grid()
    {
        var (state, calls) = BusyHarbour.Create(3);
        DayCall[] uneven = [.. calls.Take(8).Select((call, index) =>
            call with { Visit = call.Visit with { RequestedArrival = call.Visit.RequestedArrival.AddSeconds(37 * index) } })];

        var plan = planner.Plan(state, uneven);

        Assert.That(plan, Is.Not.Empty);
        AssertValid(state, uneven, plan);
    }

    [Test]
    public void Gives_the_same_plan_for_the_same_input()
    {
        var (state, calls) = BusyHarbour.Create(4);
        DayCall[] some = [.. calls.Take(9)];

        Assert.That(new DayPlanner().Plan(state, some), Is.EqualTo(planner.Plan(state, some)));
    }

    private void AssertValid(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        var planned = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var delay = stay.Arrival - visit.RequestedArrival;
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            Assert.That(rules.Check(planned, visit, stay.BerthCode, stay.Arrival), Is.Empty);
        }
    }

    private List<PlannedStay> PlanOneByOne(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var plan = new List<PlannedStay>();
        foreach (var call in calls.OrderBy(call => call.Visit.RequestedArrival))
        {
            if (rules.Suggest(state with { PlannedStays = [.. state.PlannedStays, .. plan] }, call.Visit) is { } slot)
            {
                plan.Add(new PlannedStay(call.Visit.CallId, slot.BerthCode, slot.Arrival, call.Visit.Stay));
            }
        }

        return plan;
    }

    private static double Cost(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan) =>
        calls.Sum(call => call.Priority * (plan.SingleOrDefault(stay => stay.CallId == call.Visit.CallId) is { } stay
            ? (stay.Arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
}
