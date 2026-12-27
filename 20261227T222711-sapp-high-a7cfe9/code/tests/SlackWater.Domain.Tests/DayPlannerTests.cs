using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private const int LeftOutMinutes = 4320;

    private readonly VisitPlanner _visits = new();
    private readonly DayPlanner _planner = new();

    [Test]
    public void Adds_only_stays_that_keep_every_rule_and_the_steps()
    {
        var (state, calls) = BusyHarbour();

        var plan = _planner.Plan(state, calls);

        var after = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan, Is.Not.Empty);
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var delay = stay.Arrival - visit.RequestedArrival;
            Assert.That(_visits.Check(after, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
        }
    }

    [Test]
    public void Waits_less_than_placing_one_by_one()
    {
        var (state, calls) = BusyHarbour();

        var plan = _planner.Plan(state, calls);

        Assert.That(Cost(calls, plan), Is.LessThan(Cost(calls, OneByOne(state, calls))));
    }

    [Test]
    public void Gives_the_same_plan_for_the_same_input()
    {
        var (state, calls) = BusyHarbour();

        Assert.That(_planner.Plan(state, calls), Is.EqualTo(_planner.Plan(state, calls)));
    }

    [Test]
    public void Leaves_out_a_call_that_fits_nowhere()
    {
        var fits = new DayCall(Seed.Visit("03-01 08:00", 9), 1);
        var tooLong = new DayCall(Seed.Visit("03-01 08:00", 9, length: 500), 5);

        var plan = _planner.Plan(Seed.State, [fits, tooLong]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { fits.Visit.CallId }));
    }

    [Test]
    public void Lets_the_higher_priority_go_first()
    {
        var low = new DayCall(Seed.Visit("03-01 06:00", 2, draught: 3), 1);
        var high = new DayCall(Seed.Visit("03-01 06:00", 2, draught: 3), 5);

        var plan = _planner.Plan(Seed.State, [low, high]);

        Assert.That(plan.Single(stay => stay.CallId == high.Visit.CallId).Arrival, Is.EqualTo(Seed.At("03-01 06:00")));
        Assert.That(plan.Single(stay => stay.CallId == low.Visit.CallId).Arrival, Is.EqualTo(Seed.At("03-01 07:00")));
    }

    private static (HarbourState State, IReadOnlyList<DayCall> Calls) BusyHarbour()
    {
        var closure = new Closure(Seed.At("03-01 14:00"), Seed.At("03-01 16:00"), "Dredging");
        var stayingPut = new PlannedStay(Guid.NewGuid(), "C", Seed.At("03-01 07:00"), TimeSpan.FromHours(8));
        var later = Seed.Rules with { ValidFrom = Seed.At("03-02 00:00"), Transit = TimeSpan.FromMinutes(45) };
        var state = Seed.State with { Closures = [closure], PlannedStays = [stayingPut], Rules = [Seed.Rules, later] };
        DayCall[] calls =
        [
            .. Enumerable.Range(0, 20).Select(i => new DayCall(
                Seed.Visit("03-01 03:00", 2 + (i % 7), length: 60 + (i % 5 * 12), draught: 3 + (i % 6 * 0.6m), power: i % 4 == 0)
                    with { RequestedArrival = Seed.At("03-01 03:00").AddMinutes(i * 95) },
                1 + (i % 5))),
        ];
        return (state, calls);
    }

    private static long Cost(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan) => calls.Sum(call =>
    {
        var stay = plan.SingleOrDefault(planned => planned.CallId == call.Visit.CallId);
        var minutes = stay is null ? LeftOutMinutes : (long)(stay.Arrival - call.Visit.RequestedArrival).TotalMinutes;
        return call.Priority * minutes;
    });

    private List<PlannedStay> OneByOne(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        List<PlannedStay> added = [];
        foreach (var call in calls.OrderBy(call => call.Visit.RequestedArrival))
        {
            var slot = _visits.Suggest(state with { PlannedStays = [.. state.PlannedStays, .. added] }, call.Visit);
            if (slot is not null)
            {
                added.Add(new PlannedStay(call.Visit.CallId, slot.BerthCode, slot.Arrival, call.Visit.Stay));
            }
        }

        return added;
    }
}
