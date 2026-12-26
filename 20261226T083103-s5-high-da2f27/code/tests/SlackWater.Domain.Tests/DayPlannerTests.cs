using NUnit.Framework;
using System.Diagnostics;

namespace SlackWater.Domain.Tests;

[Parallelizable(ParallelScope.All)]
public sealed class DayPlannerTests
{
    private static readonly HarbourState Crowded = Harbour.Crowded();
    private static readonly IReadOnlyList<DayCall> CrowdedCalls = Harbour.CrowdedCalls();
    private static readonly Lazy<IReadOnlyList<PlannedStay>> CrowdedPlan = new(() => new DayPlanner().Plan(Crowded, CrowdedCalls));

    [Test]
    public void Plan_WithoutCalls_IsEmpty() => Assert.That(new DayPlanner().Plan(Harbour.Still, []), Is.Empty);

    [Test]
    public void Plan_WithoutBerths_LeavesEveryCallOut() =>
        Assert.That(new DayPlanner().Plan(Harbour.Still with { Berths = [] }, [Harbour.Call(1, 10, 3)]), Is.Empty);

    [Test]
    public void Plan_ForOneCall_IsTheSuggestedSlot()
    {
        var call = Harbour.Call(2, 13, 5, draught: 6.0m);

        var stay = new DayPlanner().Plan(Crowded, [call]).Single();

        Assert.Multiple(() =>
        {
            Assert.That(stay.CallId, Is.EqualTo(call.Visit.CallId));
            Assert.That(stay.Stay, Is.EqualTo(call.Visit.Stay));
            Assert.That(new Slot(stay.BerthCode, stay.Arrival), Is.EqualTo(new VisitPlanner().Suggest(Crowded, call.Visit)));
        });
    }

    [Test]
    public void Plan_LetsAnUrgentShipGoFirst()
    {
        var early = Harbour.Call(1, 10, 10);
        var urgent = Harbour.Call(5, 11, 2);

        var plan = new DayPlanner().Plan(Harbour.Still, [early, urgent]);

        AssertArrivals(plan, (urgent, 11), (early, 15));
    }

    [Test]
    public void Plan_WorksAroundFixedStays()
    {
        var harbour = Harbour.AddAtSuggestedSlot(Harbour.Still, Harbour.Call(1, 10, 10));
        var call = Harbour.Call(5, 11, 2);

        var plan = new DayPlanner().Plan(harbour, [call]);

        AssertArrivals(plan, (call, 22));
    }

    [Test]
    public void Plan_LeavesOutOnlyTheShipThatCannotCome()
    {
        var tooLong = Harbour.Call(5, 10, 3, length: 110);
        var fits = Harbour.Call(1, 10, 3, length: 109);

        var plan = new DayPlanner().Plan(Harbour.Still, [tooLong, fits]);

        AssertArrivals(plan, (fits, 10));
    }

    [TestCase(57, true)]
    [TestCase(57.05, false)]
    public void Plan_DelaysAShipByAtMost48Hours(double reopensAtHour, bool isPlanned)
    {
        var closure = new Closure(Harbour.Start, Harbour.Start.AddHours(reopensAtHour), "Wreck");

        var plan = new DayPlanner().Plan(Harbour.Still with { Closures = [closure] }, [Harbour.Call(1, 10, 3)]);

        Assert.That(plan.Select(stay => stay.Arrival), Is.EqualTo(isPlanned ? [Harbour.Start.AddHours(58)] : Array.Empty<DateTimeOffset>()));
    }

    [Test]
    public void Plan_KeepsTheTurnaroundOfTheEarlierShip_WhenTheRulesChange()
    {
        var slow = Harbour.Rules with { Turnaround = TimeSpan.FromHours(4) };
        var quick = Harbour.Rules with { ValidFrom = Harbour.Start.AddHours(12), Turnaround = TimeSpan.Zero };
        var first = Harbour.Call(5, 10, 3);
        var second = Harbour.Call(1, 13, 3);

        var plan = new DayPlanner().Plan(Harbour.Still with { Rules = [slow, quick] }, [first, second]);

        AssertArrivals(plan, (first, 10), (second, 17));
    }

    [Test]
    public void Plan_ForACrowdedHarbour_BreaksNoRule()
    {
        var harbour = Crowded with { PlannedStays = [.. Crowded.PlannedStays, .. CrowdedPlan.Value] };
        var visits = CrowdedCalls.ToDictionary(call => call.Visit.CallId, call => call.Visit);

        Assert.That(CrowdedPlan.Value, Is.Not.Empty);
        Assert.That(CrowdedPlan.Value.Select(stay => stay.CallId), Is.Unique);
        Assert.Multiple(() =>
        {
            foreach (var stay in CrowdedPlan.Value)
            {
                var visit = visits[stay.CallId];
                var delay = stay.Arrival - visit.RequestedArrival;
                Assert.That(new VisitPlanner().Check(harbour, visit, stay.BerthCode, stay.Arrival), Is.Empty);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            }
        });
    }

    [Test]
    public void Plan_ForACrowdedHarbour_IsMuchCheaperThanOneByOne()
    {
        var oneByOne = CrowdedCalls.OrderBy(call => call.Visit.RequestedArrival).Aggregate(Crowded, Harbour.AddAtSuggestedSlot);
        var oneByOneCost = Harbour.Cost(oneByOne.PlannedStays, CrowdedCalls);

        Assert.That(Harbour.Cost(CrowdedPlan.Value, CrowdedCalls), Is.LessThan(0.8 * oneByOneCost));
    }

    [Test]
    public void Plan_ForTheSameInput_IsTheSame() =>
        Assert.That(new DayPlanner().Plan(Crowded, CrowdedCalls), Is.EqualTo(CrowdedPlan.Value));

    [Test]
    [NonParallelizable]
    public void Plan_StaysWithinTheProcessorTimeLimit()
    {
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;

        new DayPlanner().Plan(Crowded, CrowdedCalls);

        process.Refresh();
        Assert.That(process.TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    private static void AssertArrivals(IReadOnlyList<PlannedStay> plan, params (DayCall Call, double Hour)[] expected) =>
        Assert.That(
            plan.Select(stay => (stay.CallId, stay.Arrival)),
            Is.EquivalentTo(expected.Select(item => (item.Call.Visit.CallId, Harbour.Start.AddHours(item.Hour)))));
}
