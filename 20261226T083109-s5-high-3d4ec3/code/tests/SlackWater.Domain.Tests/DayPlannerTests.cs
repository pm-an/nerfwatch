using NUnit.Framework;
using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private readonly DayPlanner planner = new();
    private readonly VisitPlanner visits = new();

    [Test]
    public void No_calls_give_no_stays() => Assert.That(planner.Plan(State, []), Is.Empty);

    [Test]
    public void A_single_call_arrives_when_the_water_first_allows()
    {
        var call = Call(At(1, 10, 0), 3, draught: 6.4m);

        var stay = planner.Plan(State, [call]).Single();

        Assert.That((stay.CallId, stay.Arrival, stay.Stay), Is.EqualTo((call.Visit.CallId, At(1, 16, 45), call.Visit.Stay)));
        AssertValid(State, [call], [stay]);
    }

    [Test]
    public void A_call_that_the_water_lets_in_at_once_is_not_delayed()
    {
        var stay = planner.Plan(State, [Call(At(1, 8, 0), 9, draught: 6.4m)]).Single();

        Assert.That(stay.Arrival, Is.EqualTo(At(1, 8, 0)));
    }

    [Test]
    public void A_call_without_any_slot_is_left_out() =>
        Assert.That(planner.Plan(State, [Call(At(1, 10, 0), 5, draught: 6.4m)]), Is.Empty);

    [Test]
    public void Fixed_stays_keep_their_berth_time()
    {
        var state = DeepWater("A") with { PlannedStays = [new(Guid.NewGuid(), "A", At(1, 10, 0), TimeSpan.FromHours(2))] };

        var stay = planner.Plan(state, [Call(At(1, 10, 0), 2)]).Single();

        Assert.That(stay.Arrival, Is.EqualTo(At(1, 14, 0)));
    }

    [Test]
    public void Added_stays_take_the_channel_one_at_a_time()
    {
        var plan = planner.Plan(DeepWater("A", "B"), [Call(At(1, 10, 0), 4), Call(At(1, 10, 0), 4)]);

        Assert.That(plan.Select(stay => stay.Arrival), Is.EquivalentTo(new[] { At(1, 10, 0), At(1, 11, 0) }));
    }

    [Test]
    public void A_long_low_priority_stay_waits_for_a_short_urgent_one_requested_later()
    {
        var slow = Call(At(1, 10, 0), 12, priority: 1);
        var urgent = Call(At(1, 10, 5), 2, priority: 5);

        var plan = planner.Plan(DeepWater("A"), [slow, urgent]);

        Assert.That(ArrivalOf(plan, urgent), Is.EqualTo(At(1, 10, 5)));
        Assert.That(ArrivalOf(plan, slow), Is.EqualTo(At(1, 14, 5)));
    }

    [Test]
    public void Request_order_is_kept_when_the_urgent_call_is_better_off_waiting()
    {
        var slow = Call(At(1, 10, 0), 12);
        var urgent = Call(At(1, 21, 0), 2, priority: 4);

        var plan = planner.Plan(DeepWater("A"), [slow, urgent]);

        Assert.That(ArrivalOf(plan, slow), Is.EqualTo(At(1, 10, 0)));
        Assert.That(ArrivalOf(plan, urgent), Is.EqualTo(At(2, 0, 0)));
    }

    [Test]
    public void The_higher_priority_takes_the_only_slot()
    {
        var minor = Call(At(1, 10, 0), 47, priority: 1);
        var major = Call(At(1, 10, 0), 47, priority: 4);

        var plan = planner.Plan(DeepWater("A"), [minor, major]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { major.Visit.CallId }));
    }

    [Test]
    public void The_longer_turnaround_of_either_rule_version_separates_two_added_stays()
    {
        var deep = DeepWater("A");
        var later = deep.Rules[0] with { ValidFrom = At(1, 12, 0), Turnaround = TimeSpan.Zero };
        var state = deep with { Rules = [deep.Rules[0] with { Turnaround = TimeSpan.FromHours(3) }, later] };
        DayCall[] calls = [Call(At(1, 10, 0), 2, priority: 5), Call(At(1, 12, 0), 2)];

        var plan = planner.Plan(state, calls);

        Assert.That(ArrivalOf(plan, calls[1]), Is.EqualTo(At(1, 15, 0)));
        AssertValid(state, calls, plan);
    }

    [Test]
    public void Arrivals_are_whole_steps_after_a_request_that_is_off_the_clock_grid()
    {
        var state = DeepWater("A") with { Closures = [new(At(1, 8, 0), At(1, 11, 0), "Dredging")] };

        var stay = planner.Plan(state, [Call(At(1, 10, 3), 2)]).Single();

        Assert.That(stay.Arrival, Is.EqualTo(At(1, 12, 3)));
    }

    [Test]
    public void A_busy_harbour_gets_a_valid_plan_that_is_cheaper_than_placing_in_request_order()
    {
        var (state, calls) = BusyHarbour();

        var plan = planner.Plan(state, calls);

        AssertValid(state, calls, plan);
        Assert.That(Cost(calls, plan), Is.LessThan(Cost(calls, InRequestOrder(state, calls))));
    }

    [Test]
    public void The_same_input_gives_the_same_plan()
    {
        var (state, calls) = BusyHarbour();

        Assert.That(new DayPlanner().Plan(state, calls), Is.EqualTo(planner.Plan(state, calls)));
    }

    private static (HarbourState State, DayCall[] Calls) BusyHarbour()
    {
        var state = State with
        {
            Rules = [Rules, Rules with { ValidFrom = At(2, 0, 0), Turnaround = TimeSpan.FromMinutes(45), Transit = TimeSpan.FromMinutes(45) }],
            Closures = [new(At(1, 17, 0), At(1, 20, 0), "Survey")],
            PlannedStays = [new(Guid.NewGuid(), "C", At(1, 7, 0), TimeSpan.FromHours(10))],
        };
        var calls = Enumerable.Range(0, 18)
            .Select(index => Call(At(1, 4, 0).AddMinutes(135 * index), 2 + (index * 7 % 11), 1 + (index * 3 % 5), 3.5m + (index % 4), 60 + (index * 13 % 50)))
            .ToArray();
        return (state, calls);
    }

    private static DateTimeOffset ArrivalOf(IReadOnlyList<PlannedStay> plan, DayCall call) =>
        plan.Single(stay => stay.CallId == call.Visit.CallId).Arrival;

    private static double Cost(IEnumerable<DayCall> calls, IReadOnlyList<PlannedStay> plan) => calls.Sum(call =>
        call.Priority * (plan.SingleOrDefault(stay => stay.CallId == call.Visit.CallId) is { } stay
            ? (stay.Arrival - call.Visit.RequestedArrival).TotalMinutes
            : 4320));

    private List<PlannedStay> InRequestOrder(HarbourState state, IEnumerable<DayCall> calls)
    {
        var stays = state.PlannedStays.ToList();
        foreach (var call in calls.OrderBy(call => call.Visit.RequestedArrival))
        {
            if (visits.Suggest(state with { PlannedStays = stays }, call.Visit) is { } slot)
            {
                stays.Add(new(call.Visit.CallId, slot.BerthCode, slot.Arrival, call.Visit.Stay));
            }
        }

        return [.. stays.Skip(state.PlannedStays.Count)];
    }

    private void AssertValid(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var all = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var delay = stay.Arrival - visit.RequestedArrival;
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            Assert.That(visits.Check(all, visit, stay.BerthCode, stay.Arrival), Is.Empty);
        }
    }
}
