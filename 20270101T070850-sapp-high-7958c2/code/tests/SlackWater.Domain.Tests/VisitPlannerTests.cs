using static SlackWater.Domain.Tests.TestHarbour;

namespace SlackWater.Domain.Tests;

public class VisitPlannerTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase("2027-03-01 06:30", 4.400)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    [TestCase("2027-03-01 00:20", 0.600)]
    [TestCase("2027-03-04 02:35", 0.900)]
    public void Tide_height_follows_the_cosine_between_neighbouring_points(string at, double expected) =>
        Assert.That(_planner.TideHeight(Seed.Tides, At(at)), Is.EqualTo((decimal)expected));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void Tide_height_is_unknown_outside_the_points(string at) =>
        Assert.That(_planner.TideHeight(Seed.Tides, At(at)), Is.Null);

    [Test]
    public void Tide_height_is_unknown_without_points() =>
        Assert.That(_planner.TideHeight([], At("2027-03-01 06:30")), Is.Null);

    [TestCase("2027-03-01 10:00", 3, "B", "2027-03-01 16:45")]
    [TestCase("2027-03-01 08:00", 9, "A", "2027-03-01 08:00")]
    public void Suggestion_matches_the_worked_examples(string requested, double hours, string berth, string arrival) =>
        Assert.That(_planner.Suggest(Seed, Visit(requested, hours, 6.4m)), Is.EqualTo(new Slot(berth, At(arrival))));

    [Test]
    public void Suggestion_is_none_when_the_stay_fits_no_high_water() =>
        Assert.That(_planner.Suggest(Seed, Visit("2027-03-01 10:00", 5, 6.4m)), Is.Null);

    [Test]
    public void Suggestion_includes_the_arrival_after_exactly_48_hours()
    {
        var closed = Seed with { Closures = [new Closure(At("2027-03-01 00:00"), At("2027-03-03 05:00"), "Dredging")] };

        Assert.Multiple(() =>
        {
            Assert.That(_planner.Suggest(closed, Visit("2027-03-01 06:00", 2)), Is.EqualTo(new Slot("B", At("2027-03-03 06:00"))));
            Assert.That(_planner.Suggest(closed, Visit("2027-03-01 05:55", 2)), Is.Null);
        });
    }

    [Test]
    public void Suggestion_takes_the_lowest_code_among_berths_of_one_length()
    {
        var twins = Seed with { Berths = [new Berth("Z", 100, 9, true), new Berth("K", 100, 9, true), new Berth("A", 120, 9, true)] };

        Assert.That(_planner.Suggest(twins, Visit("2027-03-01 06:00", 2))?.BerthCode, Is.EqualTo("K"));
    }

    [Test]
    public void Suggestion_near_the_end_of_the_calendar_is_none()
    {
        var visit = Visit("2027-03-01 06:00", 2) with { RequestedArrival = DateTimeOffset.MaxValue };

        Assert.That(_planner.Suggest(Seed, visit), Is.Null);
    }

    [TestCase(81.81, true)]
    [TestCase(81.82, false)]
    public void Berth_length_leaves_a_tenth_of_the_vessel_length(double length, bool fits) =>
        AssertBroken(Seed, Visit("2027-03-01 06:00", 2, length: (decimal)length), "B", "2027-03-01 06:00", fits ? [] : [ViolationCodes.BerthLength]);

    [Test]
    public void Vessel_of_any_size_is_checked()
    {
        var giant = Visit("2027-03-01 06:00", 2, draught: decimal.MaxValue, length: decimal.MaxValue);

        AssertBroken(Seed, giant, "A", "2027-03-01 06:00", [ViolationCodes.BerthLength, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth]);
    }

    [Test]
    public void Shore_power_is_needed_only_by_a_vessel_that_asks_for_it()
    {
        AssertBroken(Seed, Visit("2027-03-01 06:00", 2, power: true), "B", "2027-03-01 06:00", [ViolationCodes.BerthPower]);
        AssertBroken(Seed, Visit("2027-03-01 06:00", 2, power: true), "A", "2027-03-01 06:00", []);
    }

    [TestCase("2027-03-01 01:20", "2027-03-01 01:20", true)]
    [TestCase("2027-03-01 01:19", "2027-03-01 01:19", false)]
    [TestCase("2027-03-03 23:35", "2027-03-03 23:35", true)]
    [TestCase("2027-03-03 23:36", "2027-03-03 23:36", false)]
    public void Tide_must_be_known_for_both_transits(string requested, string arrival, bool known) =>
        AssertBroken(Seed, Visit(requested, 2), "B", arrival, known ? [] : [ViolationCodes.TideUnknown]);

    [Test]
    public void Depth_is_not_judged_when_the_tide_is_unknown() =>
        AssertBroken(Seed, Visit("2027-04-01 06:00", 2, draught: 50), "B", "2027-04-01 06:00", [ViolationCodes.TideUnknown]);

    [TestCase(4.6, true)]
    [TestCase(4.601, false)]
    public void Channel_depth_counts_a_low_water_inside_a_transit(double draught, bool deepEnough)
    {
        var visit = Visit("2027-03-02 01:30", 2, (decimal)draught);
        var state = Seed with { Rules = [Rules with { ChannelDepth = 4.9m }] };

        AssertBroken(state, visit, "C", "2027-03-02 01:30", deepEnough ? [] : [ViolationCodes.ChannelDepth]);
    }

    [TestCase(5.5, true)]
    [TestCase(5.501, false)]
    public void Berth_depth_counts_a_low_water_inside_the_stay(double draught, bool deepEnough) =>
        AssertBroken(Seed, Visit("2027-03-01 09:00", 7, (decimal)draught), "B", "2027-03-01 09:00", deepEnough ? [] : [ViolationCodes.BerthDepth]);

    [Test]
    public void Tide_is_rounded_to_millimetres_before_it_is_compared()
    {
        var state = Seed with { Rules = [Rules with { ChannelDepth = 5.0m, UnderKeelClearance = 0 }] };

        // The transit ends at 09:40, where the tide of 2.5617 rounds to 2.562.
        AssertBroken(state, Visit("2027-03-01 07:40", 1, 7.562m), "C", "2027-03-01 07:40", []);
        AssertBroken(state, Visit("2027-03-01 07:40", 1, 7.563m), "C", "2027-03-01 07:40", [ViolationCodes.ChannelDepth]);
    }

    [TestCase("2027-03-01 14:30", true)]
    [TestCase("2027-03-01 14:29", false)]
    [TestCase("2027-03-01 05:30", true)]
    [TestCase("2027-03-01 05:31", false)]
    public void Turnaround_separates_two_stays_at_one_berth(string arrival, bool free)
    {
        var shortTransit = Rules with { Transit = TimeSpan.FromMinutes(10) };
        var state = Seed with { Rules = [shortTransit], PlannedStays = [Stay("A", "2027-03-01 08:00", 6)] };

        AssertBroken(state, Visit(arrival, 2), "A", arrival, free ? [] : [ViolationCodes.BerthOccupied]);
        AssertBroken(state, Visit(arrival, 2), "C", arrival, []);
    }

    [TestCase("2027-03-01 09:00", true)]
    [TestCase("2027-03-01 08:59", false)]
    [TestCase("2027-03-01 07:00", true)]
    [TestCase("2027-03-01 07:01", false)]
    public void Channel_takes_one_transit_at_a_time(string arrival, bool free)
    {
        var state = Seed with { PlannedStays = [Stay("A", "2027-03-01 08:00", 12)] };

        AssertBroken(state, Visit(arrival, 4), "C", arrival, free ? [] : [ViolationCodes.ChannelBusy]);
    }

    [Test]
    public void Another_ship_keeps_the_transit_time_of_its_own_arrival()
    {
        var later = Rules with { ValidFrom = At("2027-03-01 08:30"), Transit = TimeSpan.FromMinutes(20) };
        var state = Seed with { Rules = [later, Rules], PlannedStays = [Stay("A", "2027-03-01 08:00", 2)] };

        // The other ship leaves from 10:00 to 11:00, although a ship that arrives now needs only 20 minutes.
        AssertBroken(state, Visit("2027-03-01 11:20", 2), "C", "2027-03-01 11:20", []);
        AssertBroken(state, Visit("2027-03-01 11:19", 2), "C", "2027-03-01 11:19", [ViolationCodes.ChannelBusy]);
    }

    [Test]
    public void Rules_in_force_are_the_ones_valid_at_the_planned_arrival()
    {
        var stricter = Rules with { ValidFrom = At("2027-03-01 08:00"), UnderKeelClearance = 9 };
        var state = Seed with { Rules = [Rules, stricter] };

        AssertBroken(state, Visit("2027-03-01 07:59", 2), "B", "2027-03-01 07:59", []);
        AssertBroken(state, Visit("2027-03-01 08:00", 2), "B", "2027-03-01 08:00", [ViolationCodes.ChannelDepth]);
    }

    [TestCase("2027-03-01 05:00", "2027-03-01 07:00", true)]
    [TestCase("2027-03-01 05:00", "2027-03-01 07:01", false)]
    [TestCase("2027-03-01 08:00", "2027-03-01 12:00", true)]
    [TestCase("2027-03-01 13:00", "2027-03-01 15:00", true)]
    [TestCase("2027-03-01 12:59", "2027-03-01 15:00", false)]
    public void Closure_blocks_the_transits_but_not_the_stay(string from, string to, bool open)
    {
        var state = Seed with { Closures = [new Closure(At(from), At(to), "Dredging")] };

        AssertBroken(state, Visit("2027-03-01 08:00", 4), "B", "2027-03-01 08:00", open ? [] : [ViolationCodes.HarbourClosed]);
    }

    [Test]
    public void Ship_is_not_in_conflict_with_its_own_earlier_plan()
    {
        var visit = Visit("2027-03-01 08:00", 4);
        var state = Seed with { PlannedStays = [new PlannedStay(visit.CallId, "B", visit.RequestedArrival, visit.Stay)] };

        AssertBroken(state, visit, "B", "2027-03-01 08:30", []);
        Assert.That(_planner.Suggest(state, visit), Is.EqualTo(new Slot("B", visit.RequestedArrival)));
    }

    [Test]
    public void Every_broken_rule_is_reported_once()
    {
        var state = Seed with
        {
            PlannedStays = [Stay("B", "2027-03-01 12:00", 4), Stay("B", "2027-03-01 17:00", 1)],
            Closures = [new Closure(At("2027-03-01 11:30"), At("2027-03-01 11:40"), "Dredging")],
        };

        AssertBroken(state, Visit("2027-03-01 12:00", 5, draught: 9, length: 100, power: true), "B", "2027-03-01 12:00",
        [
            ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
            ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
        ]);
    }

    private void AssertBroken(HarbourState state, Visit visit, string berth, string arrival, string[] expected) =>
        Assert.That(_planner.Check(state, visit, berth, At(arrival)), Is.EquivalentTo(expected));
}
