using NUnit.Framework;
using static SlackWater.Domain.Tests.Harbours;

namespace SlackWater.Domain.Tests;

[Parallelizable(ParallelScope.Children)]
public sealed class DayPlannerTests
{
    private readonly DayPlanner _planner = new();

    [Test]
    public void No_calls_give_an_empty_plan() => Assert.That(_planner.Plan(Seed, []), Is.Empty);

    [Test]
    public void A_single_call_gets_the_suggested_slot()
    {
        var call = Call(Start.AddHours(10), 3, draught: 6.4m);

        var plan = _planner.Plan(Seed, [call]);

        Assert.That(plan, Is.EqualTo(new[]
        {
            new PlannedStay(call.Visit.CallId, "B", Start.AddHours(16.75), call.Visit.Stay),
        }));
    }

    [Test]
    public void A_call_that_fits_nowhere_is_left_out_and_does_not_hold_up_the_others()
    {
        var tooLong = Call(Start.AddHours(10), 5, draught: 6.4m);
        var fits = Call(Start.AddHours(10), 3, draught: 6.4m);

        var plan = _planner.Plan(Seed, [tooLong, fits]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { fits.Visit.CallId }));
    }

    [Test]
    public void An_urgent_call_goes_before_an_earlier_request_when_that_is_cheaper()
    {
        var early = Call(Start.AddHours(8), 4, priority: 1);
        var urgent = Call(Start.AddHours(8.5), 2, priority: 5);

        var plan = _planner.Plan(Still, [early, urgent]);

        Assert.That(plan, Is.EquivalentTo(new[]
        {
            new PlannedStay(urgent.Visit.CallId, "A", Start.AddHours(8.5), urgent.Visit.Stay),
            new PlannedStay(early.Visit.CallId, "A", Start.AddHours(12.5), early.Visit.Stay),
        }));
    }

    [Test]
    public void The_longer_turnaround_of_two_rule_versions_separates_added_stays()
    {
        var before = Still.Rules[0] with { Turnaround = TimeSpan.FromHours(4) };
        var after = before with { ValidFrom = Start.AddHours(11), Turnaround = TimeSpan.FromMinutes(30) };
        var first = Call(Start.AddHours(8), 4, priority: 5);
        var second = Call(Start.AddHours(12), 4, priority: 1);

        var plan = _planner.Plan(Still with { Rules = [before, after] }, [first, second]);

        Assert.That(plan.Single(stay => stay.CallId == second.Visit.CallId).Arrival, Is.EqualTo(Start.AddHours(16)));
    }

    [TestCase(47, 48)]
    [TestCase(48, null)]
    public void A_call_waits_up_to_and_including_48_hours(int closedHours, int? expectedDelay)
    {
        var call = Call(Start, 2);
        var closure = new Closure(Start.AddHours(-2), Start.AddHours(closedHours), "Storm");

        var plan = _planner.Plan(Still with { Closures = [closure] }, [call]);

        Assert.That(plan.SingleOrDefault()?.Arrival, Is.EqualTo(expectedDelay is { } hours ? Start.AddHours(hours) : null));
    }

    [Test]
    public void A_call_that_already_has_a_fixed_stay_is_not_added_again()
    {
        var call = Call(Start.AddHours(8), 4);
        var stay = new PlannedStay(call.Visit.CallId, "A", Start.AddHours(9), call.Visit.Stay);

        Assert.That(_planner.Plan(With(Still, [stay]), [call]), Is.Empty);
    }

    [Test]
    public void A_call_that_is_listed_twice_is_planned_once()
    {
        var call = Call(Start.AddHours(8), 4);

        Assert.That(_planner.Plan(Still, [call, call]), Has.Count.EqualTo(1));
    }

    [TestCase(1, 3, 18)]
    [TestCase(2, 4, 28)]
    [TestCase(3, 6, 40)]
    public void A_busy_harbour_gets_a_valid_plan_that_beats_first_come_first_served(int seed, int berthCount, int callCount)
    {
        var (state, calls) = Busy(seed, berthCount, callCount);

        var plan = _planner.Plan(state, calls);

        AssertValid(state, calls, plan);
        Assert.That(Cost(calls, plan), Is.LessThan(Cost(calls, PlaceInRequestOrder(state, calls))));
    }

    [Test]
    public void The_same_input_gives_the_same_plan()
    {
        var (state, calls) = Busy(4, 3, 20);

        Assert.That(new DayPlanner().Plan(state, calls), Is.EqualTo(_planner.Plan(state, calls)));
    }

    private static void AssertValid(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var visits = calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);
        var planned = With(state, plan);
        var visitPlanner = new VisitPlanner();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
            foreach (var stay in plan)
            {
                var visit = visits[stay.CallId];
                var delay = stay.Arrival - visit.RequestedArrival;
                Assert.That(visitPlanner.Check(planned, visit, stay.BerthCode, stay.Arrival), Is.Empty);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(delay.Ticks % TimeSpan.FromMinutes(MinutesPerStep).Ticks, Is.Zero);
            }
        }
    }
}
