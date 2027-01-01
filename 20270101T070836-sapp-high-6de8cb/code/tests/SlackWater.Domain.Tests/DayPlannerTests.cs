using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private readonly DayPlanner dayPlanner = new();
    private readonly VisitPlanner planner = new();

    [Test]
    public void A_busy_day_gets_a_valid_plan_that_is_cheaper_than_one_by_one()
    {
        var calls = Calls(30);
        var closure = new Closure(Seed.At("2027-03-01 17:00"), Seed.At("2027-03-01 18:00"), "Dredging");
        var later = Seed.Rules with { ValidFrom = Seed.At("2027-03-02 12:00"), Turnaround = TimeSpan.FromMinutes(90) };
        var fixedStay = new PlannedStay(Guid.NewGuid(), "C", Seed.At("2027-03-01 07:00"), TimeSpan.FromHours(6));
        var state = Seed.State(fixedStay) with { Closures = [closure], Rules = [Seed.Rules, later] };

        var plan = dayPlanner.Plan(state, calls);

        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        AssertAllowed(state, calls, plan);
        Assert.That(DayPlanCost.Of(calls, plan), Is.LessThan(DayPlanCost.Of(calls, OneByOne(state, calls))));
    }

    [Test]
    public void The_same_input_gives_the_same_plan()
    {
        var calls = Calls(20);

        Assert.That(dayPlanner.Plan(Seed.State(), calls), Is.EqualTo(dayPlanner.Plan(Seed.State(), calls)));
    }

    [Test]
    public void The_more_urgent_ship_gets_the_only_tide()
    {
        var routine = new DayCall(Seed.Visit("2027-03-01 16:45", 3), 1);
        var urgent = new DayCall(Seed.Visit("2027-03-01 16:45", 3), 5);
        var state = Seed.State() with { Berths = [Seed.Berths[1]] };

        var plan = dayPlanner.Plan(state, [routine, urgent]);

        Assert.That(
            plan.Single(stay => stay.CallId == urgent.Visit.CallId).Arrival, Is.EqualTo(Seed.At("2027-03-01 16:45")));
    }

    [Test]
    public void A_call_that_cannot_be_placed_is_left_out()
    {
        var tooDeep = new DayCall(Seed.Visit("2027-03-01 10:00", 3, draught: 20m), 5);
        var fine = new DayCall(Seed.Visit("2027-03-01 16:45", 3), 1);

        var plan = dayPlanner.Plan(Seed.State(), [tooDeep, fine]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { fine.Visit.CallId }));
    }

    [Test]
    public void Nothing_to_plan_gives_an_empty_plan() => Assert.That(dayPlanner.Plan(Seed.State(), []), Is.Empty);

    [Test]
    public void Cost_counts_waiting_minutes_and_left_out_calls_by_priority()
    {
        var waiting = new DayCall(Seed.Visit("2027-03-01 10:00", 3), 2);
        var leftOut = new DayCall(Seed.Visit("2027-03-01 10:00", 3), 3);
        var stay = new PlannedStay(waiting.Visit.CallId, "B", Seed.At("2027-03-01 11:00"), waiting.Visit.Stay);

        Assert.That(DayPlanCost.Of([waiting, leftOut], [stay]), Is.EqualTo((2 * 60) + (3 * 4320)));
    }

    private static DayCall[] Calls(int count) =>
    [
        .. Enumerable.Range(0, count).Select(index => new DayCall(
            new Visit(
                new Guid(index + 1, 0, 0, new byte[8]),
                60m + (index * 7 % 50),
                3.0m + (index % 7 * 0.5m),
                index % 6 == 0,
                Seed.At("2027-03-01 02:00").AddMinutes(index * 95 % 2700),
                TimeSpan.FromHours(2 + (index * 3 % 9))),
            1 + (index % 5))),
    ];

    private PlannedStay[] OneByOne(HarbourState state, DayCall[] calls)
    {
        var planned = state.PlannedStays.ToList();
        foreach (var call in calls.OrderBy(call => call.Visit.RequestedArrival))
        {
            if (planner.Suggest(state with { PlannedStays = planned }, call.Visit) is { } slot)
            {
                planned.Add(new PlannedStay(call.Visit.CallId, slot.BerthCode, slot.Arrival, call.Visit.Stay));
            }
        }

        return [.. planned.Skip(state.PlannedStays.Count)];
    }

    private void AssertAllowed(HarbourState state, DayCall[] calls, IReadOnlyList<PlannedStay> plan)
    {
        var all = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var delay = stay.Arrival - visit.RequestedArrival;

            Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(planner.Check(all, visit, stay.BerthCode, stay.Arrival), Is.Empty);
        }
    }
}
