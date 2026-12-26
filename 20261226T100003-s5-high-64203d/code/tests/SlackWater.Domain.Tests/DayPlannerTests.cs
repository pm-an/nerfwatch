using System.Diagnostics;
using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private static readonly DateTimeOffset Morning = Harbours.Start.AddHours(10);

    [Test]
    public void Plan_WithoutCalls_IsEmpty() =>
        Assert.That(new DayPlanner().Plan(Harbours.Seed(), []), Is.Empty);

    [TestCase(10, 180, "B", 1005)]
    [TestCase(8, 540, "A", 480)]
    public void Plan_OneCall_TakesTheSuggestedSlot(int requestedHour, int stayMinutes, string berth, int arrivalMinute)
    {
        var call = SeedExample(requestedHour, stayMinutes);

        var plan = new DayPlanner().Plan(Harbours.Seed(), [call]);

        var expected = new PlannedStay(call.Visit.CallId, berth, Harbours.Start.AddMinutes(arrivalMinute), call.Visit.Stay);
        Assert.That(plan, Is.EqualTo(new[] { expected }));
    }

    [Test]
    public void Plan_CallThatFitsNowhere_IsLeftOut() =>
        Assert.That(new DayPlanner().Plan(Harbours.Seed(), [SeedExample(10, 300)]), Is.Empty);

    [Test]
    public void Plan_UrgentCallRequestedLater_GoesFirst()
    {
        var patient = Harbours.Call(Morning, 1, 120);
        var urgent = Harbours.Call(Morning.AddMinutes(5), 5, 120);

        var plan = new DayPlanner().Plan(Harbours.AlwaysDeep(Harbours.Rules), [patient, urgent]);

        // 5 later, 120 alongside, 60 out through the channel and 60 in.
        Assert.That(ArrivalOf(plan, urgent), Is.EqualTo(urgent.Visit.RequestedArrival));
        Assert.That(ArrivalOf(plan, patient), Is.EqualTo(Morning.AddMinutes(245)));
    }

    [Test]
    public void Plan_RequestsNotWholeStepsApart_KeepsEachCallOnItsOwnSteps()
    {
        var patient = Harbours.Call(Morning, 1, 120);
        var urgent = Harbours.Call(Morning.AddMinutes(2), 5, 120);

        var plan = new DayPlanner().Plan(Harbours.AlwaysDeep(Harbours.Rules), [patient, urgent]);

        Assert.That(ArrivalOf(plan, urgent), Is.EqualTo(urgent.Visit.RequestedArrival));
        Assert.That(ArrivalOf(plan, patient), Is.EqualTo(Morning.AddMinutes(245)));
    }

    [Test]
    public void Plan_RoomForOneCallOnly_LeavesOutTheLowerPriority()
    {
        var harbour = Harbours.AlwaysDeep(Harbours.Rules) with
        {
            Closures = [new Closure(Morning.AddMinutes(200), Harbours.Start.AddDays(9), "Lock repair")],
        };
        var minor = Harbours.Call(Morning, 1, 120);
        var major = Harbours.Call(Morning.AddMinutes(5), 5, 120);

        var plan = new DayPlanner().Plan(harbour, [minor, major]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { major.Visit.CallId }));
    }

    [Test]
    public void Plan_StaysUnderDifferentRules_AreSeparatedByTheLongerTurnaround()
    {
        var before = Harbours.Rules with { Turnaround = TimeSpan.FromMinutes(240) };
        var after = Harbours.Rules with { ValidFrom = Morning.AddMinutes(60) };
        var early = Harbours.Call(Morning, 5, 120);
        var late = Harbours.Call(Morning.AddMinutes(65), 1, 120);

        var plan = new DayPlanner().Plan(Harbours.AlwaysDeep(before, after), [early, late]);

        Assert.That(ArrivalOf(plan, early), Is.EqualTo(Morning));
        Assert.That(ArrivalOf(plan, late), Is.EqualTo(Morning.AddMinutes(360)));
    }

    [Test]
    public void Plan_ArrivalAfterExactly48Hours_IsAllowed()
    {
        var harbour = Harbours.AlwaysDeep(Harbours.Rules) with
        {
            Closures = [new Closure(Morning.AddHours(-1), Morning.AddHours(47), "Storm")],
        };
        var call = Harbours.Call(Morning, 1, 120);

        Assert.That(ArrivalOf(new DayPlanner().Plan(harbour, [call]), call), Is.EqualTo(Morning.AddHours(48)));
    }

    [TestCase(1, 18, 5)]
    [TestCase(2, 30, 5)]
    [TestCase(3, 40, 5)]
    [TestCase(4, 30, 1)]
    public void Plan_BusyHarbour_IsValidAndCheaperThanOneByOne(int seed, int callCount, int requestGrid)
    {
        var (state, calls) = Harbours.Busy(seed, callCount, requestGrid);

        var plan = new DayPlanner().Plan(state, calls);

        AssertValid(state, calls, plan);
        Assert.That(Cost(calls, plan), Is.LessThan(Cost(calls, OneByOne.Plan(state, calls))));
    }

    [Test]
    public void Plan_SameInput_GivesTheSamePlan()
    {
        var (state, calls) = Harbours.Busy(5, 25, 5);

        Assert.That(new DayPlanner().Plan(state, calls), Is.EqualTo(new DayPlanner().Plan(state, calls)));
    }

    [TestCase(2, 8)]
    [TestCase(40, 8)]
    [TestCase(40, 365)]
    public void Plan_TakesLessThanTenSecondsOfProcessorTime(int callCount, int tideDays)
    {
        var (state, calls) = Harbours.Busy(6, callCount, 1, tideDays);
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;

        new DayPlanner().Plan(state, calls);

        process.Refresh();
        Assert.That(process.TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    private static DayCall SeedExample(int requestedHour, int stayMinutes) =>
        new(new Visit(Guid.NewGuid(), 80, 6.4m, false, Harbours.Start.AddHours(requestedHour), TimeSpan.FromMinutes(stayMinutes)), 1);

    private static DateTimeOffset ArrivalOf(IReadOnlyList<PlannedStay> plan, DayCall call) =>
        plan.Single(stay => stay.CallId == call.Visit.CallId).Arrival;

    private static void AssertValid(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var rules = new VisitPlanner();
        var harbour = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var delay = stay.Arrival - visit.RequestedArrival;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(rules.Check(harbour, visit, stay.BerthCode, stay.Arrival), Is.Empty);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            }
        }
    }

    private static double Cost(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan) => calls.Sum(call =>
        call.Priority * (plan.SingleOrDefault(stay => stay.CallId == call.Visit.CallId) is { } stay
            ? (stay.Arrival - call.Visit.RequestedArrival).TotalMinutes
            : 4320));
}
