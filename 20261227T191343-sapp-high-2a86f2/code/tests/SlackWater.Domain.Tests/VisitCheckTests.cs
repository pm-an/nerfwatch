using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class VisitCheckTests
{
    private readonly VisitPlanner planner = new();

    [Test]
    public void A_plan_within_every_rule_has_no_violations() =>
        Assert.That(Check(State, Ship("2027-03-01 08:00", 9), "A", "2027-03-01 08:00"), Is.Empty);

    [TestCase("2027-03-01 01:19", ViolationCodes.TideUnknown)]
    [TestCase("2027-03-01 01:20", null)]
    [TestCase("2027-03-04 00:35", null)]
    [TestCase("2027-03-04 00:36", ViolationCodes.TideUnknown)]
    public void Tide_points_must_cover_both_transits(string arrival, string? expected) =>
        Assert.That(Check(State, Barge(arrival, 1), "A", arrival), Is.EqualTo(Codes(expected)));

    [Test]
    public void Depth_is_not_judged_while_the_tide_is_unknown() =>
        Assert.That(Check(State, Ship("2027-04-01 00:00", 1, draught: 50), "A", "2027-04-01 00:00"), Is.EqualTo(Codes(ViolationCodes.TideUnknown)));

    [TestCase(81.8, null)]
    [TestCase(81.9, ViolationCodes.BerthLength)]
    public void A_berth_is_a_tenth_longer_than_the_ship(decimal length, string? expected)
    {
        var visit = Barge("2027-03-01 08:00", 2) with { VesselLength = length };
        Assert.That(Check(State, visit, "B", "2027-03-01 08:00"), Is.EqualTo(Codes(expected)));
    }

    [Test]
    public void A_ship_that_needs_power_gets_a_berth_with_power()
    {
        var visit = Barge("2027-03-01 08:00", 2) with { NeedsShorePower = true };
        Assert.That(Check(State, visit, "B", "2027-03-01 08:00"), Is.EqualTo(Codes(ViolationCodes.BerthPower)));
        Assert.That(Check(State, visit, "A", "2027-03-01 08:00"), Is.Empty);
    }

    // Both transits are around high water. The lowest tide of the two is 3.912 at 08:00, when the ship has just left.
    [TestCase(7.912, null)]
    [TestCase(7.913, ViolationCodes.ChannelDepth)]
    public void The_channel_is_deep_enough_to_the_millimetre_throughout_both_transits(decimal draught, string? expected)
    {
        var visit = Ship("2027-03-01 06:15", 0.75, draught: draught);
        Assert.That(Check(State, visit, "C", "2027-03-01 06:15"), Is.EqualTo(Codes(expected)));
    }

    // Berth B has 5.0 plus the low water of 0.8 at 12:45, less 0.3 clearance.
    [TestCase(5.5, null)]
    [TestCase(5.501, ViolationCodes.BerthDepth)]
    public void The_berth_is_deep_enough_at_low_water_during_the_stay(decimal draught, string? expected)
    {
        var visit = Ship("2027-03-01 08:00", 9, draught: draught);
        Assert.That(Check(State, visit, "B", "2027-03-01 08:00"), Is.EqualTo(Codes(expected)));
    }

    [TestCase("2027-03-01 12:30", null)]
    [TestCase("2027-03-01 12:29", ViolationCodes.BerthOccupied)]
    public void Stays_at_one_berth_are_apart_by_the_turnaround(string arrival, string? expected)
    {
        var other = Barge("2027-03-01 08:00", 4);
        var state = State.With(Stay(other, "A", "2027-03-01 08:00")) with { Rules = [Rules with { Transit = TimeSpan.FromMinutes(5) }] };
        Assert.That(Check(state, Barge(arrival, 4), "A", arrival), Is.EqualTo(Codes(expected)));
        Assert.That(Check(state, Barge(arrival, 4), "C", arrival), Is.Empty);
    }

    [TestCase("2027-03-01 09:00", null)]
    [TestCase("2027-03-01 08:59", ViolationCodes.ChannelBusy)]
    [TestCase("2027-03-01 11:00", ViolationCodes.ChannelBusy)]
    [TestCase("2027-03-01 14:00", null)]
    public void A_transit_may_start_the_moment_another_ends(string arrival, string? expected)
    {
        var state = State.With(Stay(Barge("2027-03-01 08:00", 4), "A", "2027-03-01 08:00"));
        Assert.That(Check(state, Barge(arrival, 1), "C", arrival), Is.EqualTo(Codes(expected)));
    }

    [TestCase("2027-03-01 05:00", "2027-03-01 07:00", null)]
    [TestCase("2027-03-01 05:00", "2027-03-01 07:01", ViolationCodes.HarbourClosed)]
    [TestCase("2027-03-01 08:00", "2027-03-01 12:00", null)]
    [TestCase("2027-03-01 12:59", "2027-03-01 13:30", ViolationCodes.HarbourClosed)]
    [TestCase("2027-03-01 13:00", "2027-03-01 13:30", null)]
    public void Only_transits_are_stopped_by_a_closure(string from, string to, string? expected) =>
        Assert.That(Check(State.Closed(from, to), Barge("2027-03-01 08:00", 4), "A", "2027-03-01 08:00"), Is.EqualTo(Codes(expected)));

    [Test]
    public void A_ship_does_not_conflict_with_its_own_earlier_plan()
    {
        var visit = Barge("2027-03-01 08:00", 4);
        Assert.That(Check(State.With(Stay(visit, "A", "2027-03-01 08:00")), visit, "A", "2027-03-01 08:30"), Is.Empty);
    }

    [Test]
    public void Every_ship_uses_the_rules_valid_at_its_own_arrival()
    {
        var later = Rules with { ValidFrom = At("2027-03-01 12:00"), Transit = TimeSpan.FromMinutes(120) };
        var other = Barge("2027-03-01 12:00", 4);
        var state = State.With(Stay(other, "A", "2027-03-01 12:00")) with { Rules = [later, Rules] };

        Assert.That(Check(state, Barge("2027-03-01 08:00", 1), "C", "2027-03-01 08:00"), Is.Empty, "leaves before 10:00");
        Assert.That(
            Check(state, Barge("2027-03-01 08:00", 1.5), "C", "2027-03-01 08:00"),
            Is.EqualTo(Codes(ViolationCodes.ChannelBusy)),
            "the other ship enters from 10:00");
    }

    [Test]
    public void All_broken_rules_are_reported_once()
    {
        var other = Barge("2027-03-01 12:00", 4);
        var state = State.With(Stay(other, "B", "2027-03-01 12:00")).Closed("2027-03-01 11:00", "2027-03-01 18:00");
        var visit = Ship("2027-03-01 12:00", 4, length: 100, draught: 9, power: true);
        Assert.That(Check(state, visit, "B", "2027-03-01 12:00"), Is.EquivalentTo(new[]
        {
            ViolationCodes.BerthLength,
            ViolationCodes.BerthPower,
            ViolationCodes.ChannelDepth,
            ViolationCodes.BerthDepth,
            ViolationCodes.BerthOccupied,
            ViolationCodes.ChannelBusy,
            ViolationCodes.HarbourClosed,
        }));
    }

    [Test]
    public void Absurd_ships_and_times_break_rules_but_nothing_else()
    {
        var visit = new Visit(Guid.NewGuid(), decimal.MaxValue, decimal.MaxValue, false, DateTimeOffset.MaxValue, TimeSpan.FromDays(14));
        Assert.That(planner.Check(State, visit, "A", DateTimeOffset.MaxValue), Is.EquivalentTo(new[] { ViolationCodes.TideUnknown, ViolationCodes.BerthLength }));
        Assert.That(planner.Check(State, visit, "A", DateTimeOffset.MinValue), Does.Contain(ViolationCodes.TideUnknown));
        Assert.That(planner.Suggest(State, visit), Is.Null);
    }

    [Test]
    public void An_unknown_berth_is_a_mistake_of_the_caller() =>
        Assert.That(() => Check(State, Barge("2027-03-01 08:00", 1), "X", "2027-03-01 08:00"), Throws.ArgumentException);

    private static string[] Codes(string? code) => code is null ? [] : [code];

    private IReadOnlyList<string> Check(HarbourState state, Visit visit, string berth, string arrival) =>
        planner.Check(state, visit, berth, At(arrival));
}
