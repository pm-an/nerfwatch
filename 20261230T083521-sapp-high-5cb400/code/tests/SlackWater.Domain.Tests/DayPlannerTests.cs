using NUnit.Framework;
using static SlackWater.Domain.Tests.TestHarbour;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private readonly DayPlanner _planner = new();
    private readonly VisitPlanner _visits = new();

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void Every_proposed_stay_keeps_every_rule_and_the_steps(int seed)
    {
        var (state, calls) = BusyHarbour(seed);

        var stays = _planner.Plan(state, calls);

        var whole = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
        Assert.That(stays, Is.Not.Empty);
        Assert.That(stays.Select(stay => stay.CallId), Is.Unique);
        Assert.Multiple(() =>
        {
            foreach (var stay in stays)
            {
                var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
                var waited = stay.Arrival - visit.RequestedArrival;
                Assert.That(waited, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(waited.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(_visits.Check(whole, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            }
        });
    }

    [Test]
    public void The_plan_is_cheaper_than_taking_ships_in_order_of_arrival()
    {
        var (state, calls) = BusyHarbour(1);

        var cost = DayPlanCost.Of(calls, _planner.Plan(state, calls));

        Assert.That(cost, Is.LessThan(DayPlanCost.Of(calls, OneByOne(state, calls)) * 0.9));
    }

    [Test]
    public void The_same_input_gives_the_same_plan()
    {
        var (state, calls) = BusyHarbour(2);

        Assert.That(_planner.Plan(state, calls), Is.EqualTo(_planner.Plan(state, calls)));
    }

    [Test]
    public void The_more_important_ship_gets_the_berth_first()
    {
        var onlyC = State() with { Berths = [Berths[2]] };
        DayCall[] calls = [new(Ship("2027-03-01 06:00", 3), 1), new(Ship("2027-03-01 06:00", 3), 5)];

        var stays = _planner.Plan(onlyC, calls);

        Assert.That(stays, Has.Count.EqualTo(2));
        Assert.That(stays[0].CallId, Is.EqualTo(calls[1].Visit.CallId));
        Assert.That(stays[0].Arrival, Is.EqualTo(At("2027-03-01 06:00")));
    }

    [Test]
    public void A_ship_that_fits_nowhere_is_left_out()
    {
        DayCall[] calls = [new(Ship("2027-03-01 06:00", 3, length: 500), 5), new(Ship("2027-03-01 06:00", 3), 1)];

        var stays = _planner.Plan(State(), calls);

        Assert.That(stays.Select(stay => stay.CallId), Is.EqualTo((Guid[])[calls[1].Visit.CallId]));
    }

    [Test]
    public void No_calls_need_no_stays() => Assert.That(_planner.Plan(State(), []), Is.Empty);

    [Test]
    public void Cost_counts_priority_times_waiting_or_being_left_out()
    {
        DayCall[] calls = [new(Ship("2027-03-01 06:00", 3), 2), new(Ship("2027-03-01 06:00", 3), 3)];
        var stay = new PlannedStay(calls[0].Visit.CallId, "C", At("2027-03-01 06:45"), calls[0].Visit.Stay);

        Assert.That(DayPlanCost.Of(calls, [stay]), Is.EqualTo((2 * 45) + (3 * 4320)));
    }

    /// <summary>Many ships for three berths, one of them taken, with a closure and a change of rules.</summary>
    private static (HarbourState State, IReadOnlyList<DayCall> Calls) BusyHarbour(int seed)
    {
        var random = new Random(seed);
        var later = Rules with { ValidFrom = At("2027-03-02 00:00"), Transit = TimeSpan.FromMinutes(40) };
        var fixedStay = new PlannedStay(Guid.NewGuid(), "C", At("2027-03-01 17:00"), TimeSpan.FromHours(4));
        var closure = new Closure(At("2027-03-02 06:00"), At("2027-03-02 08:00"), "Survey");
        var state = State([fixedStay], [closure]) with { Rules = [Rules, later] };
        var calls = Enumerable.Range(0, 24).Select(_ => new DayCall(
            new Visit(
                Guid.NewGuid(),
                random.Next(50, 110),
                random.Next(25, 55) / 10m,
                random.Next(4) == 0,
                At("2027-03-01 03:00").AddMinutes(random.Next(0, 1500)),
                TimeSpan.FromMinutes(random.Next(24, 96) * 5)),
            random.Next(1, 6))).ToList();
        return (state, calls);
    }

    private List<PlannedStay> OneByOne(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var stays = state.PlannedStays.ToList();
        foreach (var call in calls.OrderBy(call => call.Visit.RequestedArrival))
        {
            if (_visits.Suggest(state with { PlannedStays = stays }, call.Visit) is { } slot)
            {
                stays.Add(new PlannedStay(call.Visit.CallId, slot.BerthCode, slot.Arrival, call.Visit.Stay));
            }
        }

        return [.. stays.Except(state.PlannedStays)];
    }
}
