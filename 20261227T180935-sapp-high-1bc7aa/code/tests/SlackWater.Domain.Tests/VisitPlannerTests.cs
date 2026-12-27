using SlackWater.Domain;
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
    public void Tide_height_follows_the_curve(string at, decimal expected) =>
        Assert.That(_planner.TideHeight(State.Tides, At(at)), Is.EqualTo(expected));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void Tide_height_is_unknown_outside_the_points(string at) =>
        Assert.That(_planner.TideHeight(State.Tides, At(at)), Is.Null);

    [Test]
    public void Tide_height_is_unknown_without_points() =>
        Assert.That(_planner.TideHeight([], At("2027-03-01 08:00")), Is.Null);

    [TestCase("2027-03-01 10:00", 3, "2027-03-01 16:45", "B")]
    [TestCase("2027-03-01 08:00", 9, "2027-03-01 08:00", "A")]
    public void Suggestion_matches_the_worked_examples(string requested, double hours, string arrival, string berth) =>
        Assert.That(_planner.Suggest(State, Ship(requested, hours, draught: 6.4m)), Is.EqualTo(new Slot(berth, At(arrival))));

    [Test]
    public void No_slot_when_the_stay_misses_every_high_water() =>
        Assert.That(_planner.Suggest(State, Ship("2027-03-01 10:00", 5, draught: 6.4m)), Is.Null);

    [Test]
    public void Suggestion_includes_the_last_step_of_the_48_hours()
    {
        var visit = Ship("2027-03-01 10:00", 1);
        var closed = State with { Closures = [new Closure(At("2027-02-01 00:00"), At("2027-03-03 09:00"), "Dredging")] };
        var longer = State with { Closures = [new Closure(At("2027-02-01 00:00"), At("2027-03-03 09:01"), "Dredging")] };

        Assert.That(_planner.Suggest(closed, visit), Is.EqualTo(new Slot("B", At("2027-03-03 10:00"))));
        Assert.That(_planner.Suggest(longer, visit), Is.Null);
    }

    [Test]
    public void Suggestion_prefers_the_lowest_code_among_equal_berths()
    {
        var twins = State with { Berths = [new("Z", 100m, 9m, false), new("M", 100m, 9m, false), new("A", 150m, 9m, false)] };
        Assert.That(_planner.Suggest(twins, Ship("2027-03-01 10:00", 1))?.BerthCode, Is.EqualTo("M"));
    }

    [TestCase("9999-12-31 23:00")]
    [TestCase("0001-01-01 00:00")]
    public void Edges_of_the_calendar_have_no_slot(string requested) =>
        Assert.That(_planner.Suggest(State, Ship(requested, 336)), Is.Null);

    [TestCase("2027-03-01 01:20", 2, false)]
    [TestCase("2027-03-01 01:19", 2, true)]
    [TestCase("2027-03-03 23:35", 2, false)]
    [TestCase("2027-03-03 23:36", 2, true)]
    public void Tide_must_cover_both_transits(string arrival, double hours, bool unknown) =>
        AssertBroken(ViolationCodes.TideUnknown, unknown, State, Ship(arrival, hours, draught: 1m), "C", arrival);

    [Test]
    public void Unknown_tide_leaves_the_depth_rules_out() =>
        Assert.That(
            _planner.Check(State, Ship("2027-04-01 00:00", 2, draught: 50m), "A", At("2027-04-01 00:00")),
            Is.EqualTo(new[] { ViolationCodes.TideUnknown }));

    [TestCase(81.8, false)]
    [TestCase(81.9, true)]
    public void Berth_is_a_tenth_longer_than_the_ship(decimal length, bool tooShort) =>
        AssertBroken(ViolationCodes.BerthLength, tooShort, State, Ship("2027-03-01 08:00", 1, length), "B", "2027-03-01 08:00");

    [TestCase(true, "B", true)]
    [TestCase(true, "A", false)]
    [TestCase(false, "B", false)]
    public void Shore_power_is_needed_only_by_ships_that_ask_for_it(bool needsPower, string berth, bool missing) =>
        AssertBroken(ViolationCodes.BerthPower, missing, State, Ship("2027-03-01 08:00", 1, power: needsPower), berth, "2027-03-01 08:00");

    // The tide is 3.912 at 08:00 and still falling, so the outbound transit from 07:00 to 08:00 allows 5 + 3.912 - 1.
    [TestCase(7.912, false)]
    [TestCase(7.913, true)]
    public void Channel_is_deep_enough_until_the_transit_ends(decimal draught, bool tooShallow) =>
        AssertBroken(ViolationCodes.ChannelDepth, tooShallow, State, Ship("2027-03-01 06:30", 0.5, draught: draught), "C", "2027-03-01 06:30");

    // Low water of 0.8 at 12:45 lies inside the stay: berth B allows 5 + 0.8 - 0.3.
    [TestCase(5.5, false)]
    [TestCase(5.501, true)]
    public void Berth_is_deep_enough_at_low_water_during_the_stay(decimal draught, bool tooShallow) =>
        AssertBroken(ViolationCodes.BerthDepth, tooShallow, State, Ship("2027-03-01 08:00", 9, draught: draught), "B", "2027-03-01 08:00");

    [TestCase("2027-03-01 12:30", false)]
    [TestCase("2027-03-01 12:29", true)]
    [TestCase("2027-03-01 07:30", false)]
    [TestCase("2027-03-01 07:31", true)]
    public void Turnaround_separates_stays_at_one_berth(string arrival, bool occupied)
    {
        var state = State with { PlannedStays = [Stay("A", "2027-03-01 10:00", 2)] };
        AssertBroken(ViolationCodes.BerthOccupied, occupied, state, Ship(arrival, 2), "A", arrival);
        AssertBroken(ViolationCodes.BerthOccupied, false, state, Ship(arrival, 2), "C", arrival);
    }

    // The other ship is in the channel from 09:00 to 10:00 and from 12:00 to 13:00.
    [TestCase("2027-03-01 11:00", false)]
    [TestCase("2027-03-01 10:59", true)]
    [TestCase("2027-03-01 09:00", false)]
    [TestCase("2027-03-01 09:01", true)]
    public void Channel_takes_one_transit_at_a_time(string arrival, bool busy)
    {
        var state = State with { PlannedStays = [Stay("A", "2027-03-01 10:00", 2)] };
        AssertBroken(ViolationCodes.ChannelBusy, busy, state, Ship(arrival, 5), "C", arrival);
    }

    // Transits run from 09:00 to 10:00 and from 12:00 to 13:00.
    [TestCase("2027-03-01 08:00", "2027-03-01 09:00", false)]
    [TestCase("2027-03-01 08:00", "2027-03-01 09:01", true)]
    [TestCase("2027-03-01 10:00", "2027-03-01 12:00", false)]
    [TestCase("2027-03-01 12:59", "2027-03-01 14:00", true)]
    [TestCase("2027-03-01 13:00", "2027-03-01 14:00", false)]
    public void Closure_stops_transits_but_not_stays(string from, string to, bool closed)
    {
        var state = State with { Closures = [new Closure(At(from), At(to), "Regatta")] };
        AssertBroken(ViolationCodes.HarbourClosed, closed, state, Ship("2027-03-01 10:00", 2), "A", "2027-03-01 10:00");
    }

    [Test]
    public void Own_earlier_plan_is_no_conflict()
    {
        var visit = Ship("2027-03-01 10:00", 2);
        var state = State with { PlannedStays = [new PlannedStay(visit.CallId, "A", At("2027-03-01 10:00"), visit.Stay)] };
        Assert.That(_planner.Check(state, visit, "A", At("2027-03-01 10:05")), Is.Empty);
    }

    [Test]
    public void Every_broken_rule_is_reported_once()
    {
        var state = State with
        {
            Closures = [new Closure(At("2027-03-01 00:00"), At("2027-03-02 00:00"), "Storm"), new Closure(At("2027-03-01 11:00"), At("2027-03-01 13:00"), "Regatta")],
            PlannedStays = [Stay("B", "2027-03-01 12:00", 2), Stay("B", "2027-03-01 15:00", 2)],
        };
        Assert.That(
            _planner.Check(state, Ship("2027-03-01 12:30", 4, 150m, 9m, true), "B", At("2027-03-01 12:30")),
            Is.EquivalentTo(new[]
            {
                ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
                ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
            }));
    }

    [Test]
    public void Rules_in_force_are_those_at_each_ships_own_arrival()
    {
        var later = Rules with { ValidFrom = At("2027-03-01 12:00"), Transit = TimeSpan.FromMinutes(120), Turnaround = TimeSpan.FromMinutes(90) };
        var state = State with { Rules = [later, Rules], PlannedStays = [Stay("A", "2027-03-01 08:00", 2)] };

        // The first ship is in the channel until 11:00 and at the berth until 10:00, whatever holds later.
        AssertBroken(ViolationCodes.ChannelBusy, true, state, Ship("2027-03-01 12:00", 1), "A", "2027-03-01 12:55");
        AssertBroken(ViolationCodes.ChannelBusy, false, state, Ship("2027-03-01 12:00", 1), "A", "2027-03-01 13:00");
        AssertBroken(ViolationCodes.BerthOccupied, true, state with { Rules = [later with { ValidFrom = At("2027-03-01 11:00") }, Rules] }, Ship("2027-03-01 11:00", 1), "A", "2027-03-01 11:25");
        AssertBroken(ViolationCodes.BerthOccupied, false, state, Ship("2027-03-01 11:00", 1), "A", "2027-03-01 11:25");
    }

    [Test]
    public void Absurd_sizes_break_rules_instead_of_the_planner() =>
        Assert.That(
            _planner.Check(State, Ship("2027-03-01 08:00", 1, decimal.MaxValue, decimal.MaxValue), "A", At("2027-03-01 08:00")),
            Is.EqualTo(new[] { ViolationCodes.BerthLength, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth }));

    private void AssertBroken(string code, bool broken, HarbourState state, Visit visit, string berth, string arrival)
    {
        var codes = _planner.Check(state, visit, berth, At(arrival));
        Assert.That(codes, broken ? Does.Contain(code) : Does.Not.Contain(code));
    }
}
