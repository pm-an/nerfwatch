using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class VisitPlannerTests
{
    // A shallow, short visit around high water that breaks no rule at any berth.
    private static readonly Visit Easy = Visit("2027-03-01 06:00", 1, draught: 2.0m, length: 50);

    private readonly VisitPlanner _planner = new();

    [TestCase("2027-03-01 06:30", 4.400)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    [TestCase("2027-03-01 00:20", 0.600)]
    [TestCase("2027-03-04 02:35", 0.900)]
    public void Tide_height_follows_the_curve_in_millimetres(string at, decimal expected) =>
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
        Assert.That(_planner.Suggest(State, Visit(requested, hours)), Is.EqualTo(new Slot(berth, At(arrival))));

    [Test]
    public void There_is_no_suggestion_when_one_high_water_is_too_short_and_the_next_too_far() =>
        Assert.That(_planner.Suggest(State, Visit("2027-03-01 10:00", 5)), Is.Null);

    [Test]
    public void Suggestion_takes_the_lowest_code_among_equally_short_berths()
    {
        var state = State with { Berths = [new("Z", 90, 5, false), new("Y", 90, 5, false), new("A", 95, 5, false)] };

        Assert.That(_planner.Suggest(state, Easy)?.BerthCode, Is.EqualTo("Y"));
    }

    [TestCase("2027-03-03 06:00", true)]
    [TestCase("2027-03-03 06:05", false)]
    public void Suggestion_looks_exactly_48_hours_ahead(string reopens, bool fits)
    {
        var state = State with { Closures = [new(At("2027-03-01 00:00"), At(reopens).AddHours(-1), "Dredging")] };

        Assert.That(_planner.Suggest(state, Easy), fits ? Is.EqualTo(new Slot("B", At("2027-03-03 06:00"))) : Is.Null);
    }

    [Test]
    public void A_valid_plan_breaks_no_rule() =>
        Assert.That(_planner.Check(State, Easy, "B", Easy.RequestedArrival), Is.Empty);

    [Test]
    public void All_broken_rules_are_reported_at_once()
    {
        var visit = Visit("2027-03-01 12:00", 2, draught: 9.0m, length: 100, power: true);
        var state = State with
        {
            Closures = [new(At("2027-03-01 11:30"), At("2027-03-01 11:40"), "Dredging")],
            PlannedStays = [Stay("B", "2027-03-01 12:00", 2)],
        };

        Assert.That(_planner.Check(state, visit, "B", visit.RequestedArrival), Is.EquivalentTo(new[]
        {
            ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
            ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
        }));
    }

    [TestCase("2027-03-01 01:19")]
    [TestCase("2027-03-04 00:36")]
    public void Depth_is_not_judged_when_the_tide_is_unknown_during_a_transit(string arrival)
    {
        var visit = Visit(arrival, 1, draught: 20);

        Assert.That(_planner.Check(State, visit, "A", visit.RequestedArrival), Is.EqualTo(new[] { ViolationCodes.TideUnknown }));
    }

    [TestCase(81.8, true)]
    [TestCase(81.9, false)]
    public void Berth_is_at_least_a_tenth_longer_than_the_vessel(decimal length, bool fits) =>
        Assert.That(
            _planner.Check(State, Easy with { VesselLength = length }, "B", Easy.RequestedArrival),
            fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.BerthLength }));

    [TestCase(6.0, true)]
    [TestCase(6.1, false)]
    public void Low_water_during_the_stay_counts_even_when_both_ends_are_deep_enough(decimal draught, bool fits)
    {
        // Low water at 12:45 leaves 5.5 + 0.8 - 0.3 = 6.0 metres at the berth.
        var state = State with { Berths = [new("A", 120, 5.5m, true)] };
        var visit = Visit("2027-03-01 08:00", 9, draught);

        Assert.That(
            _planner.Check(state, visit, "A", visit.RequestedArrival),
            fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.BerthDepth }));
    }

    [TestCase("2027-03-01 09:29", new[] { ViolationCodes.BerthOccupied })]
    [TestCase("2027-03-01 09:30", new string[0])]
    public void Turnaround_separates_two_stays_at_one_berth(string arrival, string[] expected)
    {
        // The rules leave the channel out of it: transits take no time here.
        var state = State with
        {
            Rules = [Rules with { Transit = TimeSpan.Zero }],
            PlannedStays = [Stay("B", "2027-03-01 08:00", 1)],
        };

        Assert.That(_planner.Check(state, Easy, "B", At(arrival)), Is.EqualTo(expected));
        Assert.That(_planner.Check(state, Easy, "C", At(arrival)), Is.Empty);
    }

    [TestCase("2027-03-01 08:59", new[] { ViolationCodes.ChannelBusy })]
    [TestCase("2027-03-01 09:00", new string[0])]
    public void A_transit_may_start_the_moment_another_ends(string arrival, string[] expected)
    {
        var state = State with { PlannedStays = [Stay("A", "2027-03-01 08:00", 8)] };

        Assert.That(_planner.Check(state, Easy with { Stay = TimeSpan.FromHours(3) }, "B", At(arrival)), Is.EqualTo(expected));
    }

    [TestCase("2027-03-01 08:00", "2027-03-01 09:00", true)]
    [TestCase("2027-03-01 04:00", "2027-03-01 05:00", true)]
    [TestCase("2027-03-01 06:00", "2027-03-01 07:00", true)]
    [TestCase("2027-03-01 07:59", "2027-03-01 09:00", false)]
    [TestCase("2027-03-01 04:00", "2027-03-01 05:01", false)]
    public void A_closure_only_stops_transits(string from, string to, bool open)
    {
        var state = State with { Closures = [new(At(from), At(to), "Dredging")] };

        Assert.That(
            _planner.Check(state, Easy, "B", Easy.RequestedArrival),
            open ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.HarbourClosed }));
    }

    [Test]
    public void A_ship_is_not_in_conflict_with_its_own_earlier_plan()
    {
        var state = State with { PlannedStays = [new(Easy.CallId, "B", Easy.RequestedArrival, Easy.Stay)] };

        Assert.That(_planner.Check(state, Easy, "B", Easy.RequestedArrival.AddMinutes(10)), Is.Empty);
    }

    [TestCase("2027-03-01 08:55", new string[0])]
    [TestCase("2027-03-01 09:00", new[] { ViolationCodes.ChannelDepth })]
    public void The_rules_in_force_at_the_arrival_apply(string arrival, string[] expected)
    {
        var stricter = Rules with { ValidFrom = At("2027-03-01 09:00"), UnderKeelClearance = 8 };
        var state = State with { Rules = [stricter, Rules] };

        Assert.That(_planner.Check(state, Easy, "B", At(arrival)), Is.EqualTo(expected));
    }

    [Test]
    public void Another_ships_transits_use_the_rules_at_its_own_arrival()
    {
        var quicker = Rules with { ValidFrom = At("2027-03-01 08:00"), Transit = TimeSpan.FromMinutes(20) };
        var state = State with { Rules = [Rules, quicker], PlannedStays = [Stay("A", "2027-03-01 08:30", 6)] };

        // This ship leaves from 07:00 to 08:00 under the old rules, the other one enters from 08:10 under the new ones.
        Assert.That(_planner.Check(state, Easy, "B", Easy.RequestedArrival), Is.Empty);
    }

    [Test]
    public void The_largest_possible_ship_is_judged_like_any_other()
    {
        var visit = Easy with { VesselLength = decimal.MaxValue, Draught = decimal.MaxValue };

        Assert.That(_planner.Check(State, visit, "A", visit.RequestedArrival), Is.EquivalentTo(new[]
        {
            ViolationCodes.BerthLength, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
        }));
    }
}
