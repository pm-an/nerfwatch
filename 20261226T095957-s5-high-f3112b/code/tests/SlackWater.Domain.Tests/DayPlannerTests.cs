using System.Diagnostics;
using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private static readonly DateTimeOffset Morning = new(2027, 3, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan ProcessorTimeLimit = TimeSpan.FromSeconds(10);
    private readonly DayPlanner _planner = new();

    [Test]
    public void Plan_WithoutCalls_IsEmpty()
    {
        Assert.That(_planner.Plan(DeepHarbour("A"), []), Is.Empty);
    }

    [Test]
    public void Plan_CallWithFreeHarbour_ArrivesAsRequested()
    {
        var call = Call(1, Morning, hours: 3);

        var plan = _planner.Plan(DeepHarbour("A"), [call]);

        Assert.That(plan, Is.EqualTo(new[] { new PlannedStay(call.Visit.CallId, "A", Morning, call.Visit.Stay) }));
    }

    [Test]
    public void Plan_TwoCallsForOneBerth_LetsTheHigherPriorityGoFirst()
    {
        var minor = Call(1, Morning, hours: 3);
        var major = Call(5, Morning, hours: 3);

        var plan = _planner.Plan(DeepHarbour("A"), [minor, major]);

        Assert.That(ArrivalOf(major, plan), Is.EqualTo(Morning));
        Assert.That(ArrivalOf(minor, plan), Is.EqualTo(Morning.AddHours(5)), "after the stay and both transits");
    }

    [Test]
    public void Plan_TwoCallsForTwoBerths_SharesTheChannel()
    {
        var minor = Call(1, Morning, hours: 3);
        var major = Call(5, Morning, hours: 3);

        var plan = _planner.Plan(DeepHarbour("A", "B"), [minor, major]);

        Assert.That(ArrivalOf(major, plan), Is.EqualTo(Morning));
        Assert.That(ArrivalOf(minor, plan), Is.EqualTo(Morning.AddHours(1)));
    }

    [Test]
    public void Plan_TurnaroundGrowsBetweenTwoStays_KeepsTheLongerOne()
    {
        var harbour = DeepHarbour("A");
        var laterRules = harbour.Rules[0] with { ValidFrom = Morning.AddHours(1), Turnaround = TimeSpan.FromHours(6) };
        harbour = harbour with { Rules = [laterRules, .. harbour.Rules] };
        var minor = Call(1, Morning, hours: 3);
        var major = Call(5, Morning, hours: 3);

        var plan = _planner.Plan(harbour, [minor, major]);

        Assert.That(ArrivalOf(major, plan), Is.EqualTo(Morning));
        Assert.That(ArrivalOf(minor, plan), Is.EqualTo(Morning.AddHours(9)));
    }

    [Test]
    public void Plan_FixedStay_IsKeptAndNotReturned()
    {
        var planned = Call(1, Morning, hours: 3);
        var waiting = Call(5, Morning, hours: 3);
        var harbour = DeepHarbour("A") with { PlannedStays = [new PlannedStay(planned.Visit.CallId, "A", Morning, planned.Visit.Stay)] };

        var plan = _planner.Plan(harbour, [planned, waiting]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { waiting.Visit.CallId }));
        Assert.That(ArrivalOf(waiting, plan), Is.EqualTo(Morning.AddHours(5)));
    }

    [Test]
    public void Plan_VesselThatFitsNoBerth_IsLeftOut()
    {
        var tooLong = Call(5, Morning, hours: 3, vesselLength: 500);
        var fitting = Call(1, Morning, hours: 3);

        var plan = _planner.Plan(DeepHarbour("A"), [tooLong, fitting]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { fitting.Visit.CallId }));
    }

    [TestCase(0, 1)]
    [TestCase(5, 0)]
    public void Plan_HarbourOpensLate_AllowsArrivalsUpToAndIncluding48Hours(int extraMinutes, int plannedCalls)
    {
        var opens = Morning.AddHours(47).AddMinutes(extraMinutes);
        var harbour = DeepHarbour("A") with { Closures = [new Closure(Morning.AddDays(-1), opens, "Dredging")] };

        var plan = _planner.Plan(harbour, [Call(1, Morning, hours: 3)]);

        Assert.That(plan, Has.Count.EqualTo(plannedCalls));
    }

    [Test]
    public void Plan_FewCalls_CostsNoMoreThanPlacingThemInAnyOrder()
    {
        var (harbour, calls) = RandomHarbour.Create(seed: 4, callCount: 5);

        var cost = PlanCost.Of(calls, _planner.Plan(harbour, calls));

        Assert.That(cost, Is.LessThanOrEqualTo(Orders(calls).Min(order => PlanCost.OneByOne(harbour, order))));
    }

    [Test]
    public void Plan_SameInput_GivesTheSamePlan()
    {
        var (harbour, calls) = RandomHarbour.Create(seed: 5, callCount: 10);

        Assert.That(new DayPlanner().Plan(harbour, calls), Is.EqualTo(_planner.Plan(harbour, calls)));
    }

    [TestCase(1, 18)]
    [TestCase(2, 30)]
    [TestCase(3, 40)]
    public void Plan_BusyHarbour_IsValidCheapAndInTime(int seed, int callCount)
    {
        var (harbour, calls) = RandomHarbour.Create(seed, callCount);
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;

        var plan = _planner.Plan(harbour, calls);

        process.Refresh();
        Assert.That(process.TotalProcessorTime - before, Is.LessThan(ProcessorTimeLimit));
        AssertValid(harbour, calls, plan);
        var firstCome = PlanCost.OneByOne(harbour, calls.OrderBy(call => call.Visit.RequestedArrival));
        Assert.That(PlanCost.Of(calls, plan), Is.LessThan(firstCome));
    }

    private static void AssertValid(HarbourState harbour, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var visits = calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);
        var complete = harbour with { PlannedStays = [.. harbour.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        using var scope = Assert.EnterMultipleScope();
        foreach (var stay in plan)
        {
            var visit = visits[stay.CallId];
            var delay = stay.Arrival - visit.RequestedArrival;
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(delay.TotalMinutes % 5, Is.Zero);
            Assert.That(new VisitPlanner().Check(complete, visit, stay.BerthCode, stay.Arrival), Is.Empty);
        }
    }

    private static IEnumerable<IReadOnlyList<DayCall>> Orders(IReadOnlyList<DayCall> calls) =>
        calls.Count == 0
            ? [[]]
            : calls.SelectMany(first => Orders([.. calls.Where(call => call != first)]).Select(IReadOnlyList<DayCall> (rest) => [first, .. rest]));

    private static DateTimeOffset ArrivalOf(DayCall call, IReadOnlyList<PlannedStay> plan) =>
        plan.Single(stay => stay.CallId == call.Visit.CallId).Arrival;

    private static DayCall Call(int priority, DateTimeOffset requested, int hours, decimal vesselLength = 80) =>
        new(new Visit(Guid.NewGuid(), vesselLength, 5, false, requested, TimeSpan.FromHours(hours)), priority);

    private static HarbourState DeepHarbour(params string[] berthCodes) => new(
        [.. berthCodes.Select(code => new Berth(code, 200, 20, true))],
        [new TidePoint(Morning.AddDays(-2), 1), new TidePoint(Morning.AddDays(5), 1)],
        [new HarbourRules(Morning.AddDays(-30), 20, 1, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromHours(1))],
        [],
        []);
}
