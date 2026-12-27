using NUnit.Framework;
using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class CheckTests
{
    private readonly VisitPlanner _planner = new();

    private IReadOnlyList<string> Check(HarbourState state, Visit visit, string berth, string arrival) =>
        _planner.Check(state, visit, berth, At(arrival));

    [Test]
    public void A_fitting_plan_breaks_nothing() =>
        Assert.That(Check(State(), Visit("2027-03-01 16:45", 3), "B", "2027-03-01 16:45"), Is.Empty);

    [Test]
    public void Every_broken_rule_is_reported_once()
    {
        var other = Stay("B", "2027-03-01 12:00", 3);
        var state = State(other) with { Closures = [new(At("2027-03-01 11:00"), At("2027-03-01 17:00"), "works")] };
        var visit = Visit("2027-03-01 12:00", 3, length: 100, draught: 6.4m, power: true);

        Assert.That(Check(state, visit, "B", "2027-03-01 12:00"), Is.EquivalentTo(new[]
        {
            ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
            ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
        }));
    }

    [Test]
    public void Depth_is_not_judged_when_the_tide_is_unknown() =>
        Assert.That(
            Check(State(), Visit("2027-03-05 10:00", 3, draught: 20), "B", "2027-03-05 10:00"),
            Is.EqualTo(new[] { ViolationCodes.TideUnknown }));

    [TestCase(81.8, false)]
    [TestCase(81.9, true)]
    public void The_berth_is_a_tenth_longer_than_the_vessel(double length, bool tooShort) =>
        Assert.That(
            Check(State(), Visit("2027-03-01 06:00", 1, (decimal)length, draught: 3), "B", "2027-03-01 06:00"),
            Has.Exactly(tooShort ? 1 : 0).EqualTo(ViolationCodes.BerthLength));

    [Test]
    public void Absurd_sizes_are_broken_rules_and_not_an_overflow() =>
        Assert.That(
            Check(State(), Visit("2027-03-01 06:00", 1, decimal.MaxValue, decimal.MaxValue), "C", "2027-03-01 06:00"),
            Is.EquivalentTo(new[] { ViolationCodes.BerthLength, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth }));

    [TestCase("2027-03-01 08:00", false)]
    [TestCase("2027-03-01 07:55", true)]
    [TestCase("2027-03-01 04:00", false)]
    [TestCase("2027-03-01 04:05", true)]
    public void A_transit_may_start_the_moment_another_ends(string arrival, bool busy) =>
        // The other ship is inbound from 06:00 to 07:00; ours leaves an hour after it came in.
        Assert.That(
            Check(State(Stay("C", "2027-03-01 07:00", 8)), Visit(arrival, 1, draught: 3), "A", arrival),
            Has.Exactly(busy ? 1 : 0).EqualTo(ViolationCodes.ChannelBusy));

    [TestCase("2027-03-01 10:30", false)]
    [TestCase("2027-03-01 10:29", true)]
    public void Stays_at_one_berth_are_a_turnaround_apart(string arrival, bool occupied) =>
        Assert.That(
            Check(State(Stay("A", "2027-03-01 07:00", 3)), Visit(arrival, 5, draught: 3), "A", arrival),
            Has.Exactly(occupied ? 1 : 0).EqualTo(ViolationCodes.BerthOccupied));

    [Test]
    public void A_ship_is_not_in_conflict_with_its_own_plan()
    {
        var visit = Visit("2027-03-01 16:45", 3);
        var own = new PlannedStay(visit.CallId, "B", visit.RequestedArrival, visit.Stay);

        Assert.That(Check(State(own), visit, "B", "2027-03-01 16:45"), Is.Empty);
    }

    [Test]
    public void The_rules_of_the_planned_arrival_are_in_force()
    {
        var shallower = Rules with { ValidFrom = At("2027-03-01 17:00"), ChannelDepth = 1.0m };
        var state = State() with { Rules = [shallower, Rules] };
        var visit = Visit("2027-03-01 16:45", 3);

        Assert.Multiple(() =>
        {
            Assert.That(Check(state, visit, "B", "2027-03-01 16:45"), Is.Empty);
            Assert.That(Check(state, visit, "B", "2027-03-01 17:00"), Does.Contain(ViolationCodes.ChannelDepth));
        });
    }

    [Test]
    public void Another_ship_uses_the_transit_time_of_its_own_arrival()
    {
        var longer = Rules with { ValidFrom = At("2027-03-01 07:00"), Transit = TimeSpan.FromHours(2) };
        var state = State(Stay("C", "2027-03-01 06:00", 1)) with { Rules = [Rules, longer] };
        var other = State(Stay("C", "2027-03-01 08:00", 6)) with { Rules = [Rules, longer] };
        var early = Visit("2027-03-01 04:00", 1, draught: 3) with { Stay = TimeSpan.FromMinutes(30) };

        Assert.Multiple(() =>
        {
            // Its transits last the old hour: 05:00 to 06:00 and 07:00 to 08:00.
            Assert.That(Check(state, early, "A", "2027-03-01 03:30"), Is.Empty);
            // Inbound of two hours from 06:00, although the rules of our early arrival say one.
            Assert.That(Check(other, early, "A", "2027-03-01 05:30"), Does.Contain(ViolationCodes.ChannelBusy));
        });
    }
}
