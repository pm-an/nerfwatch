using NUnit.Framework;

namespace SlackWater.Domain.Tests;

[TestFixture]
[Parallelizable(ParallelScope.All)]
public sealed class DayPlannerTests
{
    private static readonly DateTimeOffset Midnight = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly DayPlanner planner = new();

    [TestCase(10, 3, "B", 16.75)]
    [TestCase(8, 9, "A", 8)]
    public void Plan_gives_a_single_call_the_first_slot_the_tide_allows(double requested, double stay, string berth, double arrival)
    {
        var call = Call(requested, stay, length: 80, draught: 6.4m);

        var plan = planner.Plan(SeedHarbour(), [call]);

        Assert.That(plan, Is.EqualTo(new[] { Stay(call, berth, arrival) }));
    }

    [Test]
    public void Plan_leaves_out_a_call_that_fits_nowhere()
    {
        var plan = planner.Plan(SeedHarbour(), [Call(10, 5, length: 80, draught: 6.4m)]);

        Assert.That(plan, Is.Empty);
    }

    [Test]
    public void Plan_without_calls_is_empty() =>
        Assert.That(planner.Plan(SeedHarbour(), []), Is.Empty);

    [Test]
    public void Plan_lets_an_urgent_call_go_before_an_earlier_one()
    {
        var early = Call(10, 4, priority: 1);
        var urgent = Call(10.5, 4, priority: 5);

        var plan = planner.Plan(CalmHarbour("A"), [early, urgent]);

        Assert.That(plan, Is.EquivalentTo(new[] { Stay(urgent, "A", 10.5), Stay(early, "A", 16.5) }));
    }

    [Test]
    public void Plan_sends_one_ship_at_a_time_through_the_channel()
    {
        var calls = new[] { Call(10, 6, priority: 1), Call(10, 6, priority: 2), Call(10, 6, priority: 3) };

        var plan = planner.Plan(CalmHarbour("A", "B", "C"), calls);

        Assert.That(calls.Select(call => ArrivalOf(plan, call)), Is.EqualTo(new[] { At(12), At(11), At(10) }));
    }

    [TestCase(30, 120)]
    [TestCase(120, 30)]
    public void Plan_keeps_the_longer_turnaround_between_ships_under_different_rules(int before, int after)
    {
        var state = CalmHarbour("A") with { Rules = [Rules(-24, before, 15), Rules(10.5, after, 15)] };
        var first = Call(6, 4, priority: 5);
        var second = Call(10.5, 4, priority: 1);

        var plan = planner.Plan(state, [first, second]);

        Assert.That(plan, Is.EquivalentTo(new[] { Stay(first, "A", 6), Stay(second, "A", 12) }));
    }

    [Test]
    public void Plan_works_around_a_fixed_stay()
    {
        var call = Call(10, 4, priority: 5);
        var state = CalmHarbour("A") with { PlannedStays = [new PlannedStay(Guid.NewGuid(), "A", At(9), TimeSpan.FromHours(3))] };

        Assert.That(planner.Plan(state, [call]), Is.EqualTo(new[] { Stay(call, "A", 14) }));
    }

    [Test]
    public void Plan_does_not_add_a_call_that_already_has_a_fixed_stay()
    {
        var call = Call(10, 4);
        var state = CalmHarbour("A") with { PlannedStays = [Stay(call, "A", 20)] };

        Assert.That(planner.Plan(state, [call]), Is.Empty);
    }

    [TestCase(57, 1)]
    [TestCase(57.05, 0)]
    public void Plan_delays_a_call_by_48_hours_at_most(double closedUntil, int planned)
    {
        var state = CalmHarbour("A") with { Closures = [new Closure(At(0), At(closedUntil), "Dredging")] };

        Assert.That(planner.Plan(state, [Call(10, 4)]), Has.Count.EqualTo(planned));
    }

    private static HarbourState SeedHarbour() => new(
        [new Berth("A", 120, 6.5m, true), new Berth("B", 90, 5.0m, false), new Berth("C", 180, 9.0m, true)],
        [
            Tide(0, 20, 0.6m), Tide(6, 30, 4.4m), Tide(12, 45, 0.8m), Tide(18, 55, 4.2m), Tide(25, 5, 0.7m),
            Tide(31, 15, 4.3m), Tide(37, 30, 0.9m), Tide(43, 40, 4.1m), Tide(49, 50, 0.8m), Tide(56, 0, 4.2m),
            Tide(62, 15, 1.0m), Tide(68, 25, 4.0m), Tide(74, 35, 0.9m),
        ],
        [Rules(-24, 30, 60)],
        [],
        []);

    private static HarbourState CalmHarbour(params string[] berths) => new(
        [.. berths.Select(code => new Berth(code, 200, 9, true))],
        [Tide(-24, 0, 3), Tide(120, 0, 3)],
        [Rules(-24, 30, 60)],
        [],
        []);

    private static HarbourRules Rules(double from, int turnaround, int transit) =>
        new(At(from), 5, 1, 0.3m, TimeSpan.FromMinutes(turnaround), TimeSpan.FromMinutes(transit));

    private static TidePoint Tide(int hours, int minutes, decimal height) => new(At(hours).AddMinutes(minutes), height);

    private static DayCall Call(double requested, double stay, int priority = 1, decimal length = 100, decimal draught = 4) =>
        new(new Visit(Guid.NewGuid(), length, draught, false, At(requested), TimeSpan.FromHours(stay)), priority);

    private static PlannedStay Stay(DayCall call, string berth, double arrival) =>
        new(call.Visit.CallId, berth, At(arrival), call.Visit.Stay);

    private static DateTimeOffset ArrivalOf(IReadOnlyList<PlannedStay> plan, DayCall call) =>
        plan.Single(stay => stay.CallId == call.Visit.CallId).Arrival;

    private static DateTimeOffset At(double hours) => Midnight.AddHours(hours);
}
