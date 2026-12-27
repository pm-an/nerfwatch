using static SlackWater.Domain.Tests.Harbour;

namespace SlackWater.Domain.Tests;

public sealed class VisitPlannerTests
{
    private readonly VisitPlanner planner = new();

    [TestCase("2027-03-01 06:30", 4.400)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    [TestCase("2027-03-01 00:20", 0.600)]
    [TestCase("2027-03-04 02:35", 0.900)]
    public void Tide_height_follows_the_curve(string at, decimal expected) =>
        Assert.That(planner.TideHeight(Seed.Tides, At(at)), Is.EqualTo(expected));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void Tide_height_is_unknown_outside_the_points(string at) =>
        Assert.That(planner.TideHeight(Seed.Tides, At(at)), Is.Null);

    [Test]
    public void Tide_height_is_unknown_without_points() => Assert.That(planner.TideHeight([], At("2027-03-01 06:30")), Is.Null);

    [Test]
    public void Tide_points_may_come_in_any_order() =>
        Assert.That(planner.TideHeight([.. Seed.Tides.Reverse()], At("2027-03-01 08:00")), Is.EqualTo(3.912m));

    [TestCase("2027-03-01 01:20", 3)]
    [TestCase("2027-03-03 22:35", 3)]
    public void Tide_may_cover_the_visit_exactly(string arrival, double hours) =>
        Assert.That(Check(Seed, Ship(arrival, hours), "C", arrival), Is.Empty);

    [TestCase("2027-03-01 01:19", 3)]
    [TestCase("2027-03-03 22:36", 3)]
    public void Unknown_tide_is_reported_without_depth_rules(string arrival, double hours) =>
        Assert.That(Check(Seed, Ship(arrival, hours, draught: 50m), "C", arrival), Is.EqualTo(new[] { ViolationCodes.TideUnknown }));

    [TestCase(81.81, false)]
    [TestCase(81.82, true)]
    public void Berth_is_a_tenth_longer_than_the_ship(decimal length, bool isBroken) =>
        Assert.That(
            Check(Seed, Ship("2027-03-01 10:00", length: length), "B", "2027-03-01 10:00").Contains(ViolationCodes.BerthLength),
            Is.EqualTo(isBroken));

    [Test]
    public void Shore_power_is_needed_only_by_ships_that_ask_for_it()
    {
        var ship = Ship("2027-03-01 10:00", needsShorePower: true);
        Assert.Multiple(() =>
        {
            Assert.That(Check(Seed, ship, "B", "2027-03-01 10:00"), Is.EqualTo(new[] { ViolationCodes.BerthPower }));
            Assert.That(Check(Seed, ship, "A", "2027-03-01 10:00"), Is.Empty);
        });
    }

    [Test]
    public void Channel_must_be_deep_enough_in_both_transits()
    {
        // At 08:00 the water is 3.912 above datum and falling, so the channel takes a draught of 7.912 until then.
        var entering = Ship("2027-03-01 08:00", hours: 1, draught: 7.912m);
        var leaving = Ship("2027-03-01 06:30", hours: 0.5, draught: 7.912m);
        Assert.Multiple(() =>
        {
            Assert.That(Check(Seed, entering, "C", "2027-03-01 08:00"), Is.EqualTo(new[] { ViolationCodes.ChannelDepth }));
            Assert.That(Check(Seed, leaving, "C", "2027-03-01 06:30"), Is.Empty);
            Assert.That(
                Check(Seed, leaving with { Draught = 7.913m }, "C", "2027-03-01 06:30"),
                Is.EqualTo(new[] { ViolationCodes.ChannelDepth }));
        });
    }

    [Test]
    public void Berth_must_be_deep_enough_at_low_water_inside_the_stay()
    {
        // Low water at 12:45 leaves 6.5 + 0.8 - 0.3 = 7.0 at berth A, while both transits have more water.
        var ship = Ship("2027-03-01 08:00", hours: 9, draught: 7.0m);
        Assert.Multiple(() =>
        {
            Assert.That(Check(Seed, ship, "A", "2027-03-01 08:00"), Does.Not.Contain(ViolationCodes.BerthDepth));
            Assert.That(
                Check(Seed, ship with { Draught = 7.001m }, "A", "2027-03-01 08:00"), Does.Contain(ViolationCodes.BerthDepth));
        });
    }

    [TestCase("2027-03-01 15:30", false)]
    [TestCase("2027-03-01 15:29", true)]
    [TestCase("2027-03-01 08:30", false)]
    [TestCase("2027-03-01 08:31", true)]
    public void Turnaround_separates_two_stays_at_a_berth(string arrival, bool isBroken)
    {
        var state = Seed with { PlannedStays = [Stay("C", "2027-03-01 12:00", 3)] };
        Assert.Multiple(() =>
        {
            Assert.That(Check(state, Ship(arrival), "C", arrival).Contains(ViolationCodes.BerthOccupied), Is.EqualTo(isBroken));
            Assert.That(Check(state, Ship(arrival), "A", arrival), Does.Not.Contain(ViolationCodes.BerthOccupied));
        });
    }

    [TestCase("2027-03-01 13:00", false)]
    [TestCase("2027-03-01 12:59", true)]
    [TestCase("2027-03-01 11:00", false)]
    [TestCase("2027-03-01 11:01", true)]
    public void Channel_takes_one_transit_at_a_time(string arrival, bool isBroken)
    {
        var state = Seed with { PlannedStays = [Stay("C", "2027-03-01 12:00", 8)] };
        Assert.That(Check(state, Ship(arrival), "A", arrival).Contains(ViolationCodes.ChannelBusy), Is.EqualTo(isBroken));
    }

    [Test]
    public void Leaving_ship_meets_an_entering_one()
    {
        var state = Seed with { PlannedStays = [Stay("C", "2027-03-01 16:00", 5)] };
        Assert.That(
            Check(state, Ship("2027-03-01 12:30"), "A", "2027-03-01 12:30"), Is.EqualTo(new[] { ViolationCodes.ChannelBusy }));
    }

    [Test]
    public void Other_ship_passes_under_the_rules_of_its_own_arrival()
    {
        var state = Seed with
        {
            Rules = [Rules("2027-01-01 00:00", transit: 60), Rules("2027-03-01 12:00", transit: 20)],
            PlannedStays = [Stay("C", "2027-03-01 11:55", 8)],
        };
        Assert.Multiple(() =>
        {
            // The other ship leaves from 19:55 to 20:55, because it arrived before the new rules.
            Assert.That(Check(state, Ship("2027-03-01 21:10"), "A", "2027-03-01 21:10"), Does.Contain(ViolationCodes.ChannelBusy));
            Assert.That(Check(state, Ship("2027-03-01 21:15"), "A", "2027-03-01 21:15"), Is.Empty);
        });
    }

    [TestCase("2027-03-01 11:55", false)]
    [TestCase("2027-03-01 12:00", true)]
    public void Rules_in_force_are_those_of_the_planned_arrival(string arrival, bool isBroken)
    {
        var state = Seed with { Rules = [Rules("2027-03-01 12:00", channelDepth: 0m), Rules("2027-01-01 00:00")] };
        Assert.That(
            Check(state, Ship("2027-03-01 08:00"), "A", arrival).Contains(ViolationCodes.ChannelDepth), Is.EqualTo(isBroken));
    }

    [TestCase("2027-03-01 09:00", "2027-03-01 09:01", true)]
    [TestCase("2027-03-01 10:00", "2027-03-01 13:00", false)]
    [TestCase("2027-03-01 13:59", "2027-03-01 15:00", true)]
    [TestCase("2027-03-01 14:00", "2027-03-01 15:00", false)]
    [TestCase("2027-03-01 08:00", "2027-03-01 09:00", false)]
    public void Closure_stops_transits_but_not_a_stay(string from, string to, bool isBroken)
    {
        var state = Seed with { Closures = [new Closure(At(from), At(to), "Dredging")] };
        Assert.That(
            Check(state, Ship("2027-03-01 10:00"), "A", "2027-03-01 10:00"),
            Is.EqualTo(isBroken ? new[] { ViolationCodes.HarbourClosed } : []));
    }

    [Test]
    public void Ship_is_not_in_conflict_with_its_own_earlier_plan()
    {
        var ship = Ship("2027-03-01 10:00");
        var state = Seed with { PlannedStays = [new PlannedStay(ship.CallId, "A", ship.RequestedArrival, ship.Stay)] };
        Assert.That(Check(state, ship, "A", "2027-03-01 10:15"), Is.Empty);
    }

    [Test]
    public void Every_broken_rule_is_reported_once()
    {
        var ship = Ship("2027-03-01 12:00", length: 100m, draught: 9m, needsShorePower: true);
        var state = Seed with
        {
            Closures = [new Closure(At("2027-03-01 11:00"), At("2027-03-01 11:30"), "Fog"), new Closure(At("2027-03-01 11:15"), At("2027-03-01 15:30"), "Wind")],
            PlannedStays = [Stay("B", "2027-03-01 11:30", 1), Stay("B", "2027-03-01 13:30", 3)],
        };
        Assert.That(Check(state, ship, "B", "2027-03-01 12:00"), Is.EquivalentTo(new[]
        {
            ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
            ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
        }));
    }

    [Test]
    public void Extreme_ships_and_times_break_rules_instead_of_the_planner()
    {
        var ship = Ship("2027-03-01 10:00", length: decimal.MaxValue, draught: decimal.MaxValue);
        Assert.Multiple(() =>
        {
            Assert.That(Check(Seed, ship, "C", "2027-03-01 10:00"), Does.Contain(ViolationCodes.BerthLength));
            Assert.That(planner.Check(Seed, ship, "C", DateTimeOffset.MaxValue), Does.Contain(ViolationCodes.TideUnknown));
            Assert.That(planner.Suggest(Seed, ship with { RequestedArrival = DateTimeOffset.MaxValue }), Is.Null);
            Assert.That(planner.Suggest(Seed, ship with { RequestedArrival = DateTimeOffset.MinValue }), Is.Null);
        });
    }

    [Test]
    public void Unknown_berth_is_refused() =>
        Assert.That(() => Check(Seed, Ship("2027-03-01 10:00"), "Z", "2027-03-01 10:00"), Throws.ArgumentException);

    [TestCase("2027-03-01 10:00", 3, "B", "2027-03-01 16:45")]
    [TestCase("2027-03-01 08:00", 9, "A", "2027-03-01 08:00")]
    public void Suggestion_matches_the_specification(string requested, double hours, string berth, string arrival) =>
        Assert.That(
            planner.Suggest(Seed, Ship(requested, hours, draught: 6.4m)), Is.EqualTo(new Slot(berth, At(arrival))));

    [Test]
    public void Nothing_is_suggested_when_one_high_water_is_too_short() =>
        Assert.That(planner.Suggest(Seed, Ship("2027-03-01 10:00", 5, draught: 6.4m)), Is.Null);

    [Test]
    public void Shortest_berth_then_lowest_code_is_suggested()
    {
        var state = Seed with { Berths = [new("D", 90m, 9m, false), new("C", 180m, 9m, true), new("B", 90m, 9m, false)] };
        Assert.That(planner.Suggest(state, Ship("2027-03-01 10:00")), Is.EqualTo(new Slot("B", At("2027-03-01 10:00"))));
    }

    [TestCase("2027-03-02 23:00", "2027-03-03 00:00")]
    [TestCase("2027-03-02 23:05", null)]
    public void Suggestion_looks_48_hours_ahead_with_both_ends_included(string closedUntil, string? expected)
    {
        var state = Seed with
        {
            Closures = [new Closure(At("2027-02-01 00:00"), At(closedUntil), "Ice")],
        };
        var expectedSlot = expected is null ? null : new Slot("B", At(expected));
        Assert.That(planner.Suggest(state, Ship("2027-03-01 00:00")), Is.EqualTo(expectedSlot));
    }

    private IReadOnlyList<string> Check(HarbourState state, Visit visit, string berth, string arrival) =>
        planner.Check(state, visit, berth, At(arrival));
}
