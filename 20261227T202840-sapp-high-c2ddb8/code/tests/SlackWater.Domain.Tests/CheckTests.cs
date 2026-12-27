using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

internal sealed class CheckTests
{
    private const string Morning = "2027-03-01 08:00";
    private readonly VisitPlanner planner = new();

    [Test]
    public void A_plan_within_every_limit_has_no_violations() =>
        Assert.That(Check(State, Ship()), Is.Empty);

    [TestCase("2027-03-01 01:20", 0, Description = "The way in starts at the first point")]
    [TestCase("2027-03-01 01:19", 1, Description = "The way in starts before the first point")]
    [TestCase("2027-03-03 22:35", 0, Description = "The way out ends at the last point")]
    [TestCase("2027-03-03 22:36", 1, Description = "The way out ends after the last point")]
    public void The_tide_must_be_known_for_the_whole_visit(string arrival, int violations) =>
        Assert.That(
            Check(State, Ship(draught: 3m), arrival: arrival).Count(code => code == ViolationCodes.TideUnknown),
            Is.EqualTo(violations));

    [Test]
    public void Without_a_tide_the_other_rules_still_count_but_not_the_depth()
    {
        var ship = Ship(length: 200, draught: 30, power: true);

        Assert.That(
            Check(State.ClosedDuring("2029-01-01 00:00", "2031-01-01 00:00"), ship, "B", "2030-01-01 00:00"),
            Is.EquivalentTo(new[] { ViolationCodes.TideUnknown, ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.HarbourClosed }));
    }

    [TestCase(81.81, 0)]
    [TestCase(81.82, 1)]
    public void The_berth_is_a_tenth_longer_than_the_ship(decimal length, int violations) =>
        Assert.That(Check(State, Ship(length: length), "B"), Has.Count.EqualTo(violations));

    [TestCase("A", true)]
    [TestCase("B", false)]
    public void Shore_power_is_needed_when_the_ship_asks_for_it(string berth, bool valid) =>
        Assert.That(Check(State, Ship(power: true), berth), valid ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.BerthPower }));

    // The way out ends at 09:40, when the falling tide is at 2.562.
    [TestCase(6.562, 0)]
    [TestCase(6.563, 1)]
    public void The_channel_is_deep_enough_until_the_end_of_the_way_out(decimal draught, int violations) =>
        Assert.That(Check(State, Ship(hours: 2.0 / 3, draught: draught), "C"), Has.Count.EqualTo(violations));

    [Test]
    public void Low_water_inside_a_transit_counts()
    {
        var ship = Ship(hours: 4.25, draught: 4.801m);

        // Both ends of the way out from 12:15 to 13:15 are above 0.801, low water at 12:45 is not.
        Assert.That(planner.TideHeight(State.Tides, At("2027-03-01 12:15")), Is.GreaterThan(0.801m));
        Assert.That(planner.TideHeight(State.Tides, At("2027-03-01 13:15")), Is.GreaterThan(0.801m));
        Assert.That(Check(State, ship, "C"), Is.EqualTo(new[] { ViolationCodes.ChannelDepth }));
    }

    [TestCase(7.0, 0)]
    [TestCase(7.001, 1)]
    public void The_berth_is_deep_enough_at_low_water(decimal draught, int violations) =>
        Assert.That(
            Check(State, Ship(hours: 9, draught: draught), "A").Count(code => code == ViolationCodes.BerthDepth),
            Is.EqualTo(violations));

    [TestCase("2027-03-01 11:30", 0)]
    [TestCase("2027-03-01 11:29", 1)]
    public void Two_stays_at_a_berth_leave_time_to_turn_around(string arrival, int violations)
    {
        var state = State.With(Ship(), "A", Morning);

        Assert.That(
            Check(state, Ship(), "A", arrival).Count(code => code == ViolationCodes.BerthOccupied), Is.EqualTo(violations));
    }

    [TestCase("2027-03-01 09:00", 0, Description = "The way in starts the moment the other way in ends")]
    [TestCase("2027-03-01 08:59", 1)]
    [TestCase("2027-03-01 13:00", 0, Description = "The way in starts the moment the other way out ends")]
    [TestCase("2027-03-01 12:59", 1)]
    public void The_channel_takes_one_ship_at_a_time(string arrival, int violations)
    {
        var state = State.With(Ship(), "A", Morning);

        Assert.That(Check(state, Ship(hours: 3.5), "C", arrival), Has.Count.EqualTo(violations));
    }

    [Test]
    public void A_ship_is_not_in_its_own_way()
    {
        var ship = Ship();

        Assert.That(Check(State.With(ship, "A", Morning), ship, "A", "2027-03-01 08:30"), Is.Empty);
    }

    [TestCase("2027-03-01 06:00", "2027-03-01 07:00", 0)]
    [TestCase("2027-03-01 06:00", "2027-03-01 07:01", 1)]
    [TestCase("2027-03-01 08:00", "2027-03-01 11:00", 0)]
    [TestCase("2027-03-01 12:00", "2027-03-01 13:00", 0)]
    [TestCase("2027-03-01 11:59", "2027-03-01 13:00", 1)]
    public void A_closure_stops_transits_but_not_stays(string from, string to, int violations) =>
        Assert.That(Check(State.ClosedDuring(from, to), Ship()), Has.Count.EqualTo(violations));

    [Test]
    public void Each_ship_follows_the_rules_valid_at_its_own_arrival()
    {
        var slower = Rules with { ValidFrom = At("2027-03-01 09:30"), Transit = TimeSpan.FromMinutes(90) };
        var state = (State with { Rules = [slower, Rules] }).With(Ship(), "A", Morning);

        // From 09:30 on the way in takes 90 minutes, while the ship before still needs only 60 for its way out until 12:00.
        Assert.That(Check(state, Ship(), "C", "2027-03-01 13:30"), Is.Empty);
        Assert.That(Check(state, Ship(), "C", "2027-03-01 13:29"), Is.EqualTo(new[] { ViolationCodes.ChannelBusy }));
        Assert.That(Check(state, Ship(), "C", "2027-03-01 09:00"), Is.Empty);
    }

    [Test]
    public void An_unknown_berth_is_a_mistake_of_the_caller() =>
        Assert.That(() => Check(State, Ship(), "Z"), Throws.ArgumentException);

    private IReadOnlyList<string> Check(HarbourState state, Visit ship, string berth = "A", string arrival = Morning) =>
        planner.Check(state, ship, berth, At(arrival));
}
