using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private const int StepMinutes = 5;
    private const int LongestDelay = 48 * 60;

    private readonly DayPlanner _planner = new();

    [Test]
    public void No_calls_give_no_stays() => Assert.That(_planner.Plan(State, []), Is.Empty);

    [Test]
    public void A_single_call_gets_its_suggested_slot()
    {
        var visit = Visit("2027-03-01 10:00", 3);

        Assert.That(
            _planner.Plan(State, [new(visit, 1)]),
            Is.EqualTo(new[] { new PlannedStay(visit.CallId, "B", At("2027-03-01 16:45"), visit.Stay) }));
    }

    [Test]
    public void A_call_that_never_fits_is_left_out_and_the_others_are_planned()
    {
        DayCall[] calls = [new(Visit("2027-03-01 10:00", 5), 5), new(Visit("2027-03-01 10:00", 3), 1)];

        var stays = _planner.Plan(State, calls);

        Assert.That(stays.Select(stay => stay.CallId), Is.EqualTo(new[] { calls[1].Visit.CallId }));
        Assert.That(DayPlanCost.Of(calls, stays), Is.EqualTo((5 * 4320) + 405));
    }

    [Test]
    public void The_more_important_ship_goes_first()
    {
        // One by one the first call would take the channel and the second would wait for an hour.
        DayCall[] calls = [new(Visit("2027-03-01 06:00", 12, 2, 50), 1), new(Visit("2027-03-01 06:05", 12, 2, 50), 5)];

        var stays = _planner.Plan(State, calls).ToDictionary(stay => stay.CallId, stay => stay.Arrival);

        Assert.That(stays[calls[1].Visit.CallId], Is.EqualTo(At("2027-03-01 06:05")));
        Assert.That(stays[calls[0].Visit.CallId], Is.EqualTo(At("2027-03-01 07:05")));
    }

    [TestCase(1, false)]
    [TestCase(2, true)]
    [TestCase(3, true)]
    public void A_busy_harbour_gets_a_valid_plan_that_beats_planning_one_by_one(int seed, bool offGrid)
    {
        var (state, calls) = BusyHarbour(seed, offGrid);

        var stays = _planner.Plan(state, calls);

        AssertValid(state, calls, stays);
        Assert.That(DayPlanCost.Of(calls, stays), Is.LessThan(DayPlanCost.Of(calls, PlanOneByOne(state, calls))));
    }

    [Test]
    public void The_same_input_gives_the_same_plan()
    {
        var (state, calls) = BusyHarbour(4, offGrid: false);

        Assert.That(_planner.Plan(state, calls), Is.EqualTo(new DayPlanner().Plan(state, calls)));
    }

    [Test]
    public void Calls_that_are_centuries_apart_are_planned_together()
    {
        DayCall[] calls =
        [
            new(Visit("0002-01-01 00:00", 336), 1),
            new(Visit("2027-03-01 10:00", 3), 1),
            new(Visit("9998-12-31 00:00", 336), 1),
        ];

        Assert.That(_planner.Plan(State, calls).Select(stay => stay.CallId), Is.EqualTo(new[] { calls[1].Visit.CallId }));
    }

    private static void AssertValid(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var planner = new VisitPlanner();
        var harbour = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
        var visits = calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);
        Assert.That(stays.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in stays)
        {
            var visit = visits[stay.CallId];
            var delay = (stay.Arrival - visit.RequestedArrival).TotalMinutes;
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(delay, Is.InRange(0, LongestDelay));
            Assert.That(delay % StepMinutes, Is.Zero);
            Assert.That(planner.Check(harbour, visit, stay.BerthCode, stay.Arrival), Is.Empty);
        }
    }

    private static List<PlannedStay> PlanOneByOne(HarbourState state, IEnumerable<DayCall> calls)
    {
        var planner = new VisitPlanner();
        var stays = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            var harbour = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
            if (planner.Suggest(harbour, visit) is { } slot)
            {
                stays.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return stays;
    }

    /// <summary>A harbour with two versions of the rules, a closure, a fixed stay and more ships than it can serve at once.</summary>
    private static (HarbourState State, IReadOnlyList<DayCall> Calls) BusyHarbour(int seed, bool offGrid)
    {
        var random = new Random(seed);
        var start = At("2027-03-01 00:00");
        var slower = Rules with
        {
            ValidFrom = At("2027-03-02 09:00"),
            Transit = TimeSpan.FromMinutes(70),
            Turnaround = TimeSpan.FromMinutes(45),
        };
        var state = State with
        {
            Tides = [.. Enumerable.Range(0, 24).Select(index => new TidePoint(start.AddHours((6.2 * index) - 12), index % 2 == 0 ? 0.7m : 4.2m))],
            Rules = [Rules, slower],
            Closures = [new(At("2027-03-01 15:00"), At("2027-03-01 17:00"), "Dredging")],
            PlannedStays = [Stay("A", "2027-03-01 08:00", 6)],
        };
        var calls = Enumerable.Range(0, 22).Select(_ => new DayCall(
            new Visit(
                Guid.NewGuid(),
                random.Next(40, 110),
                random.Next(30, 70) / 10m,
                random.Next(4) == 0,
                start.AddMinutes(random.Next(0, 48 * 60) / StepMinutes * StepMinutes).AddSeconds(offGrid ? random.Next(300) : 0),
                TimeSpan.FromMinutes(random.Next(120, 720))),
            random.Next(1, 6)));
        return (state, [.. calls]);
    }
}
