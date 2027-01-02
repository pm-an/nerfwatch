using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class CheckTests
{
    private readonly VisitPlanner planner = new();

    [Test]
    public void Accepts_a_valid_plan() =>
        Assert.That(planner.Check(State, Visit("2027-03-01 10:00", 3), "B", At("2027-03-01 16:45")), Is.Empty);

    [TestCase("2027-03-01 01:20", 3, false)]
    [TestCase("2027-03-01 01:19", 3, true)]
    [TestCase("2027-03-03 23:35", 2, false)]
    [TestCase("2027-03-03 23:36", 2, true)]
    public void Needs_the_tide_for_both_transits(string arrival, int hours, bool isUnknown)
    {
        var broken = planner.Check(State, Visit(arrival, hours, draught: 1), "C", At(arrival));

        Assert.That(broken, isUnknown ? Is.EqualTo(new[] { ViolationCodes.TideUnknown }) : Is.Empty);
    }

    [Test]
    public void Does_not_judge_depth_when_the_tide_is_unknown() =>
        Assert.That(
            planner.Check(State, Visit("2027-05-01 10:00", 3, draught: 50), "A", At("2027-05-01 10:00")),
            Is.EqualTo(new[] { ViolationCodes.TideUnknown }));

    [TestCase(81.81, true)]
    [TestCase(81.82, false)]
    public void Needs_a_berth_a_tenth_longer_than_the_vessel(decimal length, bool fits)
    {
        var broken = planner.Check(State, Visit("2027-03-01 10:00", 3, draught: 4, length: length), "B", At("2027-03-01 16:45"));

        Assert.That(broken, fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.BerthLength }));
    }

    [TestCase("A", true)]
    [TestCase("B", false)]
    public void Gives_shore_power_to_a_vessel_that_needs_it(string berth, bool fits)
    {
        var broken = planner.Check(State, Visit("2027-03-01 10:00", 3, draught: 4, needsShorePower: true), berth, At("2027-03-01 16:45"));

        Assert.That(broken, fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.BerthPower }));
    }

    // The tide is 2.428 at 15:45, the lowest moment of the entry.
    [TestCase(6.428, true)]
    [TestCase(6.429, false)]
    public void Compares_the_channel_at_the_lowest_moment_of_a_transit(decimal draught, bool fits)
    {
        Assert.That(planner.TideHeight(State.Tides, At("2027-03-01 15:45")), Is.EqualTo(2.428m), "The case rests on this height.");

        var broken = planner.Check(State, Visit("2027-03-01 10:00", 2, draught), "A", At("2027-03-01 16:45"));

        Assert.That(broken, fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.ChannelDepth }));
    }

    // Low water of 0.8 falls inside the stay, far from both of its ends.
    [TestCase(5.5, true)]
    [TestCase(5.6, false)]
    public void Compares_the_berth_at_low_water_inside_the_stay(decimal draught, bool fits)
    {
        var broken = planner.Check(State, Visit("2027-03-01 08:00", 9, draught), "B", At("2027-03-01 08:00"));

        Assert.That(broken, fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.BerthDepth }));
    }

    [TestCase("2027-03-01 12:30", true)]
    [TestCase("2027-03-01 12:29", false)]
    public void Keeps_the_turnaround_after_another_stay(string arrival, bool fits)
    {
        var state = State with
        {
            PlannedStays = [Stay("A", "2027-03-01 08:00", 4)],
            Rules = [Rules with { Transit = TimeSpan.FromMinutes(10) }],
        };

        var broken = planner.Check(state, Visit(arrival, 3, draught: 3), "A", At(arrival));

        Assert.That(broken, fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.BerthOccupied }));
    }

    [TestCase("2027-03-01 10:00", true)]
    [TestCase("2027-03-01 09:55", false)]
    [TestCase("2027-03-01 14:00", true)]
    [TestCase("2027-03-01 13:55", false)]
    public void Lets_a_transit_start_the_moment_another_ends(string arrival, bool fits)
    {
        var state = State with { PlannedStays = [Stay("A", "2027-03-01 09:00", 3)] };

        var broken = planner.Check(state, Visit(arrival, 10, draught: 3), "C", At(arrival));

        Assert.That(broken, fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.ChannelBusy }));
    }

    [TestCase("2027-03-01 11:00", true)]
    [TestCase("2027-03-01 10:59", false)]
    [TestCase("2027-03-01 05:00", true)]
    [TestCase("2027-03-01 05:01", false)]
    public void Keeps_transits_out_of_a_closure(string arrival, bool fits)
    {
        var state = State with { Closures = [new(At("2027-03-01 09:00"), At("2027-03-01 10:00"), "Dredging")] };

        var broken = planner.Check(state, Visit(arrival, 3, draught: 3), "A", At(arrival));

        Assert.That(broken, fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.HarbourClosed }));
    }

    [Test]
    public void Allows_a_closure_during_the_stay()
    {
        var state = State with { Closures = [new(At("2027-03-01 09:00"), At("2027-03-01 10:00"), "Dredging")] };

        Assert.That(planner.Check(state, Visit("2027-03-01 08:00", 9), "A", At("2027-03-01 08:00")), Is.Empty);
    }

    [Test]
    public void Ignores_the_earlier_plan_of_the_same_ship()
    {
        var visit = Visit("2027-03-01 16:45", 3);
        var state = State with { PlannedStays = [new(visit.CallId, "B", visit.RequestedArrival, visit.Stay)] };

        Assert.That(planner.Check(state, visit, "B", visit.RequestedArrival), Is.Empty);
    }

    [Test]
    public void Reports_every_broken_rule_once()
    {
        var state = State with
        {
            PlannedStays = [Stay("B", "2027-03-01 12:00", 1), Stay("B", "2027-03-01 14:00", 1)],
            Closures = [new(At("2027-03-01 11:00"), At("2027-03-01 12:00"), "Dredging"), new(At("2027-03-01 11:30"), At("2027-03-01 12:30"), "Race")],
        };
        var visit = Visit("2027-03-01 12:30", 1, draught: 20, length: 200, needsShorePower: true);

        Assert.That(
            planner.Check(state, visit, "B", visit.RequestedArrival),
            Is.EquivalentTo(new[]
            {
                ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
                ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
            }));
    }

    [TestCase("2027-03-01 16:40", true)]
    [TestCase("2027-03-01 16:45", false)]
    public void Uses_the_rules_in_force_at_the_arrival(string arrival, bool fits)
    {
        var state = State with { Rules = [Rules, Rules with { ValidFrom = At("2027-03-01 16:45"), UnderKeelClearance = 9 }] };

        var broken = planner.Check(state, Visit(arrival, 2, draught: 5), "A", At(arrival));

        Assert.That(broken, fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.ChannelDepth }));
    }

    [Test]
    public void Uses_the_transit_of_another_ship_at_its_own_arrival()
    {
        var state = State with
        {
            Rules = [Rules, Rules with { ValidFrom = At("2027-03-01 12:00"), Transit = TimeSpan.FromMinutes(15) }],
            PlannedStays = [Stay("A", "2027-03-01 11:00", 4)],
        };

        // The other ship still leaves at the old, slower pace: until 16:00.
        Assert.That(
            planner.Check(state, Visit("2027-03-01 16:10", 2, draught: 3), "C", At("2027-03-01 16:10")),
            Is.EqualTo(new[] { ViolationCodes.ChannelBusy }));
        Assert.That(planner.Check(state, Visit("2027-03-01 16:15", 2, draught: 3), "C", At("2027-03-01 16:15")), Is.Empty);
    }

    [Test]
    public void Survives_times_and_sizes_at_the_edge_of_what_exists()
    {
        var giant = Visit("2027-03-01 10:00", 3, draught: decimal.MaxValue, length: decimal.MaxValue);

        Assert.That(planner.Check(State, giant, "A", DateTimeOffset.MaxValue), Does.Contain(ViolationCodes.TideUnknown));
        Assert.That(planner.Check(State, giant, "A", DateTimeOffset.MinValue), Does.Contain(ViolationCodes.BerthLength));
        Assert.That(planner.Check(State, giant, "A", At("2027-03-01 16:45")), Does.Contain(ViolationCodes.ChannelDepth));
    }
}
