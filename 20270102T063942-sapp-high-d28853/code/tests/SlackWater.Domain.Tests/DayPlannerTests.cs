using System.Diagnostics;
using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private static readonly DateTimeOffset Start = Seed.At("2027-03-01 00:00");

    private readonly VisitPlanner visits = new();
    private readonly DayPlanner planner = new();

    [Test]
    public void The_more_urgent_ship_goes_first()
    {
        var routine = new DayCall(Seed.Visit("2027-03-01 08:00", 2, draught: 3), 1);
        var urgent = new DayCall(Seed.Visit("2027-03-01 08:00", 2, draught: 3), 5);

        var plan = planner.Plan(Seed.State, [routine, urgent]);

        Assert.That(plan.Single(stay => stay.CallId == urgent.Visit.CallId).Arrival, Is.EqualTo(urgent.Visit.RequestedArrival));
    }

    [Test]
    public void A_call_that_cannot_come_in_is_left_out()
    {
        var impossible = new DayCall(Seed.Visit("2027-03-01 08:00", 2, draught: 20), 5);

        Assert.That(planner.Plan(Seed.State, [impossible]), Is.Empty);
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void A_busy_harbour_gets_a_valid_plan_that_beats_first_come_first_served_in_time(int seed)
    {
        var (state, calls) = BusyHarbour(seed);

        var before = Process.GetCurrentProcess().TotalProcessorTime;
        var plan = planner.Plan(state, calls);
        var spent = Process.GetCurrentProcess().TotalProcessorTime - before;

        AssertValid(state, calls, plan);
        Assert.Multiple(() =>
        {
            Assert.That(spent, Is.LessThan(TimeSpan.FromSeconds(10)));
            Assert.That(DayPlanCost.Of(calls, plan), Is.LessThan(DayPlanCost.Of(calls, FirstComeFirstServed(state, calls))));
        });
    }

    [Test]
    public void The_same_day_gives_the_same_plan()
    {
        var (state, calls) = BusyHarbour(4);

        Assert.That(planner.Plan(state, calls), Is.EqualTo(new DayPlanner().Plan(state, [.. calls.Reverse()])));
    }

    [Test]
    public void The_cost_counts_priority_times_waiting_and_three_days_for_a_call_left_out()
    {
        var planned = new DayCall(Seed.Visit("2027-03-01 08:00", 2), 2);
        var leftOut = new DayCall(Seed.Visit("2027-03-01 08:00", 2), 3);
        var stay = new PlannedStay(planned.Visit.CallId, "A", Seed.At("2027-03-01 08:25"), planned.Visit.Stay);

        Assert.That(DayPlanCost.Of([planned, leftOut], [stay]), Is.EqualTo((2 * 25) + (3 * 4320)));
    }

    private void AssertValid(HarbourState state, DayCall[] calls, IReadOnlyList<PlannedStay> plan)
    {
        var after = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var delay = stay.Arrival - visit.RequestedArrival;
            Assert.Multiple(() =>
            {
                Assert.That(visits.Check(after, visit, stay.BerthCode, stay.Arrival), Is.Empty);
                Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(delay.TotalMinutes % 5, Is.Zero);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            });
        }
    }

    private List<PlannedStay> FirstComeFirstServed(HarbourState state, DayCall[] calls)
    {
        var plan = new List<PlannedStay>();
        foreach (var call in calls.OrderBy(call => call.Visit.RequestedArrival))
        {
            var slot = visits.Suggest(state with { PlannedStays = [.. state.PlannedStays, .. plan] }, call.Visit);
            if (slot is not null)
            {
                plan.Add(new PlannedStay(call.Visit.CallId, slot.BerthCode, slot.Arrival, call.Visit.Stay));
            }
        }

        return plan;
    }

    /// <summary>Forty calls in two days, with a fixed stay, a closure and rules that change half-way.</summary>
    private static (HarbourState State, DayCall[] Calls) BusyHarbour(int seed)
    {
        var random = new Random(seed);
        var tides = Enumerable.Range(0, 40)
            .Select(i => new TidePoint(Start.AddMinutes((i - 2) * 372), i % 2 == 0 ? 0.7m : 4.3m))
            .ToArray();
        var later = Seed.Rules with { ValidFrom = Start.AddHours(30), Turnaround = TimeSpan.FromMinutes(45), Transit = TimeSpan.FromMinutes(40) };
        var fixedStay = new PlannedStay(Guid.NewGuid(), "C", Start.AddHours(20), TimeSpan.FromHours(6));
        var closure = new Closure(Start.AddHours(9), Start.AddHours(12), "Dredging");
        var state = new HarbourState(Seed.Berths, tides, [Seed.Rules, later], [closure], [fixedStay]);
        var calls = Enumerable.Range(0, 40)
            .Select(i => new DayCall(
                new Visit(
                    new Guid(i, 0, 0, new byte[8]), random.Next(50, 150), random.Next(35, 68) / 10m, random.Next(4) == 0,
                    Start.AddMinutes(5 * random.Next(576)), TimeSpan.FromMinutes(30 * random.Next(4, 25))),
                random.Next(1, 6)))
            .ToArray();
        return (state, calls);
    }
}
