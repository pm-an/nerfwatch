using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class CheckTests
{
    private readonly VisitPlanner _planner = new();

    [Test]
    public void A_plan_that_keeps_every_rule_has_no_violations() =>
        Assert.That(Check(State, Visit("2027-03-01 16:45", draught: 6.4m), "B", "2027-03-01 16:45"), Is.Empty);

    [TestCase("2027-03-01 01:20", 3, true)]
    [TestCase("2027-03-01 01:19", 3, false)]
    [TestCase("2027-03-03 22:35", 3, true)]
    [TestCase("2027-03-03 22:36", 3, false)]
    public void The_tide_must_be_known_for_both_transits(string arrival, double hours, bool known) =>
        Assert.That(Check(State, Visit(arrival, hours), "A", arrival), Is.EqualTo(known ? [] : new[] { ViolationCodes.TideUnknown }));

    [TestCase(81.8, true)]
    [TestCase(81.9, false)]
    public void The_berth_is_a_tenth_longer_than_the_ship(decimal length, bool fits) =>
        Assert.That(
            Check(State, Visit("2027-03-01 10:00", length: length), "B", "2027-03-01 10:00"),
            Is.EqualTo(fits ? [] : new[] { ViolationCodes.BerthLength }));

    [TestCase("A", true)]
    [TestCase("B", false)]
    public void A_ship_that_needs_power_gets_a_berth_that_has_it(string berth, bool fits) =>
        Assert.That(
            Check(State, Visit("2027-03-01 10:00", needsPower: true), berth, "2027-03-01 10:00"),
            Is.EqualTo(fits ? [] : new[] { ViolationCodes.BerthPower }));

    [TestCase("2027-03-01 16:45", true)]
    [TestCase("2027-03-01 16:40", false)]
    public void The_channel_is_deep_enough_from_the_start_of_the_way_in(string arrival, bool deepEnough) =>
        Assert.That(
            Check(State, Visit(arrival, draught: 6.4m), "C", arrival),
            Is.EqualTo(deepEnough ? [] : new[] { ViolationCodes.ChannelDepth }));

    [Test]
    public void The_channel_is_deep_enough_until_the_end_of_the_way_out() =>
        Assert.That(
            Check(State, Visit("2027-03-01 16:45", hours: 4.5, draught: 6.4m), "C", "2027-03-01 16:45"),
            Is.EqualTo(new[] { ViolationCodes.ChannelDepth }));

    [TestCase("A", true)]
    [TestCase("B", false)]
    public void Low_water_in_the_middle_of_the_stay_counts_for_the_berth(string berth, bool deepEnough) =>
        Assert.That(
            Check(State, Visit("2027-03-01 08:00", hours: 9, draught: 6.4m), berth, "2027-03-01 08:00"),
            Is.EqualTo(deepEnough ? [] : new[] { ViolationCodes.BerthDepth }));

    [TestCase(3.8, true)]
    [TestCase(3.801, false)]
    public void Heights_are_compared_in_millimetres(decimal clearance, bool deepEnough)
    {
        var state = State with { Rules = [Rules with { UnderKeelClearance = clearance, ChannelDepth = 5 }] };

        Assert.That(
            Check(state, Visit("2027-03-01 12:45", hours: 1), "C", "2027-03-01 12:45"),
            Is.EqualTo(deepEnough ? [] : new[] { ViolationCodes.ChannelDepth }));
    }

    [TestCase("2027-03-01 06:30", 2, true)]
    [TestCase("2027-03-01 06:35", 2, false)]
    [TestCase("2027-03-01 13:30", 3, true)]
    [TestCase("2027-03-01 13:25", 3, false)]
    public void The_turnaround_separates_two_stays_at_one_berth(string arrival, double hours, bool free)
    {
        var state = State with
        {
            Rules = [Rules with { Transit = TimeSpan.FromMinutes(5) }],
            PlannedStays = [Stay("A", "2027-03-01 09:00", 4)],
        };

        Assert.Multiple(() =>
        {
            Assert.That(Check(state, Visit(arrival, hours), "A", arrival), Is.EqualTo(free ? [] : new[] { ViolationCodes.BerthOccupied }));
            Assert.That(Check(state, Visit(arrival, hours), "C", arrival), Is.Empty);
        });
    }

    [TestCase("2027-03-01 11:00", true)]
    [TestCase("2027-03-01 10:59", false)]
    [TestCase("2027-03-01 09:01", false)]
    [TestCase("2027-03-01 09:00", true)]
    public void One_ship_at_a_time_uses_the_channel(string arrival, bool free)
    {
        var state = State with { PlannedStays = [Stay("A", "2027-03-01 10:00", 24)] };

        Assert.That(Check(state, Visit(arrival, 12), "C", arrival), Is.EqualTo(free ? [] : new[] { ViolationCodes.ChannelBusy }));
    }

    [Test]
    public void Another_ship_moves_under_the_rules_of_its_own_arrival()
    {
        var slow = Rules with { ValidFrom = At("2027-03-01 12:00"), Transit = TimeSpan.FromMinutes(120) };
        var state = State with { Rules = [slow, Rules], PlannedStays = [Stay("A", "2027-03-01 11:55", 24)] };
        var later = state with { PlannedStays = [Stay("A", "2027-03-01 12:00", 24)] };

        Assert.Multiple(() =>
        {
            Assert.That(Check(state, Visit("2027-03-01 10:55", 12), "C", "2027-03-01 10:55"), Is.Empty);
            Assert.That(Check(later, Visit("2027-03-01 10:55", 12), "C", "2027-03-01 10:55"), Is.EqualTo(new[] { ViolationCodes.ChannelBusy }));
        });
    }

    [TestCase("2027-03-01 11:00", "2027-03-01 12:59", true)]
    [TestCase("2027-03-01 09:30", "2027-03-01 10:00", false)]
    [TestCase("2027-03-01 10:00", "2027-03-01 13:00", true)]
    [TestCase("2027-03-01 13:59", "2027-03-01 15:00", false)]
    [TestCase("2027-03-01 14:00", "2027-03-01 15:00", true)]
    public void A_closure_only_matters_while_the_ship_moves(string from, string to, bool open)
    {
        var state = State with { Closures = [new Closure(At(from), At(to), "Dredging")] };

        Assert.That(
            Check(state, Visit("2027-03-01 10:00"), "A", "2027-03-01 10:00"),
            Is.EqualTo(open ? [] : new[] { ViolationCodes.HarbourClosed }));
    }

    [Test]
    public void A_ship_is_never_in_conflict_with_its_own_plan()
    {
        var visit = Visit("2027-03-01 10:00");
        var state = State with { PlannedStays = [new PlannedStay(visit.CallId, "A", At("2027-03-01 10:00"), visit.Stay)] };

        Assert.That(Check(state, visit, "A", "2027-03-01 10:30"), Is.Empty);
    }

    [Test]
    public void Every_broken_rule_is_reported_once()
    {
        var state = State with
        {
            Closures = [new Closure(At("2027-03-01 09:00"), At("2027-03-01 20:00"), "Dredging")],
            PlannedStays = [Stay("B", "2027-03-01 10:00"), Stay("B", "2027-03-01 11:00")],
        };

        Assert.That(
            Check(state, Visit("2027-03-01 10:00", length: 100, draught: 9, needsPower: true), "B", "2027-03-01 10:00"),
            Is.EquivalentTo(new[]
            {
                ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
                ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
            }));
    }

    [Test]
    public void Depths_are_not_judged_while_the_tide_is_unknown() =>
        Assert.That(
            Check(State, Visit("2028-01-01 10:00", length: 100, draught: 50), "B", "2028-01-01 10:00"),
            Is.EquivalentTo(new[] { ViolationCodes.TideUnknown, ViolationCodes.BerthLength }));

    [Test]
    public void The_largest_ship_at_the_edges_of_time_breaks_rules_but_nothing_else()
    {
        var visit = Visit("2027-03-01 10:00", length: decimal.MaxValue, draught: decimal.MaxValue);

        Assert.Multiple(() =>
        {
            Assert.That(_planner.Check(State, visit, "C", At("2027-03-01 10:00")), Does.Contain(ViolationCodes.ChannelDepth));
            Assert.That(_planner.Check(State, visit, "C", DateTimeOffset.MaxValue), Does.Contain(ViolationCodes.TideUnknown));
            Assert.That(_planner.Check(State, visit, "C", DateTimeOffset.MinValue), Does.Contain(ViolationCodes.TideUnknown));
        });
    }

    [Test]
    public void An_unknown_berth_is_an_error() =>
        Assert.That(() => Check(State, Visit("2027-03-01 10:00"), "Z", "2027-03-01 10:00"), Throws.ArgumentException);

    private IReadOnlyList<string> Check(HarbourState state, Visit visit, string berth, string arrival) =>
        _planner.Check(state, visit, berth, At(arrival));
}
