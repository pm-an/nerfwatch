using static SlackWater.Domain.Tests.TestHarbour;

namespace SlackWater.Domain.Tests;

public sealed class VisitPlannerTests
{
    private readonly VisitPlanner planner = new();

    [TestCase("2027-03-01 06:30", 4.4)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    [TestCase("2027-03-01 00:20", 0.6)]
    [TestCase("2027-03-04 02:35", 0.9)]
    public void Tide_height_follows_the_cosine_in_millimetres(string at, decimal expected) =>
        Assert.That(planner.TideHeight(Seed.Tides, At(at)), Is.EqualTo(expected));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void Tide_height_is_unknown_outside_the_points(string at) =>
        Assert.That(planner.TideHeight(Seed.Tides, At(at)), Is.Null);

    [Test]
    public void Tide_height_does_not_depend_on_the_order_of_the_points() =>
        Assert.That(planner.TideHeight([.. Seed.Tides.Reverse()], At("2027-03-01 08:00")), Is.EqualTo(3.912m));

    [Test]
    public void Tide_height_is_unknown_without_points() =>
        Assert.That(planner.TideHeight([], At("2027-03-01 08:00")), Is.Null);

    [TestCase("2027-03-01 10:00", 3, "B", "2027-03-01 16:45")]
    [TestCase("2027-03-01 08:00", 9, "A", "2027-03-01 08:00")]
    public void Suggestion_matches_the_worked_examples(string requested, double stay, string berth, string arrival) =>
        Assert.That(planner.Suggest(Seed, Ship(requested, stay)), Is.EqualTo(new Slot(berth, At(arrival))));

    [Test]
    public void Suggestion_is_empty_when_the_stay_misses_the_next_high_water() =>
        Assert.That(planner.Suggest(Seed, Ship(stayHours: 5)), Is.Null);

    [Test]
    public void Suggestion_tries_the_last_moment_of_the_48_hours()
    {
        var closedUntil = Seed with { Closures = [new(At("2027-03-01 00:00"), At("2027-03-03 07:00"), "Dredging")] };
        var visit = Ship("2027-03-01 08:00", 1, draught: 2);

        Assert.Multiple(() =>
        {
            Assert.That(planner.Suggest(closedUntil, visit)?.Arrival, Is.EqualTo(At("2027-03-03 08:00")));
            Assert.That(planner.Suggest(closedUntil, visit with { RequestedArrival = At("2027-03-01 07:55") }), Is.Null);
        });
    }

    [Test]
    public void Suggestion_takes_the_lowest_code_of_equally_short_berths()
    {
        var twins = Seed with { Berths = [new("Z", 90, 9, false), new("Y", 90, 9, false), new("X", 95, 9, false)] };

        Assert.That(planner.Suggest(twins, Ship(draught: 2))?.BerthCode, Is.EqualTo("Y"));
    }

    [Test]
    public void A_suggested_plan_breaks_no_rule() =>
        Assert.That(planner.Check(Seed, Ship(), "B", At("2027-03-01 16:45")), Is.Empty);

    [TestCase(81.8, false)]
    [TestCase(81.9, true)]
    public void Berth_length_needs_a_tenth_to_spare(decimal length, bool broken) =>
        AssertBroken(ViolationCodes.BerthLength, broken, Ship(length: length, draught: 2), "B", "2027-03-01 08:00");

    [TestCase("A", false)]
    [TestCase("B", true)]
    public void Shore_power_is_needed_only_when_asked_for(string berth, bool broken) =>
        AssertBroken(ViolationCodes.BerthPower, broken, Ship(draught: 2, needsShorePower: true), berth, "2027-03-01 08:00");

    [TestCase("2027-03-01 05:00", 7, true)]
    [TestCase("2027-03-01 08:00", 0.5, false)]
    [TestCase("2027-03-01 08:00", 1, true)]
    public void Channel_depth_holds_through_both_transits(string arrival, double stay, bool broken) =>
        AssertBroken(ViolationCodes.ChannelDepth, broken, Ship(stayHours: stay), "C", arrival);

    [Test]
    public void Low_water_in_the_middle_of_a_transit_counts()
    {
        var slowRules = Seed with { Rules = [Rules with { Transit = TimeSpan.FromHours(14) }] };

        // Both ends of the inbound transit are near high water, the low water between them is not.
        var broken = planner.Check(slowRules, Ship(draught: 5.5m), "C", At("2027-03-02 07:15"));

        Assert.That(broken, Does.Contain(ViolationCodes.ChannelDepth));
    }

    [TestCase("A", false)]
    [TestCase("B", true)]
    public void Berth_depth_holds_through_low_water_during_the_stay(string berth, bool broken) =>
        AssertBroken(ViolationCodes.BerthDepth, broken, Ship(stayHours: 9), berth, "2027-03-01 08:00");

    [TestCase("2027-03-01 11:30", false)]
    [TestCase("2027-03-01 11:25", true)]
    [TestCase("2027-03-01 06:30", false)]
    [TestCase("2027-03-01 06:35", true)]
    public void Turnaround_separates_two_stays_at_one_berth(string arrival, bool broken)
    {
        var state = Seed with { PlannedStays = [Planned("C", "2027-03-01 08:00", 3)] };

        AssertBroken(ViolationCodes.BerthOccupied, broken, Ship(stayHours: 1, draught: 2), "C", arrival, state);
    }

    [TestCase("2027-03-01 09:00", 3.5, false)]
    [TestCase("2027-03-01 08:55", 3.5, true)]
    [TestCase("2027-03-01 09:00", 1.5, true)]
    public void Channel_takes_one_transit_at_a_time(string arrival, double stay, bool broken)
    {
        // The other ship passes from 07:00 to 08:00 and from 11:00 to 12:00.
        var state = Seed with { PlannedStays = [Planned("C", "2027-03-01 08:00", 3)] };

        AssertBroken(ViolationCodes.ChannelBusy, broken, Ship(stayHours: stay, draught: 2), "A", arrival, state);
    }

    [TestCase("2027-03-01 06:00", "2027-03-01 07:00", false)]
    [TestCase("2027-03-01 06:00", "2027-03-01 07:01", true)]
    [TestCase("2027-03-01 08:00", "2027-03-01 11:00", false)]
    [TestCase("2027-03-01 11:59", "2027-03-01 13:00", true)]
    public void Closures_stop_transits_but_not_stays(string from, string to, bool broken)
    {
        var state = Seed with { Closures = [new(At(from), At(to), "Dredging")] };

        AssertBroken(ViolationCodes.HarbourClosed, broken, Ship(draught: 2), "C", "2027-03-01 08:00", state);
    }

    [Test]
    public void Unknown_tide_hides_the_depth_rules_but_no_others()
    {
        var broken = planner.Check(Seed, Ship(length: 200, draught: 30, needsShorePower: true), "B", At("2027-03-01 01:00"));

        Assert.That(broken, Is.EquivalentTo(new[] { ViolationCodes.TideUnknown, ViolationCodes.BerthLength, ViolationCodes.BerthPower }));
    }

    [Test]
    public void Every_broken_rule_is_reported_once()
    {
        var state = Seed with
        {
            Closures = [new(At("2027-03-01 11:00"), At("2027-03-01 12:00"), "Dredging"), new(At("2027-03-01 11:30"), At("2027-03-01 13:00"), "Race")],
            PlannedStays = [Planned("B", "2027-03-01 12:00", 1), Planned("B", "2027-03-01 13:00", 1)],
        };

        var broken = planner.Check(state, Ship(length: 100, draught: 7, needsShorePower: true), "B", At("2027-03-01 12:00"));

        Assert.That(broken, Is.EquivalentTo(new[]
        {
            ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
            ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
        }));
    }

    [Test]
    public void A_ship_is_not_in_conflict_with_its_own_plan()
    {
        var visit = Ship(draught: 2);
        var state = Seed with { PlannedStays = [new(visit.CallId, "C", At("2027-03-01 08:00"), visit.Stay)] };

        Assert.That(planner.Check(state, visit, "C", At("2027-03-01 08:30")), Is.Empty);
    }

    [TestCase("2027-03-01 11:55", false)]
    [TestCase("2027-03-01 12:00", true)]
    public void The_rules_valid_at_the_arrival_are_in_force(string arrival, bool broken)
    {
        var state = Seed with { Rules = [Rules with { ValidFrom = At("2027-03-01 12:00"), ChannelDepth = 0 }, Rules] };

        AssertBroken(ViolationCodes.ChannelDepth, broken, Ship(draught: 3, stayHours: 0.5), "C", arrival, state);
    }

    [TestCase("2027-03-01 12:30", false)]
    [TestCase("2027-03-01 12:25", true)]
    public void Another_ship_passes_under_the_rules_of_its_own_arrival(string departure, bool broken)
    {
        // The other ship arrives at 14:00 under the new rules, so it is in the channel from 13:30 and not from 13:00.
        var state = Seed with
        {
            Rules = [Rules, Rules with { ValidFrom = At("2027-03-01 13:30"), Transit = TimeSpan.FromMinutes(35) }],
            PlannedStays = [Planned("C", "2027-03-01 14:00", 2)],
        };
        var arrival = At("2027-03-01 11:00");
        var visit = Ship(draught: 2) with { Stay = At(departure) - arrival };

        Assert.That(planner.Check(state, visit, "A", arrival).Contains(ViolationCodes.ChannelBusy), Is.EqualTo(!broken));
    }

    [Test]
    public void Absurd_ships_and_moments_get_an_answer()
    {
        var giant = Ship(length: decimal.MaxValue, draught: decimal.MaxValue) with { RequestedArrival = DateTimeOffset.MaxValue };

        Assert.Multiple(() =>
        {
            Assert.That(planner.Suggest(Seed, giant), Is.Null);
            Assert.That(planner.Check(Seed, giant, "C", DateTimeOffset.MinValue), Does.Contain(ViolationCodes.TideUnknown));
            Assert.That(planner.Check(Seed, giant, "C", At("2027-03-01 08:00")), Does.Contain(ViolationCodes.ChannelDepth));
        });
    }

    private void AssertBroken(string code, bool broken, Visit visit, string berth, string arrival, HarbourState? state = null) =>
        Assert.That(planner.Check(state ?? Seed, visit, berth, At(arrival)).Contains(code), Is.EqualTo(broken));
}
