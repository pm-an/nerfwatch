using System.Diagnostics;
using NUnit.Framework;
using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public class DayPlannerTests
{
    private readonly VisitPlanner visits = new();
    private readonly DayPlanner planner = new();

    [Test]
    public void EveryAddedStayHoldsEveryRule()
    {
        var fixedStay = new PlannedStay(Guid.NewGuid(), "C", At(1, 18), TimeSpan.FromHours(4));
        var state = State(fixedStay) with { Closures = [new Closure(At(2, 6), At(2, 8), "dredging")] };
        var calls = Fleet(30);

        var plan = planner.Plan(state, calls);

        Assert.That(plan, Is.Not.Empty);
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var others = plan.Where(other => other.CallId != stay.CallId).Append(fixedStay).ToArray();
            var delay = stay.Arrival - visit.RequestedArrival;
            using var scope = Assert.EnterMultipleScope();
            Assert.That(visits.Check(state with { PlannedStays = others }, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
        }
    }

    [Test]
    public void CostsLessThanPlacingCallsOneByOne()
    {
        var calls = Fleet(30);

        var cost = DayPlanCost.Of(calls, planner.Plan(State(), calls));

        Assert.That(cost, Is.LessThan(DayPlanCost.Of(calls, OneByOne(calls))));
    }

    [Test]
    public void TheSameInputGivesTheSamePlan()
    {
        var calls = Fleet(20);

        Assert.That(planner.Plan(State(), calls), Is.EqualTo(planner.Plan(State(), calls)));
    }

    [Test]
    public void ALargeHarbourStaysWithinTheTimeLimit()
    {
        var state = State() with { Berths = [.. SeedHarbour.Berths, new("D", 150m, 8m, true), new("E", 150m, 8m, false), new("F", 120m, 7m, true)] };
        var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;

        planner.Plan(state, Fleet(40));

        process.Refresh();
        Assert.That(process.TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    [Test]
    public void TheMoreUrgentShipGoesFirst()
    {
        var calls = new[] { new DayCall(Visit(At(1, 6), draught: 3m), 1), new DayCall(Visit(At(1, 6), draught: 3m), 5) };

        var plan = planner.Plan(State(), calls);

        Assert.That(plan.Single(stay => stay.Arrival == At(1, 6)).CallId, Is.EqualTo(calls[1].Visit.CallId));
    }

    [Test]
    public void LeavesOutAShipNoBerthCanTake()
    {
        var calls = new[] { new DayCall(Visit(At(1, 6), length: 500m), 3) };

        var plan = planner.Plan(State(), calls);

        Assert.That(plan, Is.Empty);
        Assert.That(DayPlanCost.Of(calls, plan), Is.EqualTo(3 * 4320));
    }

    [Test]
    public void CostIsPriorityTimesMinutesOfWaiting()
    {
        var call = new DayCall(Visit(At(1, 6)), 4);
        var stay = new PlannedStay(call.Visit.CallId, "A", At(1, 6, 25), call.Visit.Stay);

        Assert.That(DayPlanCost.Of([call], [stay]), Is.EqualTo(100));
    }

    private static DayCall[] Fleet(int size) =>
    [
        .. Enumerable.Range(0, size).Select(i => new DayCall(
            Visit(At(1, 2).AddMinutes(i * 95 % 2400), stayHours: 2 + (i % 7), length: 60 + (i * 13 % 80), draught: 3m + (i % 5 * 0.6m), power: i % 4 == 0),
            1 + (i % 5))),
    ];

    private List<PlannedStay> OneByOne(IReadOnlyList<DayCall> calls)
    {
        var stays = new List<PlannedStay>();
        foreach (var call in calls.OrderBy(call => call.Visit.RequestedArrival))
        {
            var slot = visits.Suggest(State([.. stays]), call.Visit);
            if (slot is not null)
            {
                stays.Add(new PlannedStay(call.Visit.CallId, slot.BerthCode, slot.Arrival, call.Visit.Stay));
            }
        }

        return stays;
    }
}
