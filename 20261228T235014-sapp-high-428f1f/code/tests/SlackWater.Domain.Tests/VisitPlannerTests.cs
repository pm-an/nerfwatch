using static SlackWater.Domain.Tests.Harbours;

namespace SlackWater.Domain.Tests;

public sealed class VisitPlannerTests
{
    private readonly VisitPlanner planner = new();

    [TestCase("2027-03-01 06:30", 4.4)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    [TestCase("2027-03-01 00:20", 0.6)]
    [TestCase("2027-03-04 02:35", 0.9)]
    public void The_tide_follows_a_cosine_between_two_points(string at, decimal expected) =>
        Assert.That(planner.TideHeight(Seed.Tides, At(at)), Is.EqualTo(expected));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void The_tide_is_unknown_outside_the_points(string at) =>
        Assert.That(planner.TideHeight(Seed.Tides, At(at)), Is.Null);

    [Test]
    public void The_tide_is_unknown_without_points() =>
        Assert.That(planner.TideHeight([], At("2027-03-01 00:00")), Is.Null);

    [TestCase("2027-03-01 10:00", 3, "B", "2027-03-01 16:45")]
    [TestCase("2027-03-01 08:00", 9, "A", "2027-03-01 08:00")]
    public void The_worked_examples_get_their_slot(string requested, double hours, string berth, string arrival) =>
        Assert.That(planner.Suggest(Seed, Ship(requested, hours)), Is.EqualTo(new Slot(berth, At(arrival))));

    [Test]
    public void A_stay_too_long_for_one_high_water_and_too_short_for_the_next_gets_none() =>
        Assert.That(planner.Suggest(Seed, Ship(hours: 5)), Is.Null);

    [Test]
    public void The_shortest_berth_wins_and_then_the_lowest_code()
    {
        var harbour = AlwaysDeep() with
        {
            Berths = [new("D", 100m, 9m, true), new("C", 100m, 9m, true), new("A", 120m, 9m, true)],
        };

        Assert.That(planner.Suggest(harbour, Ship())?.BerthCode, Is.EqualTo("C"));
    }

    [Test]
    public void The_last_arrival_tried_is_48_hours_after_the_request()
    {
        var ship = Ship("2027-03-01 10:00");
        HarbourState ClosedUntil(string time) =>
            AlwaysDeep() with { Closures = [new(At("2027-02-01 00:00"), At(time), "Ice")] };

        Assert.That(planner.Suggest(ClosedUntil("2027-03-03 09:00"), ship)?.Arrival, Is.EqualTo(At("2027-03-03 10:00")));
        Assert.That(planner.Suggest(ClosedUntil("2027-03-03 09:01"), ship), Is.Null);
    }

    [Test]
    public void All_broken_rules_are_reported()
    {
        var harbour = Seed with
        {
            PlannedStays = [Stay("B", "2027-03-01 12:00", 1)],
            Closures = [new(At("2027-03-01 11:30"), At("2027-03-01 11:40"), "Dredging")],
        };

        var broken = planner.Check(harbour, Ship(length: 100, needsShorePower: true), "B", At("2027-03-01 12:00"));

        Assert.That(broken, Is.EquivalentTo((string[])
        [
            ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
            ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
        ]));
    }

    [Test]
    public void Depth_is_not_judged_while_the_tide_is_unknown() => Assert.That(
        planner.Check(Seed, Ship(draught: 50), "A", At("2027-03-01 01:19")),
        Is.EqualTo((string[])[ViolationCodes.TideUnknown]));

    [TestCase(81.8, true)]
    [TestCase(81.9, false)]
    public void A_berth_is_at_least_a_tenth_longer_than_the_ship(double length, bool fits) => Assert.That(
        planner.Check(AlwaysDeep(), Ship(length: (decimal)length), "B", At("2027-03-01 12:00")), fits ? Is.Empty : Is.Not.Empty);

    [TestCase(6.562, true)]
    [TestCase(6.563, false)]
    public void The_channel_is_deep_enough_to_the_millimetre_until_the_transit_ends(double draught, bool deepEnough)
    {
        var broken = planner.Check(Seed, Ship(draught: (decimal)draught, hours: 1), "C", At("2027-03-01 07:40"));

        Assert.That(broken, deepEnough ? Is.Empty : Is.EqualTo((string[])[ViolationCodes.ChannelDepth]));
    }

    [Test]
    public void Low_water_in_the_middle_of_a_stay_counts() => Assert.That(
        planner.Check(Seed, Ship(hours: 9), "B", At("2027-03-01 08:00")), Is.EqualTo((string[])[ViolationCodes.BerthDepth]));

    [TestCase("2027-03-01 08:30", 3, true)]
    [TestCase("2027-03-01 08:31", 3, false)]
    [TestCase("2027-03-01 20:30", 3, true)]
    [TestCase("2027-03-01 20:29", 3, false)]
    public void The_turnaround_separates_stays_at_one_berth(string arrival, double hours, bool isFree)
    {
        var harbour = AlwaysDeep(Stay("A", "2027-03-01 12:00", 8)) with { Rules = [Rules with { Transit = TimeSpan.FromMinutes(5) }] };

        var broken = planner.Check(harbour, Ship(hours: hours), "A", At(arrival));

        Assert.That(broken, isFree ? Is.Empty : Is.EqualTo((string[])[ViolationCodes.BerthOccupied]));
    }

    [TestCase("2027-03-01 13:00", true)]
    [TestCase("2027-03-01 12:59", false)]
    public void A_transit_may_start_the_moment_another_ends(string arrival, bool isFree)
    {
        var broken = planner.Check(AlwaysDeep(Stay("A", "2027-03-01 12:00", 8)), Ship(), "B", At(arrival));

        Assert.That(broken, isFree ? Is.Empty : Is.EqualTo((string[])[ViolationCodes.ChannelBusy]));
    }

    [Test]
    public void Another_ship_keeps_the_rules_of_its_own_arrival()
    {
        var longTransits = Rules with { ValidFrom = At("2027-03-01 13:00"), Transit = TimeSpan.FromHours(2) };
        var harbour = AlwaysDeep(Stay("A", "2027-03-01 12:00", 8)) with { Rules = [longTransits, Rules] };

        Assert.Multiple(() =>
        {
            Assert.That(planner.Check(harbour, Ship(), "B", At("2027-03-01 14:00")), Is.Empty);
            Assert.That(
                planner.Check(harbour, Ship(), "B", At("2027-03-01 13:59")), Is.EqualTo((string[])[ViolationCodes.ChannelBusy]));
        });
    }

    [Test]
    public void The_first_rules_also_count_before_they_start() =>
        Assert.That(planner.Check(AlwaysDeep() with { Rules = [Rules with { ValidFrom = At("2028-01-01 00:00") }] }, Ship(), "B", At("2027-03-01 12:00")), Is.Empty);

    [Test]
    public void A_ship_is_not_in_conflict_with_its_own_plan()
    {
        var ship = Ship();
        var planned = new PlannedStay(ship.CallId, "B", At("2027-03-01 16:45"), ship.Stay);

        Assert.That(planner.Check(Seed with { PlannedStays = [planned] }, ship, "B", At("2027-03-01 16:50")), Is.Empty);
    }

    [TestCase("2027-03-01 10:00", "2027-03-01 11:00", true)]
    [TestCase("2027-03-01 10:00", "2027-03-01 11:01", false)]
    [TestCase("2027-03-01 12:00", "2027-03-01 15:00", true)]
    [TestCase("2027-03-01 15:59", "2027-03-01 18:00", false)]
    [TestCase("2027-03-01 16:00", "2027-03-01 18:00", true)]
    public void A_closure_stops_transits_but_not_stays(string from, string to, bool isOpen)
    {
        var harbour = AlwaysDeep() with { Closures = [new(At(from), At(to), "Dredging")] };

        var broken = planner.Check(harbour, Ship(), "B", At("2027-03-01 12:00"));

        Assert.That(broken, isOpen ? Is.Empty : Is.EqualTo((string[])[ViolationCodes.HarbourClosed]));
    }

    [Test]
    public void Ships_beyond_any_size_or_date_are_refused_without_an_error()
    {
        var ship = Ship(length: decimal.MaxValue, draught: decimal.MaxValue) with { RequestedArrival = DateTimeOffset.MaxValue };

        Assert.That(planner.Suggest(Seed, ship), Is.Null);
        Assert.That(
            planner.Check(Seed, ship, "A", At("2027-03-01 12:00")),
            Is.EqualTo((string[])[ViolationCodes.BerthLength, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth]));
    }

    [Test]
    public void An_unknown_berth_is_a_mistake_of_the_caller() =>
        Assert.That(() => planner.Check(Seed, Ship(), "Z", At("2027-03-01 12:00")), Throws.ArgumentException);
}
