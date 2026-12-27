namespace SlackWater.Domain.Tests;

public sealed class VisitPlannerTests
{
    private readonly VisitPlanner planner = new();

    [TestCase("2027-03-01 06:30", 4.400)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    [TestCase("2027-03-01 00:20", 0.6)]
    [TestCase("2027-03-04 02:35", 0.9)]
    public void Tide_follows_half_a_cosine_between_points(string at, decimal height) =>
        Assert.That(planner.TideHeight(Seed.Harbour.Tides, Seed.At(at)), Is.EqualTo(height));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void Tide_is_unknown_outside_the_points(string at) =>
        Assert.That(planner.TideHeight(Seed.Harbour.Tides, Seed.At(at)), Is.Null);

    [Test]
    public void Tide_points_may_come_in_any_order()
    {
        TidePoint[] reversed = [.. Seed.Harbour.Tides.Reverse()];

        Assert.That(planner.TideHeight(reversed, Seed.At("2027-03-01 08:00")), Is.EqualTo(3.912m));
        Assert.That(planner.TideHeight([], Seed.At("2027-03-01 08:00")), Is.Null);
    }

    [TestCase("2027-03-01 10:00", 3, "2027-03-01 16:45", "B")]
    [TestCase("2027-03-01 08:00", 9, "2027-03-01 08:00", "A")]
    public void Suggestion_matches_the_worked_examples(string requested, int hours, string arrival, string berth) =>
        Assert.That(planner.Suggest(Seed.Harbour, Seed.Ship(requested, hours)), Is.EqualTo(new Slot(berth, Seed.At(arrival))));

    [Test]
    public void No_suggestion_when_the_stay_spans_no_high_water() =>
        Assert.That(planner.Suggest(Seed.Harbour, Seed.Ship("2027-03-01 10:00", 5)), Is.Null);

    [Test]
    public void The_last_arrival_to_try_is_48_hours_after_the_request()
    {
        // Closed until the ship can just pass inbound for an arrival at exactly 48 hours.
        var visit = Seed.Ship("2027-03-01 07:00", 1);
        var closedUntil = new Closure(Seed.At("2027-03-01 00:00"), Seed.At("2027-03-03 06:00"), "Dredging");

        var inTime = planner.Suggest(Seed.Harbour with { Closures = [closedUntil] }, visit);
        var tooLate = planner.Suggest(
            Seed.Harbour with { Closures = [closedUntil with { To = closedUntil.To.AddMinutes(1) }] }, visit);

        Assert.That(inTime?.Arrival, Is.EqualTo(Seed.At("2027-03-03 07:00")));
        Assert.That(tooLate, Is.Null);
    }

    [Test]
    public void Equal_berths_are_taken_by_code()
    {
        var berths = new[] { new Berth("Z", 90m, 9m, false), new Berth("M", 90m, 9m, false), new Berth("A", 100m, 9m, false) };

        var slot = planner.Suggest(Seed.Harbour with { Berths = berths }, Seed.Ship("2027-03-01 06:00"));

        Assert.That(slot?.BerthCode, Is.EqualTo("M"));
    }

    [TestCase(81.8, false)]
    [TestCase(81.9, true)]
    public void A_berth_is_a_tenth_longer_than_the_ship(decimal length, bool broken) =>
        AssertBroken(ViolationCodes.BerthLength, broken, Seed.Ship() with { VesselLength = length }, "B", "2027-03-01 17:00");

    [TestCase("B", true)]
    [TestCase("A", false)]
    public void Shore_power_is_needed_only_by_ships_that_ask_for_it(string berth, bool broken)
    {
        AssertBroken(ViolationCodes.BerthPower, broken, Seed.Ship() with { NeedsShorePower = true }, berth, "2027-03-01 17:00");
        AssertBroken(ViolationCodes.BerthPower, false, Seed.Ship(), berth, "2027-03-01 17:00");
    }

    [TestCase("2027-03-01 16:45", false)]
    [TestCase("2027-03-01 16:40", true)]
    public void The_channel_is_deep_enough_from_the_start_of_the_inbound_transit(string arrival, bool broken) =>
        AssertBroken(ViolationCodes.ChannelDepth, broken, Seed.Ship(), "B", arrival);

    [Test]
    public void The_channel_is_deep_enough_until_the_end_of_the_outbound_transit()
    {
        // The tide falls below 2.4 m a few minutes before 22:00.
        AssertBroken(ViolationCodes.ChannelDepth, false, Seed.Ship(hours: 3.75), "A", "2027-03-01 17:00");
        AssertBroken(ViolationCodes.ChannelDepth, true, Seed.Ship(hours: 4.25), "A", "2027-03-01 17:00");
    }

    [Test]
    public void Low_water_during_a_transit_counts_even_when_both_ends_are_deep()
    {
        var slow = Seed.Rules with { Transit = TimeSpan.FromHours(12) };
        var harbour = Seed.Harbour with { Rules = [slow] };

        Assert.That(
            planner.Check(harbour, Seed.Ship(hours: 1), "C", Seed.At("2027-03-01 18:55")),
            Does.Contain(ViolationCodes.ChannelDepth));
    }

    [Test]
    public void The_berth_is_deep_enough_at_low_water_during_the_stay()
    {
        var overnight = Seed.Ship(hours: 12);
        AssertBroken(ViolationCodes.BerthDepth, true, overnight, "B", "2027-03-01 18:55");
        AssertBroken(ViolationCodes.BerthDepth, false, overnight, "A", "2027-03-01 18:55");
    }

    [Test]
    public void Heights_are_compared_in_whole_millimetres()
    {
        // 1.0 m clearance and 5.0 m channel: the tide of 2.562 m at 09:40 carries exactly 6.562 m.
        var visit = Seed.Ship(hours: 0.5) with { Draught = 6.562m };
        AssertBroken(ViolationCodes.ChannelDepth, false, visit, "C", "2027-03-01 08:10");
        AssertBroken(ViolationCodes.ChannelDepth, true, visit with { Draught = 6.563m }, "C", "2027-03-01 08:10");
    }

    [TestCase("2027-03-01 01:20", false)]
    [TestCase("2027-03-01 01:19", true)]
    public void The_tide_covers_the_visit_from_its_first_transit(string arrival, bool broken) =>
        AssertBroken(ViolationCodes.TideUnknown, broken, Seed.Ship() with { Draught = 1m }, "B", arrival);

    [TestCase("2027-03-03 22:35", false)]
    [TestCase("2027-03-03 22:36", true)]
    public void The_tide_covers_the_visit_to_its_last_transit(string arrival, bool broken) =>
        AssertBroken(ViolationCodes.TideUnknown, broken, Seed.Ship() with { Draught = 1m }, "B", arrival);

    [Test]
    public void Without_a_known_tide_depth_is_not_judged() =>
        Assert.That(
            planner.Check(Seed.Harbour, Seed.Ship() with { Draught = 30m, VesselLength = 500m }, "B", Seed.At("2027-04-01 00:00")),
            Is.EqualTo([ViolationCodes.TideUnknown, ViolationCodes.BerthLength]));

    [TestCase("2027-03-01 18:30", false)]
    [TestCase("2027-03-01 18:29", true)]
    [TestCase("2027-03-01 13:30", false)]
    [TestCase("2027-03-01 13:31", true)]
    public void Stays_at_one_berth_keep_the_turnaround_apart(string arrival, bool broken)
    {
        // The other ship is at the berth from 17:00 to 18:00; this one stays three hours.
        var harbour = Seed.Harbour with { PlannedStays = [Seed.Stay("A", "2027-03-01 17:00", 1)] };

        Assert.That(
            planner.Check(harbour, Seed.Ship(), "A", Seed.At(arrival)).Contains(ViolationCodes.BerthOccupied),
            Is.EqualTo(broken));
        Assert.That(
            planner.Check(harbour, Seed.Ship(), "C", Seed.At(arrival)),
            Does.Not.Contain(ViolationCodes.BerthOccupied));
    }

    [TestCase("2027-03-01 18:00", false)]
    [TestCase("2027-03-01 17:59", true)]
    [TestCase("2027-03-01 16:01", true)]
    [TestCase("2027-03-01 16:00", false)]
    public void A_transit_may_start_the_moment_another_ends(string arrival, bool broken)
    {
        // The other ship is in the channel from 16:00 to 17:00 and again two days later.
        var harbour = Seed.Harbour with { PlannedStays = [Seed.Stay("A", "2027-03-01 17:00", 48)] };

        Assert.That(
            planner.Check(harbour, Seed.Ship(hours: 2), "C", Seed.At(arrival)).Contains(ViolationCodes.ChannelBusy),
            Is.EqualTo(broken));
    }

    [TestCase("2027-03-01 14:00", "2027-03-01 16:00", false)]
    [TestCase("2027-03-01 14:00", "2027-03-01 16:01", true)]
    [TestCase("2027-03-01 17:00", "2027-03-01 20:00", false)]
    [TestCase("2027-03-01 17:00", "2027-03-01 20:01", true)]
    [TestCase("2027-03-01 21:00", "2027-03-01 23:00", false)]
    public void Only_a_closure_during_a_transit_matters(string from, string to, bool broken)
    {
        var harbour = Seed.Harbour with { Closures = [new Closure(Seed.At(from), Seed.At(to), "Dredging")] };

        Assert.That(
            planner.Check(harbour, Seed.Ship(), "B", Seed.At("2027-03-01 17:00")),
            Is.EqualTo(broken ? [ViolationCodes.HarbourClosed] : Array.Empty<string>()));
    }

    [Test]
    public void A_ship_does_not_block_itself()
    {
        var visit = Seed.Ship();
        var own = new PlannedStay(visit.CallId, "B", Seed.At("2027-03-01 16:45"), visit.Stay);

        Assert.That(
            planner.Check(Seed.Harbour with { PlannedStays = [own] }, visit, "B", Seed.At("2027-03-01 17:00")), Is.Empty);
    }

    [Test]
    public void The_rules_in_force_are_those_at_the_planned_arrival_of_each_ship()
    {
        var quick = Seed.Rules with { ValidFrom = Seed.At("2027-03-01 17:30"), Transit = TimeSpan.FromMinutes(15) };
        var harbour = Seed.Harbour with
        {
            Rules = [quick, Seed.Rules],
            PlannedStays = [Seed.Stay("A", "2027-03-01 17:00", 48)],
        };

        // The other ship still needs from 16:00 to 17:00; this one only the quarter before it arrives.
        Assert.That(planner.Check(harbour, Seed.Ship(hours: 1), "C", Seed.At("2027-03-01 17:30")), Is.Empty);
        Assert.That(
            planner.Check(harbour, Seed.Ship(hours: 1), "C", Seed.At("2027-03-01 17:29")),
            Is.EqualTo([ViolationCodes.ChannelBusy]));
    }

    [Test]
    public void Extreme_sizes_and_times_break_rules_instead_of_the_planner()
    {
        var giant = Seed.Ship() with { VesselLength = decimal.MaxValue, Draught = decimal.MaxValue };
        Assert.That(
            planner.Check(Seed.Harbour, giant, "B", Seed.At("2027-03-01 17:00")),
            Is.EqualTo([ViolationCodes.BerthLength, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth]));

        foreach (var moment in new[] { DateTimeOffset.MinValue, DateTimeOffset.MaxValue })
        {
            var visit = Seed.Ship() with { RequestedArrival = moment };
            Assert.That(planner.Check(Seed.Harbour, visit, "B", moment), Is.EqualTo([ViolationCodes.TideUnknown]));
            Assert.That(planner.Suggest(Seed.Harbour, visit), Is.Null);
        }
    }

    private void AssertBroken(string code, bool broken, Visit visit, string berth, string arrival) =>
        Assert.That(planner.Check(Seed.Harbour, visit, berth, Seed.At(arrival)).Contains(code), Is.EqualTo(broken));
}
