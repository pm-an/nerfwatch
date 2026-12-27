using System.Diagnostics;
using static SlackWater.Domain.Tests.Harbour;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private static readonly TimeSpan ProcessorLimit = TimeSpan.FromSeconds(10);

    private readonly DayPlanner dayPlanner = new();
    private readonly VisitPlanner visitPlanner = new();

    [Test]
    public void Nothing_to_plan_gives_an_empty_plan() => Assert.That(dayPlanner.Plan(Seed, []), Is.Empty);

    [Test]
    public void Ship_that_nothing_hinders_arrives_when_it_asked_to()
    {
        var call = new DayCall(Ship("2027-03-01 10:03"), 1);
        Assert.That(dayPlanner.Plan(Seed, [call]), Is.EqualTo(new[]
        {
            new PlannedStay(call.Visit.CallId, "B", call.Visit.RequestedArrival, call.Visit.Stay),
        }));
    }

    [Test]
    public void Most_important_ship_goes_first()
    {
        var minor = new DayCall(Ship("2027-03-01 10:00"), 1);
        var major = new DayCall(Ship("2027-03-01 10:00"), 5);
        var plan = dayPlanner.Plan(Seed, [minor, major]);
        Assert.Multiple(() =>
        {
            Assert.That(ArrivalOf(plan, major), Is.EqualTo(At("2027-03-01 10:00")));
            Assert.That(ArrivalOf(plan, minor), Is.EqualTo(At("2027-03-01 11:00")));
        });
    }

    [Test]
    public void Ship_waits_longer_when_that_spares_the_others()
    {
        // One berth: the long stay asked first, but the two short ones behind it would both wait for it.
        // It comes in after the second one has left the channel at 15:30.
        var state = Seed with { Berths = [new Berth("A", 120m, 9m, true)] };
        var lengthy = new DayCall(Ship("2027-03-01 08:00", hours: 12), 1);
        var quick = new DayCall(Ship("2027-03-01 08:30", hours: 2), 5);
        var second = new DayCall(Ship("2027-03-01 12:30", hours: 2), 5);
        var plan = dayPlanner.Plan(state, [lengthy, quick, second]);
        Assert.Multiple(() =>
        {
            Assert.That(ArrivalOf(plan, quick), Is.EqualTo(At("2027-03-01 08:30")));
            Assert.That(ArrivalOf(plan, second), Is.EqualTo(At("2027-03-01 12:30")));
            Assert.That(ArrivalOf(plan, lengthy), Is.EqualTo(At("2027-03-01 16:30")));
        });
    }

    [Test]
    public void Ship_without_a_place_is_left_out_and_does_not_stop_the_others()
    {
        var tooDeep = new DayCall(Ship("2027-03-01 10:00", draught: 20m), 5);
        var tooEarly = new DayCall(Ship("2027-03-01 10:00") with { RequestedArrival = DateTimeOffset.MinValue }, 5);
        var tooLate = new DayCall(Ship("2027-03-01 10:00") with { RequestedArrival = DateTimeOffset.MaxValue }, 5);
        var fine = new DayCall(Ship("2027-03-01 10:00"), 1);
        var plan = dayPlanner.Plan(Seed, [tooDeep, tooEarly, tooLate, fine]);
        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { fine.Visit.CallId }));
    }

    [TestCase(1, 5)]
    [TestCase(2, 5)]
    [TestCase(3, 1)]
    public void Busy_harbour_gets_a_valid_and_cheaper_plan_in_time(int seed, int minuteGrid)
    {
        var (state, calls) = BusyHarbour.Create(seed, minuteGrid);
        var before = Process.GetCurrentProcess().TotalProcessorTime;
        var plan = dayPlanner.Plan(state, calls);
        var used = Process.GetCurrentProcess().TotalProcessorTime - before;
        Assert.Multiple(() =>
        {
            Assert.That(used, Is.LessThan(ProcessorLimit));
            AssertKeepsTheRules(state, calls, plan);
            Assert.That(DayPlanCost.Of(calls, plan), Is.LessThan(0.9 * DayPlanCost.Of(calls, OneByOne(state, calls))));
        });
    }

    [Test]
    public void Same_harbour_gets_the_same_plan()
    {
        var (state, calls) = BusyHarbour.Create(seed: 4, minuteGrid: 5);
        DayCall[] few = [.. calls.Take(10)];
        Assert.That(new DayPlanner().Plan(state, few), Is.EqualTo(dayPlanner.Plan(state, few)));
    }

    [Test]
    public void Cost_is_priority_times_waiting_or_the_price_of_leaving_out()
    {
        var waits = new DayCall(Ship("2027-03-01 10:00"), 3);
        var leftOut = new DayCall(Ship("2027-03-01 10:00"), 2);
        var plan = new[] { new PlannedStay(waits.Visit.CallId, "A", At("2027-03-01 11:40"), waits.Visit.Stay) };
        Assert.That(DayPlanCost.Of([waits, leftOut], plan), Is.EqualTo((3 * 100) + (2 * 4320)));
    }

    private void AssertKeepsTheRules(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        var full = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var delay = stay.Arrival - visit.RequestedArrival;
            Assert.That(visitPlanner.Check(full, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
        }
    }

    private List<PlannedStay> OneByOne(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var plan = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            if (visitPlanner.Suggest(state with { PlannedStays = [.. state.PlannedStays, .. plan] }, visit) is { } slot)
            {
                plan.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return plan;
    }

    private static DateTimeOffset ArrivalOf(IReadOnlyList<PlannedStay> plan, DayCall call) =>
        plan.Single(stay => stay.CallId == call.Visit.CallId).Arrival;
}
