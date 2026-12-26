using NUnit.Framework;

namespace SlackWater.Domain.Tests;

[TestFixture]
[Parallelizable(ParallelScope.All)]
public sealed class DayPlannerTests
{
    private static readonly DateTimeOffset Morning = new(2027, 3, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly HarbourRules Rules =
        new(Morning.AddYears(-1), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    [Test]
    public void No_calls_give_an_empty_plan() =>
        Assert.That(new DayPlanner().Plan(DeepHarbour(Rules), []), Is.Empty);

    [Test]
    public void Lone_call_gets_its_suggested_slot()
    {
        var tides = new List<TidePoint>
        {
            new(Morning.AddHours(-2), 4.4m), new(Morning.AddHours(4), 0.8m), new(Morning.AddHours(10), 4.2m), new(Morning.AddHours(16), 0.7m),
        };
        var state = DeepHarbour(Rules) with { Tides = tides };
        var call = Call(Morning.AddHours(2), hours: 2, priority: 1, draught: 6.4m);
        var suggestion = new VisitPlanner().Suggest(state, call.Visit)!;

        var plan = new DayPlanner().Plan(state, [call]);

        Assert.That(suggestion.Arrival, Is.GreaterThan(call.Visit.RequestedArrival));
        Assert.That(plan, Is.EqualTo(new[] { new PlannedStay(call.Visit.CallId, suggestion.BerthCode, suggestion.Arrival, call.Visit.Stay) }));
    }

    [Test]
    public void Urgent_call_goes_before_an_earlier_one_when_that_is_cheaper()
    {
        var patient = Call(Morning, hours: 12, priority: 1);
        var urgent = Call(Morning.AddMinutes(5), hours: 2, priority: 5);

        var plan = new DayPlanner().Plan(DeepHarbour(Rules), [patient, urgent]);

        Assert.That(ArrivalOf(urgent, plan), Is.EqualTo(Morning.AddMinutes(5)));
        Assert.That(ArrivalOf(patient, plan), Is.EqualTo(Morning.AddMinutes(245)));
    }

    [Test]
    public void Least_urgent_call_is_left_out_when_not_all_fit()
    {
        var least = Call(Morning, hours: 30, priority: 1);
        var others = new[] { Call(Morning, hours: 30, priority: 4), Call(Morning, hours: 30, priority: 5) };

        var plan = new DayPlanner().Plan(DeepHarbour(Rules), [least, .. others]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EquivalentTo(others.Select(call => call.Visit.CallId)));
    }

    [Test]
    public void Call_that_fits_no_berth_is_left_out()
    {
        var tooLong = Call(Morning, hours: 2, priority: 5, length: 200);
        var fitting = Call(Morning, hours: 2, priority: 1);

        var plan = new DayPlanner().Plan(DeepHarbour(Rules), [tooLong, fitting]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { fitting.Visit.CallId }));
    }

    [Test]
    public void Fixed_stay_keeps_its_place_and_is_not_returned()
    {
        var call = Call(Morning, hours: 2, priority: 5);
        var state = DeepHarbour(Rules) with { PlannedStays = [new PlannedStay(Guid.NewGuid(), "A", Morning, TimeSpan.FromHours(4))] };

        var plan = new DayPlanner().Plan(state, [call]);

        Assert.That(plan, Has.Count.EqualTo(1));
        Assert.That(ArrivalOf(call, plan), Is.EqualTo(Morning.AddHours(6)));
    }

    [Test]
    public void Call_that_already_has_a_fixed_stay_is_not_planned_again()
    {
        var call = Call(Morning, hours: 2, priority: 5);
        var state = DeepHarbour(Rules) with { PlannedStays = [new PlannedStay(call.Visit.CallId, "A", Morning, call.Visit.Stay)] };

        Assert.That(new DayPlanner().Plan(state, [call]), Is.Empty);
    }

    [TestCase(180, 30)]
    [TestCase(30, 180)]
    public void Ships_under_different_rules_are_separated_by_the_longer_turnaround(int turnaroundBefore, int turnaroundAfter)
    {
        var state = DeepHarbour(
            Rules with { Turnaround = TimeSpan.FromMinutes(turnaroundBefore) },
            Rules with { ValidFrom = Morning.AddHours(1), Turnaround = TimeSpan.FromMinutes(turnaroundAfter) });
        var first = Call(Morning, hours: 2, priority: 5);
        var second = Call(Morning.AddHours(1), hours: 2, priority: 1);

        var plan = new DayPlanner().Plan(state, [first, second]);

        Assert.That(ArrivalOf(first, plan), Is.EqualTo(Morning));
        Assert.That(ArrivalOf(second, plan), Is.EqualTo(Morning.AddHours(5)));
    }

    private static HarbourState DeepHarbour(params HarbourRules[] rules) => new(
        [new Berth("A", 120, 9.0m, true)],
        [new TidePoint(Morning.AddDays(-1), 4.0m), new TidePoint(Morning.AddDays(5), 4.0m)],
        rules,
        [],
        []);

    private static DayCall Call(DateTimeOffset requested, int hours, int priority, decimal draught = 4.0m, decimal length = 80) =>
        new(new Visit(Guid.NewGuid(), length, draught, false, requested, TimeSpan.FromHours(hours)), priority);

    private static DateTimeOffset ArrivalOf(DayCall call, IReadOnlyList<PlannedStay> plan) =>
        plan.Single(stay => stay.CallId == call.Visit.CallId).Arrival;
}
