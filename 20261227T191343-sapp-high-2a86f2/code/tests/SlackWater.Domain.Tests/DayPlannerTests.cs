using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private readonly DayPlanner planner = new();
    private readonly VisitPlanner rules = new();

    [Test]
    public void Without_calls_there_is_nothing_to_plan() => Assert.That(planner.Plan(State, []), Is.Empty);

    [Test]
    public void A_single_call_gets_its_suggested_arrival()
    {
        var visit = Ship("2027-03-01 10:00", 3);
        Assert.That(planner.Plan(State, [new DayCall(visit, 1)]), Is.EqualTo(new[] { Stay(visit, "B", "2027-03-01 16:45") }));
    }

    [Test]
    public void The_important_ship_goes_first()
    {
        var (minor, major) = (Barge("2027-03-01 08:00", 2), Barge("2027-03-01 08:00", 2));
        var plan = planner.Plan(State, [new DayCall(minor, 1), new DayCall(major, 5)]).ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        Assert.That(plan[major.CallId], Is.EqualTo(At("2027-03-01 08:00")));
        Assert.That(plan[minor.CallId], Is.EqualTo(At("2027-03-01 09:00")));
    }

    [Test]
    public void A_call_that_fits_nowhere_is_left_out_and_the_others_are_planned()
    {
        var (giant, barge) = (Ship("2027-03-01 08:00", 2, length: 500), Barge("2027-03-01 08:00", 2));
        var late = Barge("2027-03-01 08:00", 2) with { RequestedArrival = DateTimeOffset.MaxValue };
        var plan = planner.Plan(State, [new DayCall(giant, 5), new DayCall(late, 1), new DayCall(barge, 1)]);
        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { barge.CallId }));
    }

    [TestCase(1)]
    [TestCase(2)]
    public void A_busy_harbour_gets_a_valid_plan_that_beats_planning_one_by_one(int seed)
    {
        var (state, calls) = RandomHarbour.Create(seed);
        var plan = planner.Plan(state, calls);

        AssertIsValid(state, calls, plan);
        Assert.That(DayPlanCost.Of(calls, plan), Is.LessThan(CostOneByOne(state, calls)));
    }

    [Test]
    public void The_same_input_gives_the_same_plan()
    {
        var (state, calls) = RandomHarbour.Create(4, callCount: 10);
        Assert.That(new DayPlanner().Plan(state, calls), Is.EqualTo(planner.Plan(state, calls)));
    }

    [TestCase(11)]
    [TestCase(12)]
    [TestCase(13)]
    [TestCase(14)]
    public void Three_calls_are_planned_as_cheaply_as_possible(int seed)
    {
        var (state, calls) = RandomHarbour.Create(seed, callCount: 3);
        Assert.That(DayPlanCost.Of(calls, planner.Plan(state, calls)), Is.LessThanOrEqualTo(BestOrderCost(state, calls)));
    }

    [Test]
    public void The_cost_is_priority_times_waiting_and_a_fixed_price_for_a_call_left_out()
    {
        var (late, missing) = (Barge("2027-03-01 08:00", 2), Barge("2027-03-01 08:00", 2));
        var cost = DayPlanCost.Of([new DayCall(late, 3), new DayCall(missing, 2)], [Stay(late, "A", "2027-03-01 08:25")]);
        Assert.That(cost, Is.EqualTo((3 * 25) + (2 * 4320)));
    }

    private void AssertIsValid(HarbourState state, List<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var visits = calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);
        var harbour = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = visits[stay.CallId];
            var wait = stay.Arrival - visit.RequestedArrival;
            Assert.That(rules.Check(harbour, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(wait, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(wait.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
        }
    }

    private int CostOneByOne(HarbourState state, IEnumerable<DayCall> calls)
    {
        var ordered = calls.OrderBy(call => call.Visit.RequestedArrival).ToArray();
        return CostInOrder(state, ordered);
    }

    private int BestOrderCost(HarbourState state, List<DayCall> calls)
    {
        int[][] orders = [[0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]];
        return orders.Min(order => CostInOrder(state, [.. order.Select(index => calls[index])]));
    }

    private int CostInOrder(HarbourState state, DayCall[] calls)
    {
        var plan = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit))
        {
            var harbour = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
            if (rules.Suggest(harbour, visit) is { } slot)
            {
                plan.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return DayPlanCost.Of(calls, plan);
    }
}
