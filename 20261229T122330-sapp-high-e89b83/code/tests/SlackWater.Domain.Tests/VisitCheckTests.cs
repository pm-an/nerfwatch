using static SlackWater.Domain.Tests.Seed;

namespace SlackWater.Domain.Tests;

public sealed class VisitCheckTests
{
    private const string Noon = "2027-03-01 12:00";

    private readonly VisitPlanner _planner = new();

    [Test]
    public void A_shallow_ship_may_come_at_any_time() => Assert.That(Check(ShallowShip(Noon), "A", Noon), Is.Empty);

    [TestCase("2027-03-01 01:19", 3, ExpectedResult = new[] { ViolationCodes.TideUnknown })]
    [TestCase("2027-03-01 01:20", 3, ExpectedResult = new string[0])]
    [TestCase("2027-03-03 22:35", 3, ExpectedResult = new string[0])]
    [TestCase("2027-03-03 22:36", 3, ExpectedResult = new[] { ViolationCodes.TideUnknown })]
    public IReadOnlyList<string> The_tide_covers_both_transits(string arrival, int hours) =>
        Check(ShallowShip(arrival, hours), "A", arrival);

    [Test]
    public void Without_a_tide_only_the_depth_rules_are_skipped()
    {
        var visit = ShallowShip("2028-01-01 00:00") with { VesselLength = 200, NeedsShorePower = true, Draught = 20 };

        Assert.That(
            Check(visit, "B", "2028-01-01 00:00"),
            Is.EquivalentTo(new[] { ViolationCodes.TideUnknown, ViolationCodes.BerthLength, ViolationCodes.BerthPower }));
    }

