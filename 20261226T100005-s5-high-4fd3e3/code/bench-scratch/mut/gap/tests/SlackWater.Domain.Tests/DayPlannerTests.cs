using System.Diagnostics;
using NUnit.Framework;
using static SlackWater.Domain.Tests.Harbours;

namespace SlackWater.Domain.Tests;

[Parallelizable(ParallelScope.Children)]
public sealed class DayPlannerTests
{
    private readonly DayPlanner planner = new();

    [Test]
    public void Plan_WithoutCalls_IsEmpty() => Assert.That(planner.Plan(Seed, []), Is.Empty);

    [TestCase("2027-03-01 10:00", 3, "2027-03-01 16:45")]
    [TestCase("2027-03-01 08:00", 9, "2027-03-01 08:00")]
    public void Plan_OneCall_ArrivesAtTheSuggestedTime(string requested, double stayHours, string expected)
    {
        var call = Call(requested, stayHours, draught: 6.4m);

        var plan = planner.Plan(Seed, [call]);

        AssertAllowed(Seed, [call], plan);
        Assert.That(plan.Single().Arrival, Is.EqualTo(At(expected)));
    }

    [Test]
    public void Plan_CallThatFitsNowhere_IsLeftOutAndOthersArePlanned()
    {
        var impossible = Call("2027-03-01 10:00", 5, priority: 5, draught: 6.4m);
        var possible = Call("2027-03-01 10:00", 3, draught: 6.4m);

        var plan = planner.Plan(Seed, [impossible, possible]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { possible.Visit.CallId }));
    }

    [Test]
    public void Plan_ArrivalExactly48HoursLater_IsUsed()
    {
        var call = Call("2027-03-01 08:00", 2);
        var state = DeepSingleBerth with { Closures = [new(At("2027-02-28 00:00"), At("2027-03-03 07:00"), "Ice")] };

        Assert.That(planner.Plan(state, [call]).Single().Arrival, Is.EqualTo(At("2027-03-03 08:00")));
    }

    [Test]
    public void Plan_FirstFreeArrivalAfter48Hours_IsLeftOut()
    {
        var call = Call("2027-03-01 08:00", 2);
        var state = DeepSingleBerth with { Closures = [new(At("2027-02-28 00:00"), At("2027-03-03 07:05"), "Ice")] };

        Assert.That(planner.Plan(state, [call]), Is.Empty);
    }

    [Test]
    public void Plan_TwoCallsForOneBerth_HigherPriorityGoesFirst()
    {
        var early = Call("2027-03-01 08:00", 6, priority: 1);
        var urgent = Call("2027-03-01 09:00", 6, priority: 5);

        var plan = planner.Plan(DeepSingleBerth, [early, urgent]);

        AssertAllowed(DeepSingleBerth, [early, urgent], plan);
        Assert.That(plan.Single(stay => stay.CallId == urgent.Visit.CallId).Arrival, Is.EqualTo(At("2027-03-01 09:00")));
    }

    [Test]
    public void Plan_CallCostsOthersMoreThanLeavingItOut_IsLeftOut()
    {
        var cheap = Call("2027-03-01 08:00", 100, priority: 1);
        var urgent = Call("2027-03-01 09:00", 100, priority: 5);

        var plan = planner.Plan(DeepSingleBerth, [cheap, urgent]);

        Assert.That(plan, Is.EqualTo(new[] { StayOf(urgent, "A", "2027-03-01 09:00") }));
    }

    [Test]
    public void Plan_FixedStay_StaysAndIsNotReturned()
    {
        var planned = Call("2027-03-01 08:00", 4);
        var waiting = Call("2027-03-01 08:00", 4, priority: 5);
        var state = DeepSingleBerth with { PlannedStays = [StayOf(planned, "A", "2027-03-01 08:00")] };

        var plan = planner.Plan(state, [planned, waiting]);

        Assert.That(plan, Is.EqualTo(new[] { StayOf(waiting, "A", "2027-03-01 14:00") }));
    }

    [Test]
    public void Plan_RulesChangeBetweenTwoStays_KeepsTheLongerTurnaround()
    {
        var first = Call("2027-03-01 08:00", 6, priority: 5);
        var second = Call("2027-03-01 14:00", 6);
        var before = DeepSingleBerth.Rules[0] with { Turnaround = TimeSpan.FromHours(5) };
        var after = before with { ValidFrom = At("2027-03-01 12:00"), Turnaround = TimeSpan.FromMinutes(30) };
        var state = DeepSingleBerth with { Rules = [before, after] };

        var plan = planner.Plan(state, [first, second]);

        AssertAllowed(state, [first, second], plan);
        Assert.That(plan.Single(stay => stay.CallId == second.Visit.CallId).Arrival, Is.EqualTo(At("2027-03-01 19:00")));
    }

    [Test]
    public void Plan_FewCalls_IsAsCheapAsTheBestOrder()
    {
        var (state, calls) = Crowded(seed: 7, callCount: 5, minuteStep: 5);

        var plan = planner.Plan(state, calls);

        AssertAllowed(state, calls, plan);
        Assert.That(Cost(calls, plan), Is.LessThanOrEqualTo(Orders([.. calls]).Min(order => Cost(calls, OneByOne(state, order)))));
    }

    [TestCase(1, 18, 5)]
    [TestCase(2, 40, 5)]
    [TestCase(3, 30, 1)]
    public void Plan_CrowdedHarbour_IsAllowedAndMuchCheaperThanOneByOne(int seed, int callCount, int minuteStep)
    {
        var (state, calls) = Crowded(seed, callCount, minuteStep);

        var plan = planner.Plan(state, calls);

        AssertAllowed(state, calls, plan);
        var oneByOne = Cost(calls, OneByOne(state, calls.OrderBy(call => call.Visit.RequestedArrival)));
        Assert.That(Cost(calls, plan), Is.LessThan(0.9 * oneByOne));
    }

    [Test]
    [NonParallelizable]
    public void Plan_SameInput_GivesTheSamePlanWithinTheTimeLimit()
    {
        var (state, calls) = Crowded(seed: 4, callCount: 40, minuteStep: 5);
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;

        var plan = planner.Plan(state, calls);

        process.Refresh();
        Assert.That(process.TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
        Assert.That(new DayPlanner().Plan(state, calls), Is.EqualTo(plan));
    }

    private static IEnumerable<DayCall[]> Orders(DayCall[] calls) => calls.Length == 0
        ? [[]]
        : calls.SelectMany(first => Orders([.. calls.Where(call => call != first)]).Select(rest => (DayCall[])[first, .. rest]));
}
