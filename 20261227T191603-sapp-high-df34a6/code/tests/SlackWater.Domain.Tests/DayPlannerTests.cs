using System.Diagnostics;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private readonly DayPlanner planner = new();

    [Test]
    public void One_call_gets_its_suggested_slot()
    {
        var visit = Seed.Ship();

        Assert.That(
            planner.Plan(Seed.Harbour, [new DayCall(visit, 1)]),
            Is.EqualTo([new PlannedStay(visit.CallId, "B", Seed.At("2027-03-01 16:45"), visit.Stay)]));
    }

    [Test]
    public void Nothing_is_planned_without_calls_or_for_a_call_that_fits_nowhere()
    {
        Assert.That(planner.Plan(Seed.Harbour, []), Is.Empty);
        Assert.That(planner.Plan(Seed.Harbour, [new DayCall(Seed.Ship(hours: 5), 5)]), Is.Empty);
        Assert.That(
            planner.Plan(Seed.Harbour, [new DayCall(Seed.Ship() with { RequestedArrival = DateTimeOffset.MaxValue }, 5)]), Is.Empty);
    }

    [Test]
    public void The_more_important_ship_goes_first_even_when_it_asked_later()
    {
        var early = new DayCall(Seed.Ship("2027-03-01 09:55"), 1);
        var important = new DayCall(Seed.Ship("2027-03-01 10:00"), 5);

        var plan = planner.Plan(Seed.Harbour, [early, important]);

        Assert.That(ArrivalOf(plan, important), Is.EqualTo(Seed.At("2027-03-01 16:45")));
        Assert.That(ArrivalOf(plan, early), Is.EqualTo(Seed.At("2027-03-01 17:45")));
    }

    [Test]
    public void The_cost_counts_waiting_minutes_and_calls_left_out_by_priority()
    {
        var planned = new DayCall(Seed.Ship("2027-03-01 10:00"), 3);
        var leftOut = new DayCall(Seed.Ship(), 2);
        var stay = new PlannedStay(planned.Visit.CallId, "B", Seed.At("2027-03-01 10:35"), planned.Visit.Stay);

        Assert.That(DayPlanCost.Of([planned, leftOut], [stay]), Is.EqualTo((3 * 35) + (2 * 4320)));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void Three_calls_get_the_cheapest_plan_there_is(int seed)
    {
        var harbour = new RandomHarbour(seed, 3);

        var plan = planner.Plan(harbour.State, harbour.Calls);

        Assert.That(DayPlanCost.Of(harbour.Calls, plan), Is.EqualTo(CheapestInAnyOrder(harbour.State, [.. harbour.Calls])));
    }

    [TestCase(11, 18)]
    [TestCase(12, 30)]
    [TestCase(13, 40)]
    public void A_busy_harbour_gets_a_valid_cheap_plan_in_time(int seed, int calls)
    {
        var harbour = new RandomHarbour(seed, calls);
        var before = Process.GetCurrentProcess().TotalProcessorTime;

        var plan = planner.Plan(harbour.State, harbour.Calls);

        var used = Process.GetCurrentProcess().TotalProcessorTime - before;
        Assert.Multiple(() =>
        {
            AssertValid(harbour, plan);
            Assert.That(DayPlanCost.Of(harbour.Calls, plan), Is.LessThan(0.8 * CostOfPlacingInOrder(harbour)));
            Assert.That(used, Is.LessThan(TimeSpan.FromSeconds(10)));
        });
    }

    [Test]
    public void The_same_harbour_gets_the_same_plan()
    {
        var harbour = new RandomHarbour(21, 8);

        Assert.That(
            planner.Plan(harbour.State, harbour.Calls), Is.EqualTo(new DayPlanner().Plan(harbour.State, harbour.Calls)));
    }

    private static DateTimeOffset ArrivalOf(IReadOnlyList<PlannedStay> plan, DayCall call) =>
        plan.Single(stay => stay.CallId == call.Visit.CallId).Arrival;

    private static void AssertValid(RandomHarbour harbour, IReadOnlyList<PlannedStay> plan)
    {
        var rules = new VisitPlanner();
        var state = harbour.State.With(plan);
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = harbour.Calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var wait = stay.Arrival - visit.RequestedArrival;
            Assert.That(rules.Check(state, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(wait, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(wait.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
        }
    }

    private static int CostOfPlacingInOrder(RandomHarbour harbour)
    {
        var state = harbour.State;
        foreach (var call in harbour.Calls.OrderBy(call => call.Visit.RequestedArrival))
        {
            state = PlaceAtSuggestion(state, call.Visit);
        }

        return DayPlanCost.Of(harbour.Calls, [.. state.PlannedStays.Skip(harbour.State.PlannedStays.Count)]);
    }

    /// <summary>With so few calls, one that goes first never gains by waiting for a later one.</summary>
    private static int CheapestInAnyOrder(HarbourState state, IReadOnlyList<DayCall> open) =>
        open.Count == 0
            ? 0
            : open.Min(call =>
            {
                var next = PlaceAtSuggestion(state, call.Visit);
                var placed = next.PlannedStays.Skip(state.PlannedStays.Count).ToList();
                return DayPlanCost.Of([call], placed) + CheapestInAnyOrder(next, [.. open.Where(other => other != call)]);
            });

    private static HarbourState PlaceAtSuggestion(HarbourState state, Visit visit) =>
        new VisitPlanner().Suggest(state, visit) is { } slot
            ? state.With(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay))
            : state;
}
