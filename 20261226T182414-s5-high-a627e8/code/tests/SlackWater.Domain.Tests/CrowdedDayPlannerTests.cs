using NUnit.Framework;

namespace SlackWater.Domain.Tests;

[TestFixture(1)]
[TestFixture(2)]
[TestFixture(3)]
[NonParallelizable]
public sealed class CrowdedDayPlannerTests(int seed)
{
    private static readonly TimeSpan ProcessorLimit = TimeSpan.FromSeconds(10);
    private readonly CrowdedHarbour harbour = new(seed);
    private IReadOnlyList<PlannedStay> plan = [];
    private TimeSpan processorTime;

    [OneTimeSetUp]
    public void PlanTheDay()
    {
        var before = Environment.CpuUsage.TotalTime;
        plan = new DayPlanner().Plan(harbour.State, harbour.Calls);
        processorTime = Environment.CpuUsage.TotalTime - before;
    }

    [Test]
    public void Every_added_stay_keeps_every_rule_beside_all_others()
    {
        var state = harbour.State with { PlannedStays = [.. harbour.State.PlannedStays, .. plan] };
        var visits = harbour.Calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);

        var violations = plan.SelectMany(stay => new VisitPlanner().Check(state, visits[stay.CallId], stay.BerthCode, stay.Arrival));

        Assert.That(violations, Is.Empty);
    }

    [Test]
    public void Every_added_stay_is_a_call_with_its_own_length_and_an_allowed_delay()
    {
        var visits = harbour.Calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);

        Assert.That(plan, Is.Not.Empty);
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        Assert.Multiple(() =>
        {
            foreach (var stay in plan)
            {
                var delay = stay.Arrival - visits[stay.CallId].RequestedArrival;
                Assert.That(stay.Stay, Is.EqualTo(visits[stay.CallId].Stay));
                Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            }
        });
    }

    [Test]
    public void The_plan_costs_far_less_than_placing_calls_one_by_one() =>
        Assert.That(harbour.CostOf(plan), Is.LessThan(0.8 * harbour.CostOf(harbour.PlanOneByOne())));

    [Test]
    public void The_same_harbour_gives_the_same_plan() =>
        Assert.That(new DayPlanner().Plan(harbour.State, harbour.Calls), Is.EqualTo(plan));

    [Test]
    public void Planning_stays_within_the_processor_time_limit() =>
        Assert.That(processorTime, Is.LessThan(ProcessorLimit));
}
