using NUnit.Framework;
using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class VisitPlannerTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase("2027-03-01 06:30", 4.400)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    [TestCase("2027-03-01 00:20", 0.600)]
    [TestCase("2027-03-04 02:35", 0.900)]
    public void Tide_height_follows_the_curve_between_known_points(string at, decimal expected) =>
        Assert.That(_planner.TideHeight(State.Tides, At(at)), Is.EqualTo(expected));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void Tide_height_is_unknown_outside_the_points(string at) =>
        Assert.That(_planner.TideHeight(State.Tides, At(at)), Is.Null);

    [Test]
    public void Tide_height_is_unknown_without_points() =>
        Assert.That(_planner.TideHeight([], At("2027-03-01 08:00")), Is.Null);

    [Test]
    public void Tide_height_does_not_depend_on_the_order_of_the_points() =>
        Assert.That(_planner.TideHeight([.. State.Tides.Reverse()], At("2027-03-01 08:00")), Is.EqualTo(3.912m));

    [Test]
    public void Suggestion_waits_for_the_next_high_water()
    {
        var slot = _planner.Suggest(State, Ship("2027-03-01 10:00", 3));

        Assert.That(slot, Is.EqualTo(new Slot("B", At("2027-03-01 16:45"))));
    }

    [Test]
    public void Suggestion_is_empty_for_a_stay_too_long_for_one_high_water_and_too_short_for_the_next() =>
        Assert.That(_planner.Suggest(State, Ship("2027-03-01 10:00", 5)), Is.Null);

    [Test]
    public void Suggestion_takes_the_requested_time_when_it_fits()
    {
        var slot = _planner.Suggest(State, Ship("2027-03-01 08:00", 9));

        Assert.That(slot, Is.EqualTo(new Slot("A", At("2027-03-01 08:00"))));
    }

    [Test]
    public void Suggestion_takes_the_lowest_code_of_equally_long_berths()
    {
        var state = State with { Berths = [new("Q", 100, 9, true), new("P", 100, 9, true), new("O", 110, 9, true)] };

        Assert.That(_planner.Suggest(state, Ship("2027-03-01 08:00", 3))?.BerthCode, Is.EqualTo("P"));
    }

    [TestCase(48, true)]
    [TestCase(48 + (5 / 60.0), false)]
    public void Suggestion_looks_48_hours_ahead_with_both_ends_included(double closedHours, bool found)
    {
        var requested = At("2027-03-01 03:00");
        var closure = new Closure(requested.AddHours(-2), requested.AddHours(closedHours - 1), "Dredging");
        var ship = Ship("2027-03-01 03:00", 2, draught: 3);

        var slot = _planner.Suggest(State with { Closures = [closure] }, ship);

        Assert.That(slot?.Arrival, Is.EqualTo(found ? requested.AddHours(48) : null));
    }

    [Test]
    public void Suggestion_at_the_end_of_the_calendar_is_empty()
    {
        var ship = Ship("2027-03-01 10:00", 3) with { RequestedArrival = DateTimeOffset.MaxValue };

        Assert.That(_planner.Suggest(State, ship), Is.Null);
    }

    [Test]
    public void A_plan_that_keeps_every_rule_has_no_violations() =>
        Assert.That(Check(Ship("2027-03-01 08:00", 9), "A", "2027-03-01 08:00"), Is.Empty);

    [TestCase("2027-03-01 01:20", 0)]
    [TestCase("2027-03-01 01:19", 1)]
    public void The_tide_must_be_known_from_the_start_of_the_entry(string arrival, int violations) =>
        Assert.That(Check(Ship(arrival, 1, draught: 1), "C", arrival), Has.Exactly(violations).EqualTo(ViolationCodes.TideUnknown));

    [TestCase(109.09, 0)]
    [TestCase(109.1, 1)]
    public void The_berth_is_a_tenth_longer_than_the_ship(decimal length, int violations) =>
        Assert.That(
            Check(Ship("2027-03-01 08:00", 1, length, 4), "A", "2027-03-01 08:00"),
            Has.Exactly(violations).EqualTo(ViolationCodes.BerthLength));

    [Test]
    public void A_ship_that_needs_shore_power_gets_it() =>
        Assert.That(
            Check(Ship("2027-03-01 08:00", 1, draught: 4, power: true), "B", "2027-03-01 08:00"),
            Is.EqualTo(new[] { ViolationCodes.BerthPower }));

    [TestCase("2027-03-01 16:45", 0)]
    [TestCase("2027-03-01 16:40", 1)]
    public void The_channel_is_deep_enough_during_the_whole_transit(string arrival, int violations) =>
        Assert.That(
            Check(Ship(arrival, 1), "C", arrival),
            Has.Exactly(violations).EqualTo(ViolationCodes.ChannelDepth));

    [Test]
    public void The_berth_is_deep_enough_at_low_water_in_the_middle_of_the_stay() =>
        Assert.That(
            Check(Ship("2027-03-01 08:00", 9), "B", "2027-03-01 08:00"),
            Is.EqualTo(new[] { ViolationCodes.BerthDepth }));

    [TestCase("2027-03-01 12:30", 0)]
    [TestCase("2027-03-01 12:29", 1)]
    [TestCase("2027-03-01 06:30", 0)]
    [TestCase("2027-03-01 06:31", 1)]
    public void Stays_at_one_berth_are_apart_by_the_turnaround(string arrival, int violations)
    {
        var state = State with { PlannedStays = [Stay("C", "2027-03-01 09:00", 3)] };

        Assert.That(
            _planner.Check(state, Ship(arrival, 2, draught: 3), "C", At(arrival)),
            Has.Exactly(violations).EqualTo(ViolationCodes.BerthOccupied));
    }

    [TestCase("2027-03-01 10:00", 0)]
    [TestCase("2027-03-01 09:59", 1)]
    [TestCase("2027-03-01 08:00", 0)]
    [TestCase("2027-03-01 08:01", 1)]
    public void A_transit_may_start_when_another_ends(string arrival, int violations)
    {
        var state = State with { PlannedStays = [Stay("C", "2027-03-01 09:00", 9)] };

        Assert.That(
            _planner.Check(state, Ship(arrival, 5, draught: 3), "A", At(arrival)),
            Has.Exactly(violations).EqualTo(ViolationCodes.ChannelBusy));
    }

    [TestCase("2027-03-01 08:00", "2027-03-01 09:00", 0)]
    [TestCase("2027-03-01 08:00", "2027-03-01 09:01", 1)]
    [TestCase("2027-03-01 10:00", "2027-03-01 15:00", 0)]
    [TestCase("2027-03-01 09:59", "2027-03-01 11:00", 1)]
    [TestCase("2027-03-01 15:59", "2027-03-01 16:30", 1)]
    public void Only_transits_avoid_a_closure(string from, string to, int violations)
    {
        var state = State with { Closures = [new Closure(At(from), At(to), "Dredging")] };

        Assert.That(
            _planner.Check(state, Ship("2027-03-01 10:00", 5, draught: 3), "C", At("2027-03-01 10:00")),
            Has.Exactly(violations).EqualTo(ViolationCodes.HarbourClosed));
    }

    [Test]
    public void A_ship_is_not_in_conflict_with_its_own_earlier_plan()
    {
        var ship = Ship("2027-03-01 08:00", 9);
        var state = State with { PlannedStays = [new(ship.CallId, "A", At("2027-03-01 08:30"), ship.Stay)] };

        Assert.That(_planner.Check(state, ship, "A", At("2027-03-01 08:00")), Is.Empty);
    }

    [Test]
    public void The_rules_in_force_at_the_arrival_count()
    {
        var stricter = Rules with { ValidFrom = At("2027-03-01 17:00"), UnderKeelClearance = 3 };
        var state = State with { Rules = [stricter, Rules] };
        var ship = Ship("2027-03-01 16:45", 1);

        Assert.Multiple(() =>
        {
            Assert.That(_planner.Check(state, ship, "C", At("2027-03-01 16:55")), Is.Empty);
            Assert.That(_planner.Check(state, ship, "C", At("2027-03-01 17:00")), Is.EqualTo(new[] { ViolationCodes.ChannelDepth }));
        });
    }

    [Test]
    public void Another_ship_moves_by_the_rules_at_its_own_arrival()
    {
        var slower = Rules with { ValidFrom = At("2027-03-01 09:00"), Transit = TimeSpan.FromHours(2) };
        var state = State with { Rules = [Rules, slower], PlannedStays = [Stay("C", "2027-03-01 09:30", 12)] };
        var ship = Ship("2027-03-01 08:00", 5, draught: 3);

        Assert.That(_planner.Check(state, ship, "A", At("2027-03-01 08:00")), Is.EqualTo(new[] { ViolationCodes.ChannelBusy }));
    }

    [Test]
    public void Every_broken_rule_is_reported()
    {
        var state = State with
        {
            PlannedStays = [Stay("B", "2027-03-01 13:00", 3)],
            Closures = [new Closure(At("2027-03-01 12:00"), At("2027-03-01 13:00"), "Dredging")],
        };

        var violations = _planner.Check(state, Ship("2027-03-01 13:00", 3, 200, 7, true), "B", At("2027-03-01 13:00"));

        Assert.That(violations, Is.EquivalentTo(new[]
        {
            ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
            ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
        }));
    }

    [Test]
    public void Depth_is_not_judged_when_the_tide_is_unknown() =>
        Assert.That(
            Check(Ship("2027-04-01 13:00", 3, draught: 50), "C", "2027-04-01 13:00"),
            Is.EqualTo(new[] { ViolationCodes.TideUnknown }));

    private IReadOnlyList<string> Check(Visit visit, string berth, string arrival) =>
        _planner.Check(State, visit, berth, At(arrival));
}
