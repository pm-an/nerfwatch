using System.Diagnostics;
using static SlackWater.Domain.Tests.Harbours;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private readonly DayPlanner planner = new();
    private readonly VisitPlanner rules = new();

    [Test]
    public void Without_calls_the_plan_is_empty() => Assert.That(planner.Plan(Seed, []), Is.Empty);

    [Test]
    public void A_ship_alone_gets_its_suggested_slot()
    {
        var call = new DayCall(Ship(), 3);

        var plan = planner.Plan(Seed, [call]);

        Assert.That(plan, Is.EqualTo((PlannedStay[])[new(call.Visit.CallId, "B", At("2027-03-01 16:45"), call.Visit.Stay)]));
    }

    [Test]
    public void A_ship_no_berth_can_take_is_left_out() =>
        Assert.That(planner.Plan(Seed, [new DayCall(Ship(length: 170), 5)]), Is.Empty);

    [Test]
    public void The_ship_with_the_higher_priority_goes_first()
    {
        var minor = new DayCall(Ship("2027-03-01 12:00"), 1);
        var major = new DayCall(Ship("2027-03-01 12:05"), 5);

        var plan = planner.Plan(AlwaysDeep(), [minor, major]);

        Assert.That(plan.Single(stay => stay.CallId == major.Visit.CallId).Arrival, Is.EqualTo(At("2027-03-01 12:05")));
    }

    [Test]
    public void A_long_stay_waits_for_a_short_one_when_that_costs_less()
    {
        var harbour = AlwaysDeep() with { Berths = [new("A", 120m, 9m, true)] };
        var calls = new[] { new DayCall(Ship("2027-03-01 12:00", 12), 1), new DayCall(Ship("2027-03-01 13:00", 2), 1) };

        var plan = planner.Plan(harbour, calls);

        Assert.That(plan.Single(stay => stay.CallId == calls[1].Visit.CallId).Arrival, Is.EqualTo(At("2027-03-01 13:00")));
        Assert.That(PlanCost.Of(calls, plan), Is.EqualTo(300));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void A_busy_harbour_gets_a_valid_plan_that_beats_first_come_first_served(int seed)
    {
        var (harbour, calls) = BusyHarbour(seed);

        var plan = planner.Plan(harbour, calls);

        AssertValid(harbour, calls, plan);
        Assert.That(PlanCost.Of(calls, plan), Is.LessThan(PlanCost.Of(calls, FirstComeFirstServed(harbour, calls)) * 0.9));
    }

    [Test]
    public void The_same_harbour_gets_the_same_plan_in_time()
    {
        var (harbour, calls) = BusyHarbour(4);
        var before = Process.GetCurrentProcess().TotalProcessorTime;

        var first = planner.Plan(harbour, calls);
        var spent = Process.GetCurrentProcess().TotalProcessorTime - before;

        Assert.That(spent, Is.LessThan(TimeSpan.FromSeconds(10)));
        Assert.That(new DayPlanner().Plan(harbour, calls), Is.EqualTo(first));
    }

    private void AssertValid(HarbourState harbour, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var visits = calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);
        var planned = harbour with { PlannedStays = [.. harbour.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        Assert.Multiple(() =>
        {
            foreach (var stay in plan)
            {
                var visit = visits[stay.CallId];
                var wait = stay.Arrival - visit.RequestedArrival;
                Assert.That(rules.Check(planned, visit, stay.BerthCode, stay.Arrival), Is.Empty);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(wait, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(wait.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            }
        });
    }

    private List<PlannedStay> FirstComeFirstServed(HarbourState harbour, IReadOnlyList<DayCall> calls)
    {
        var stays = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            var slot = rules.Suggest(harbour with { PlannedStays = [.. harbour.PlannedStays, .. stays] }, visit);
            if (slot is not null)
            {
                stays.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return stays;
    }

    /// <summary>Twenty ships in two days, a fixed stay, a closure and new rules on the way.</summary>
    private static (HarbourState Harbour, List<DayCall> Calls) BusyHarbour(int seed)
    {
        var random = new Random(seed);
        var newRules = Rules with
        {
            ValidFrom = At("2027-03-02 06:00"),
            Transit = TimeSpan.FromMinutes(45),
            Turnaround = TimeSpan.FromMinutes(50),
        };
        var tides = Enumerable.Range(0, 24)
            .Select(i => new TidePoint(At("2027-02-28 18:00").AddMinutes(i * 372), i % 2 == 0 ? 0.7m : 4.3m));
        var harbour = Seed with
        {
            Tides = [.. tides],
            Rules = [Rules, newRules],
            Closures = [new(At("2027-03-01 18:00"), At("2027-03-01 20:00"), "Dredging")],
            PlannedStays = [Stay("C", "2027-03-01 06:00", 12.5)],
        };
        var calls = Enumerable.Range(0, 20).Select(_ => new DayCall(
            new Visit(
                Guid.NewGuid(),
                random.Next(40, 160),
                random.Next(30, 75) / 10m,
                random.Next(4) == 0,
                At("2027-03-01 00:00").AddMinutes(random.Next(0, 2880)),
                TimeSpan.FromMinutes(random.Next(120, 720))),
            random.Next(1, 6)));
        return (harbour, [.. calls]);
    }
}
