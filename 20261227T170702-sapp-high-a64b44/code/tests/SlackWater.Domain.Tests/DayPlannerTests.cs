using System.Diagnostics;
using static SlackWater.Domain.Tests.Harbours;

namespace SlackWater.Domain.Tests;

[Parallelizable(ParallelScope.All)]
public sealed class DayPlannerTests
{
    private readonly DayPlanner _planner = new();
    private readonly VisitPlanner _visits = new();

    [TestCase(1, 8, 5)]
    [TestCase(2, 12, 1)]
    [TestCase(3, 12, 7)]
    [TestCase(4, 24, 5)]
    public void Plan_keeps_every_rule_and_costs_less_than_one_by_one(int seed, int calls, int minuteGrid)
    {
        var harbour = new GeneratedHarbour(seed, calls, minuteGrid);

        var stays = _planner.Plan(harbour.State, harbour.Calls);

        AssertIsValid(harbour.State, harbour.Calls, stays);
        Assert.That(
            DayPlanCost.Of(harbour.Calls, stays), Is.LessThan(DayPlanCost.Of(harbour.Calls, harbour.PlaceOneByOne(harbour.Calls))));
    }

    [Test]
    public void Same_input_gives_the_same_plan()
    {
        var harbour = new GeneratedHarbour(5, 10, 5);

        Assert.That(new DayPlanner().Plan(harbour.State, harbour.Calls), Is.EqualTo(_planner.Plan(harbour.State, harbour.Calls)));
    }

    [Test, NonParallelizable]
    public void Full_harbour_stays_within_the_time_limit()
    {
        var harbour = new GeneratedHarbour(6, 40, 1);
        var before = Process.GetCurrentProcess().TotalProcessorTime;

        _planner.Plan(harbour.State, harbour.Calls);

        Assert.That(Process.GetCurrentProcess().TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    [Test]
    public void Lone_ship_gets_its_suggested_arrival()
    {
        var visit = Visit("2027-03-01 10:00");

        var stay = _planner.Plan(Seed, [new DayCall(visit, 1)]).Single();

        Assert.That(stay, Is.EqualTo(new PlannedStay(visit.CallId, "B", Utc("2027-03-01 16:45"), visit.Stay)));
    }

    [Test]
    public void Urgent_ship_goes_first_when_two_want_the_channel()
    {
        var calm = new DayCall(Visit("2027-03-01 08:00", 3, 3), 1);
        var urgent = new DayCall(Visit("2027-03-01 08:00", 5, 3), 5);

        var stays = _planner.Plan(Seed, [calm, urgent]).ToDictionary(stay => stay.CallId, stay => stay.Arrival);

        Assert.That(stays[urgent.Visit.CallId], Is.EqualTo(Utc("2027-03-01 08:00")));
        Assert.That(stays[calm.Visit.CallId], Is.EqualTo(Utc("2027-03-01 09:00")));
    }

    [Test]
    public void Call_without_a_place_is_left_out_and_does_not_stop_the_others()
    {
        var tooDeep = new DayCall(Visit("2027-03-01 08:00", draught: 30), 5);
        var afterTheCalendar = new DayCall(Visit("2027-03-01 08:00") with { RequestedArrival = DateTimeOffset.MaxValue }, 5);
        var possible = new DayCall(Visit("2027-03-01 08:00"), 1);

        var stays = _planner.Plan(Seed, [tooDeep, afterTheCalendar, possible]);

        Assert.That(stays.Select(stay => stay.CallId), Is.EqualTo(new[] { possible.Visit.CallId }));
    }

    [Test]
    public void Cost_counts_waiting_and_calls_left_out_by_priority()
    {
        var waits = new DayCall(Visit("2027-03-01 08:00"), 3);
        var leftOut = new DayCall(Visit("2027-03-01 08:00"), 2);
        var stay = new PlannedStay(waits.Visit.CallId, "A", Utc("2027-03-01 09:30"), waits.Visit.Stay);

        Assert.That(DayPlanCost.Of([waits, leftOut], [stay]), Is.EqualTo((3 * 90) + (2 * 4320)));
    }

    [Test]
    public void Nothing_to_plan_gives_an_empty_plan() => Assert.That(_planner.Plan(Seed, []), Is.Empty);

    private void AssertIsValid(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var visits = calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);
        var planned = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
        Assert.That(stays.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in stays)
        {
            var visit = visits[stay.CallId];
            var wait = stay.Arrival - visit.RequestedArrival;
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(wait, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(wait.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            Assert.That(_visits.Check(planned, visit, stay.BerthCode, stay.Arrival), Is.Empty);
        }
    }
}
