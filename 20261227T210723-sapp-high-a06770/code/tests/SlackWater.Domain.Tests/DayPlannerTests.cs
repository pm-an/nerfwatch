using NUnit.Framework;
using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private readonly DayPlanner _planner = new();

    [Test]
    public void The_more_urgent_ship_gets_the_water_first()
    {
        // One berth, and both ships ask for the same moment.
        var state = State() with { Berths = [Berths[2]] };
        var minor = new DayCall(Visit("2027-03-01 06:00", 3, draught: 3), 1);
        var urgent = new DayCall(Visit("2027-03-01 06:00", 3, draught: 3), 5);

        var plan = _planner.Plan(state, [minor, urgent]);

        Assert.That(plan[0], Is.EqualTo(new PlannedStay(urgent.Visit.CallId, "C", At("2027-03-01 06:00"), urgent.Visit.Stay)));
        Assert.That(plan[1].Arrival, Is.GreaterThan(plan[0].Arrival));
    }

    [Test]
    public void A_ship_that_fits_nowhere_is_left_out()
    {
        var huge = new DayCall(Visit("2027-03-01 06:00", 3, length: 500), 5);

        Assert.That(_planner.Plan(State(), [huge]), Is.Empty);
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void A_busy_harbour_gets_a_valid_plan_that_beats_one_by_one(int seed)
    {
        var (state, calls) = Busy(seed);

        var plan = _planner.Plan(state, calls);

        AssertValid(state, calls, plan);
        Assert.That(DayPlanCost.Of(calls, plan), Is.LessThan(DayPlanCost.Of(calls, OneByOne(state, calls))));
    }

    [Test]
    public void The_same_input_gives_the_same_plan()
    {
        var (state, calls) = Busy(4);

        Assert.That(_planner.Plan(state, calls), Is.EqualTo(_planner.Plan(state, calls)));
    }

    [Test]
    public void Calls_at_the_ends_of_the_calendar_do_not_disturb_the_others()
    {
        var normal = new DayCall(Visit("2027-03-01 16:45", 3), 1);
        var first = new DayCall(normal.Visit with { CallId = Guid.NewGuid(), RequestedArrival = DateTimeOffset.MinValue }, 1);
        var last = new DayCall(normal.Visit with { CallId = Guid.NewGuid(), RequestedArrival = DateTimeOffset.MaxValue }, 1);

        Assert.That(_planner.Plan(State(), [first, normal, last]).Select(stay => stay.CallId), Is.EqualTo(new[] { normal.Visit.CallId }));
    }

    [Test]
    public void Cost_is_priority_times_waiting_or_a_long_wait_when_left_out()
    {
        var planned = new DayCall(Visit("2027-03-01 10:00", 3), 3);
        var left = new DayCall(Visit("2027-03-01 10:00", 3), 2);
        var stay = new PlannedStay(planned.Visit.CallId, "B", At("2027-03-01 10:25"), planned.Visit.Stay);

        Assert.That(DayPlanCost.Of([planned, left], [stay]), Is.EqualTo((3 * 25) + (2 * 4320)));
    }

    private static void AssertValid(HarbourState state, List<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var checker = new VisitPlanner();
        var complete = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var wait = stay.Arrival - visit.RequestedArrival;
            Assert.Multiple(() =>
            {
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(wait, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(wait.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
                Assert.That(checker.Check(complete, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            });
        }
    }

    private static List<PlannedStay> OneByOne(HarbourState state, List<DayCall> calls)
    {
        var suggester = new VisitPlanner();
        var added = new List<PlannedStay>();
        foreach (var call in calls.OrderBy(call => call.Visit.RequestedArrival))
        {
            var taken = state with { PlannedStays = [.. state.PlannedStays, .. added] };
            if (suggester.Suggest(taken, call.Visit) is { } slot)
            {
                added.Add(new(call.Visit.CallId, slot.BerthCode, slot.Arrival, call.Visit.Stay));
            }
        }

        return added;
    }

    /// <summary>
    /// Twenty-four calls in two days, a fixed stay, a closure, and rules that change on the way, with
    /// requested times that do not share a five-minute grid.
    /// </summary>
    private static (HarbourState State, List<DayCall> Calls) Busy(int seed)
    {
        var random = new Random(seed);
        var later = Rules with
        {
            ValidFrom = At("2027-03-02 00:00"),
            Transit = TimeSpan.FromMinutes(45),
            Turnaround = TimeSpan.FromMinutes(60),
        };
        var state = State(Stay("C", "2027-03-01 06:00", 6)) with
        {
            Rules = [Rules, later],
            Closures = [new(At("2027-03-01 18:00"), At("2027-03-01 20:00"), "dredging")],
        };
        var calls = Enumerable.Range(0, 24).Select(_ => new DayCall(
            new Visit(
                Guid.NewGuid(),
                random.Next(50, 110),
                random.Next(30, 60) / 10m,
                random.Next(4) == 0,
                At("2027-03-01 01:30").AddMinutes(random.Next(2000)),
                TimeSpan.FromMinutes(random.Next(120, 600))),
            random.Next(1, 6))).ToList();
        return (state, calls);
    }
}