    [TestCase(81, true)]
    [TestCase(82, false)]
    public void A_berth_is_a_tenth_longer_than_the_ship(int length, bool fits)
    {
        var broken = Check(ShallowShip(Noon) with { VesselLength = length }, "B", Noon);

        Assert.That(broken, fits ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.BerthLength }));
    }

    [Test]
    public void A_ship_that_needs_power_gets_a_berth_that_has_it()
    {
        var visit = ShallowShip(Noon) with { NeedsShorePower = true };

        Assert.That(Check(visit, "B", Noon), Is.EqualTo(new[] { ViolationCodes.BerthPower }));
        Assert.That(Check(visit, "A", Noon), Is.Empty);
    }

    [Test]
    public void The_channel_is_deep_enough_from_the_first_to_the_last_minute_of_a_transit()
    {
        // The tide rises from 03:35, so the first minute of the transit is the shallowest: 5.0 + tide - 1.0 carries the draught.
        var incoming = ShallowShip("2027-03-01 04:35", 1) with { Draught = _planner.TideHeight(Harbour.Tides, At("2027-03-01 03:35"))!.Value + 4.0m };
        var tooDeep = incoming with { Draught = incoming.Draught + 0.001m };

        Assert.That(Check(incoming, "C", "2027-03-01 04:35"), Is.Empty);
        Assert.That(Check(tooDeep, "C", "2027-03-01 04:35"), Is.EqualTo(new[] { ViolationCodes.ChannelDepth }));
    }

    [Test]
    public void A_ship_at_the_berth_stays_afloat_at_low_water()
    {
        // Low water of 0.8 at 12:45 leaves 5.0 + 0.8 - 0.3 at berth B.
        var visit = ShallowShip("2027-03-01 08:00", 9);

        Assert.That(Check(visit with { Draught = 5.5m }, "B", "2027-03-01 08:00"), Is.Empty);
        Assert.That(Check(visit with { Draught = 5.501m }, "B", "2027-03-01 08:00"), Is.EqualTo(new[] { ViolationCodes.BerthDepth }));
    }

    [TestCase("2027-03-01 15:29", false)]
    [TestCase("2027-03-01 15:30", true)]
    public void The_turnaround_separates_two_stays_at_one_berth(string arrival, bool isFree)
    {
        var harbour = Harbour with
        {
            Rules = [Rules with { Transit = TimeSpan.FromMinutes(10) }],
            PlannedStays = [ShallowShip(Noon).At("A", Noon)],
        };

        var broken = _planner.Check(harbour, ShallowShip(arrival), "A", At(arrival));

        Assert.That(broken, isFree ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.BerthOccupied }));
    }

    [TestCase("2027-03-01 12:59", false)]
    [TestCase("2027-03-01 13:00", true)]
    [TestCase("2027-03-01 11:00", true)]
    [TestCase("2027-03-01 11:01", false)]
    [TestCase("2027-03-01 15:30", false)]
    [TestCase("2027-03-01 17:00", true)]
    public void The_channel_takes_one_transit_at_a_time(string arrival, bool isFree)
    {
        var harbour = Harbour with { PlannedStays = [ShallowShip(Noon).At("A", Noon)] };

        var broken = _planner.Check(harbour, ShallowShip(arrival, 9), "C", At(arrival));

        Assert.That(broken, isFree ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.ChannelBusy }));
    }

    [TestCase("2027-03-01 10:00", "2027-03-01 11:00", true)]
    [TestCase("2027-03-01 10:00", "2027-03-01 11:01", false)]
    [TestCase("2027-03-01 12:00", "2027-03-01 15:00", true)]
    [TestCase("2027-03-01 15:59", "2027-03-01 20:00", false)]
    [TestCase("2027-03-01 16:00", "2027-03-01 20:00", true)]
    public void A_closure_stops_transits_but_not_a_ship_at_its_berth(string from, string to, bool isAllowed)
    {
        var harbour = Harbour with { Closures = [new(At(from), At(to), "Dredging")] };

        var broken = _planner.Check(harbour, ShallowShip(Noon), "A", At(Noon));

        Assert.That(broken, isAllowed ? Is.Empty : Is.EqualTo(new[] { ViolationCodes.HarbourClosed }));
    }

    [Test]
    public void A_ship_is_not_in_conflict_with_its_own_earlier_plan()
    {
        var visit = ShallowShip(Noon);
        var harbour = Harbour with { PlannedStays = [visit.At("A", Noon)] };

        Assert.That(_planner.Check(harbour, visit, "A", At("2027-03-01 12:30")), Is.Empty);
    }

    [Test]
    public void Every_ship_follows_the_rules_valid_at_its_own_arrival()
    {
        // From 14:00 a transit takes 3 hours: the later ship is in the channel from 12:00, the earlier one until 12:00.
        var harbour = Harbour with
        {
            Rules = [Rules with { ValidFrom = At("2027-03-01 14:00"), Transit = TimeSpan.FromHours(3) }, Rules],
            PlannedStays = [ShallowShip(Noon).At("A", Noon)],
        };
        var later = ShallowShip("2027-03-01 19:00", 1);

        Assert.That(_planner.Check(harbour, later, "C", At("2027-03-01 19:00")), Is.Empty);
        Assert.That(_planner.Check(harbour, later, "C", At("2027-03-01 18:59")), Is.EqualTo(new[] { ViolationCodes.ChannelBusy }));
    }

    [Test]
    public void Every_broken_rule_is_reported()
    {
        var visit = new Visit(Guid.NewGuid(), 100, 9.0m, true, At(Noon), TimeSpan.FromHours(3));
        var harbour = Harbour with
        {
            PlannedStays = [ShallowShip(Noon).At("B", Noon)],
            Closures = [new(At("2027-03-01 11:00"), At(Noon), "Dredging")],
        };

        Assert.That(_planner.Check(harbour, visit, "B", At(Noon)), Is.EquivalentTo(new[]
        {
            ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
            ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
        }));
    }

    [Test]
    public void Absurd_ships_and_times_break_rules_instead_of_the_planner()
    {
        var visit = ShallowShip(Noon) with { VesselLength = decimal.MaxValue, Draught = decimal.MaxValue };

        Assert.That(
            Check(visit, "A", Noon),
            Is.EquivalentTo(new[] { ViolationCodes.BerthLength, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth }));
        foreach (var arrival in new[] { DateTimeOffset.MinValue, DateTimeOffset.MaxValue })
        {
            Assert.That(_planner.Check(Harbour, ShallowShip(Noon), "A", arrival), Is.EqualTo(new[] { ViolationCodes.TideUnknown }));
        }
    }

    [Test]
    public void An_unknown_berth_is_a_mistake_of_the_caller() =>
        Assert.That(() => Check(ShallowShip(Noon), "Z", Noon), Throws.ArgumentException);

    private IReadOnlyList<string> Check(Visit visit, string berth, string arrival) =>
        _planner.Check(Harbour, visit, berth, At(arrival));
}
