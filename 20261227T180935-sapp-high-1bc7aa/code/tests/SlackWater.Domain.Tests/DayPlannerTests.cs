using SlackWater.Domain;
using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private readonly DayPlanner _planner = new();
    private readonly VisitPlanner _visits = new();

    [TestCase(1)]
    [TestCase(2)]
    public void Busy_harbour_gets_a_valid_plan_that_beats_one_by_one_planning(int seed)
    {
        var (state, calls) = RandomHarbour(seed, 18);

        var plan = _planner.Plan(state, calls);

        AssertValid(state, calls, plan);
        Assert.That(DayPlanCost.Of(calls, plan), Is.LessThan(DayPlanCost.Of(calls, OneByOne(state, calls))));
    }

    [Test]
    public void Same_input_gives_the_same_plan()
    {
        var (state, calls) = RandomHarbour(3, 8);
        Assert.That(new DayPlanner().Plan(state, calls), Is.EqualTo(_planner.Plan(state, calls)));
    }

    [Test]
    public void Urgent_ship_goes_first()
    {
        var patient = new DayCall(Ship("2027-03-01 08:00", 2), 1);
        var urgent = new DayCall(Ship("2027-03-01 08:00", 2), 5);

        var plan = _planner.Plan(State, [patient, urgent]);

        AssertValid(State, [patient, urgent], plan);
        Assert.That(ArrivalOf(plan, urgent), Is.EqualTo(At("2027-03-01 08:00")));
        Assert.That(ArrivalOf(plan, patient), Is.EqualTo(At("2027-03-01 09:00")));
    }

    [Test]
    public void Ship_lets_others_pass_when_that_is_cheaper_for_the_harbour()
    {
        // Berth A is the only one, so the long stay must wait for the short one although it was asked for first.
        var state = State with { Berths = [State.Berths[0]] };
        var longStay = new DayCall(Ship("2027-03-01 08:00", 12), 1);
        var shortStay = new DayCall(Ship("2027-03-01 08:05", 1), 1);

        var plan = _planner.Plan(state, [longStay, shortStay]);

        AssertValid(state, [longStay, shortStay], plan);
        Assert.That(ArrivalOf(plan, shortStay), Is.EqualTo(At("2027-03-01 08:05")));
        Assert.That(ArrivalOf(plan, longStay), Is.EqualTo(At("2027-03-01 11:05")));
    }

    [Test]
    public void Ship_that_fits_nowhere_is_left_out()
    {
        var tooLong = new DayCall(Ship("2027-03-01 08:00", 2, length: 300m), 3);
        var fitting = new DayCall(Ship("2027-03-01 08:00", 2), 3);

        var plan = _planner.Plan(State, [tooLong, fitting]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { fitting.Visit.CallId }));
        Assert.That(DayPlanCost.Of([tooLong, fitting], plan), Is.EqualTo(3 * 4320));
    }

    [Test]
    public void No_calls_need_no_plan() => Assert.That(_planner.Plan(State, []), Is.Empty);

    [Test]
    public void Arrival_keeps_the_odd_minutes_of_the_request()
    {
        var state = State with { PlannedStays = [Stay("A", "2027-03-01 08:00", 4)] };
        var call = new DayCall(Ship("2027-03-01 08:03", 1), 1);
        Assert.That(ArrivalOf(_planner.Plan(state, [call]), call), Is.EqualTo(At("2027-03-01 09:03")));
    }

    [Test]
    public void Stricter_turnaround_of_either_neighbour_counts()
    {
        var later = Rules with { ValidFrom = At("2027-03-01 09:30"), Turnaround = TimeSpan.FromMinutes(120) };
        var state = State with { Berths = [State.Berths[0]], Rules = [Rules, later] };
        DayCall[] calls = [new(Ship("2027-03-01 08:00", 1), 5), new(Ship("2027-03-01 08:00", 1), 1)];

        var plan = _planner.Plan(state, calls);

        AssertValid(state, calls, plan);
        Assert.That(ArrivalOf(plan, calls[1]), Is.EqualTo(At("2027-03-01 11:00")));
    }

    private static DateTimeOffset ArrivalOf(IReadOnlyList<PlannedStay> plan, DayCall call) =>
        plan.Single(stay => stay.CallId == call.Visit.CallId).Arrival;

    private static (HarbourState State, IReadOnlyList<DayCall> Calls) RandomHarbour(int seed, int callCount)
    {
        var random = new Random(seed);
        var later = Rules with { ValidFrom = At("2027-03-02 00:00"), Transit = TimeSpan.FromMinutes(45), Turnaround = TimeSpan.FromMinutes(60) };
        var state = State with
        {
            Rules = [Rules, later],
            Closures = [new Closure(At("2027-03-01 17:00"), At("2027-03-01 19:00"), "Regatta")],
            PlannedStays = [Stay("A", "2027-03-01 08:00", 6), Stay("C", "2027-03-02 09:00", 8)],
        };
        DayCall[] calls = [.. Enumerable.Range(0, callCount).Select(_ => new DayCall(
            new Visit(
                Guid.NewGuid(),
                50 + random.Next(100),
                3 + (random.Next(40) / 10m),
                random.Next(4) == 0,
                At("2027-03-01 02:00").AddMinutes(random.Next(48 * 60)),
                TimeSpan.FromMinutes(120 + (15 * random.Next(20)))),
            1 + random.Next(5)))];
        return (state, calls);
    }

    private List<PlannedStay> OneByOne(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var added = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            if (_visits.Suggest(state with { PlannedStays = [.. state.PlannedStays, .. added] }, visit) is { } slot)
            {
                added.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return added;
    }

    private void AssertValid(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var planned = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var delay = stay.Arrival - visit.RequestedArrival;
            Assert.Multiple(() =>
            {
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
                Assert.That(_visits.Check(planned, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            });
        }
    }
}
