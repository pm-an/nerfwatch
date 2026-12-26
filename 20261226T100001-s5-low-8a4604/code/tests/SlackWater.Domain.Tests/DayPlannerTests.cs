using NUnit.Framework;

namespace SlackWater.Domain.Tests;

[Parallelizable(ParallelScope.All)]
public sealed class DayPlannerTests
{
    private const int LeftOutMinutes = 4320;
    private readonly DayPlanner _planner = new();
    private readonly VisitPlanner _visits = new();

    [Test]
    public void Plan_without_calls_adds_nothing() =>
        Assert.That(_planner.Plan(Harbours.Seed, []), Is.Empty);

    [TestCase(10, 3, 16, 45)]
    [TestCase(8, 9, 8, 0)]
    public void A_single_call_arrives_at_its_suggested_time(int requestedHour, int stayHours, int hour, int minute)
    {
        var call = Harbours.Call(1, Harbours.At(1, requestedHour), stayHours, draught: 6.4m);

        var plan = _planner.Plan(Harbours.Seed, [call]);

        AssertValid(Harbours.Seed, [call], plan);
        Assert.That(ArrivalOf(plan, call), Is.EqualTo(Harbours.At(1, hour, minute)));
    }

    [Test]
    public void A_call_that_never_fits_is_left_out_and_the_others_are_planned()
    {
        var impossible = Harbours.Call(1, Harbours.At(1, 10), 5, draught: 6.4m);
        var possible = Harbours.Call(2, Harbours.At(1, 10), 3);

        var plan = _planner.Plan(Harbours.Seed, [impossible, possible]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { possible.Visit.CallId }));
    }

    [Test]
    public void The_urgent_ship_goes_first_even_when_it_asked_later()
    {
        var patient = Harbours.Call(1, Harbours.At(1, 8), 10);
        var urgent = Harbours.Call(2, Harbours.At(1, 9), 2, priority: 5);

        var plan = _planner.Plan(Harbours.SteadyWater, [patient, urgent]);

        // The next stay waits for two transits, which outlast the turnaround.
        Assert.That(ArrivalOf(plan, urgent), Is.EqualTo(Harbours.At(1, 9)));
        Assert.That(ArrivalOf(plan, patient), Is.EqualTo(Harbours.At(1, 13)));
    }

    [Test]
    public void A_long_unimportant_stay_is_left_out_when_it_would_delay_many()
    {
        var blocker = Harbours.Call(1, Harbours.At(1, 0), 60);
        var others = Enumerable.Range(2, 6).Select(id => Harbours.Call(id, Harbours.Start.AddHours(8 * (id - 1)), 4, priority: 5)).ToList();

        var plan = _planner.Plan(Harbours.SteadyWater, [blocker, .. others]);

        Assert.That(others.Select(call => ArrivalOf(plan, call)), Is.EqualTo(others.Select(call => call.Visit.RequestedArrival)));
        Assert.That(plan, Has.Count.EqualTo(others.Count));
    }

    [TestCase(0, true)]
    [TestCase(5, false)]
    public void The_last_arrival_is_exactly_48_hours_after_the_request(int minutesTooLate, bool planned)
    {
        var requested = Harbours.At(1, 8);
        var reopens = requested.AddHours(47).AddMinutes(minutesTooLate);
        var state = Harbours.SteadyWater with { Closures = [new Closure(requested.AddDays(-1), reopens, "Storm")] };
        var call = Harbours.Call(1, requested, 2);

        var plan = _planner.Plan(state, [call]);

        Assert.That(plan.Select(stay => stay.Arrival), Is.EqualTo(planned ? new[] { requested.AddHours(48) } : []));
    }

    [Test]
    public void Arrivals_keep_the_five_minute_steps_of_their_own_request()
    {
        var first = Harbours.Call(1, Harbours.At(1, 8), 2, priority: 5);
        var second = Harbours.Call(2, Harbours.At(1, 8, 2), 2);

        var plan = _planner.Plan(Harbours.SteadyWater, [first, second]);

        Assert.That(ArrivalOf(plan, second), Is.EqualTo(Harbours.At(1, 12, 2)));
    }

    [Test]
    public void The_longer_turnaround_counts_between_stays_under_different_rules()
    {
        var quick = Harbours.SeedRules with { Transit = TimeSpan.FromMinutes(5), Turnaround = TimeSpan.FromHours(3) };
        var state = Harbours.SteadyWater with
        {
            Rules = [quick, quick with { ValidFrom = Harbours.At(1, 10), Turnaround = TimeSpan.FromMinutes(30) }],
        };
        var before = Harbours.Call(1, Harbours.At(1, 8), 4, priority: 5);
        var after = Harbours.Call(2, Harbours.At(1, 11), 2);

        var plan = _planner.Plan(state, [before, after]);

        Assert.That(ArrivalOf(plan, after), Is.EqualTo(Harbours.At(1, 15)));
    }

    [Test]
    public void A_call_with_a_fixed_stay_or_listed_twice_is_not_planned_again()
    {
        var fixedCall = Harbours.Call(1, Harbours.At(1, 8), 2);
        var repeated = Harbours.Call(2, Harbours.At(2, 8), 2);
        var state = Harbours.SteadyWater with
        {
            PlannedStays = [new PlannedStay(fixedCall.Visit.CallId, "A", Harbours.At(1, 8), fixedCall.Visit.Stay)],
        };

        var plan = _planner.Plan(state, [fixedCall, repeated, repeated]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { repeated.Visit.CallId }));
    }

    [Test]
    public void A_crowded_plan_breaks_no_rule_and_costs_less_than_one_by_one()
    {
        var (state, calls) = Harbours.Crowded();

        var plan = _planner.Plan(state, calls);

        AssertValid(state, calls, plan);
        Assert.That(CostOf(calls, plan), Is.LessThan(0.9 * CostOf(calls, OneByOne(state, calls))));
    }

    [Test]
    public void The_same_input_gives_the_same_plan()
    {
        var (state, calls) = Harbours.Crowded();

        Assert.That(new DayPlanner().Plan(state, calls), Is.EqualTo(new DayPlanner().Plan(state, calls)));
    }

    private static DateTimeOffset ArrivalOf(IReadOnlyList<PlannedStay> plan, DayCall call) =>
        plan.Single(stay => stay.CallId == call.Visit.CallId).Arrival;

    private static double CostOf(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan) =>
        calls.Sum(call => call.Priority * (plan.SingleOrDefault(stay => stay.CallId == call.Visit.CallId) is { } stay
            ? (stay.Arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));

    private void AssertValid(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var planned = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var wait = stay.Arrival - visit.RequestedArrival;
            Assert.That(_visits.Check(planned, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(wait, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(wait.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
        }
    }

    private List<PlannedStay> OneByOne(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var plan = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            if (_visits.Suggest(state with { PlannedStays = [.. state.PlannedStays, .. plan] }, visit) is { } slot)
            {
                plan.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return plan;
    }
}
