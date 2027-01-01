using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class CheckTests
{
    private readonly VisitPlanner planner = new();

    [Test]
    public void A_plan_that_holds_every_rule_has_no_violations() =>
        Assert.That(Check(Seed.State(), Seed.Visit("2027-03-01 16:45", 3), "B", "2027-03-01 16:45"), Is.Empty);

    [Test]
    public void Every_broken_rule_is_reported()
    {
        var visit = Seed.Visit("2027-03-01 12:00", 3, length: 100m, power: true);

        Assert.That(
            Check(Seed.State(), visit, "B", "2027-03-01 12:00"),
            Is.EquivalentTo(new[]
            {
                ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
            }));
    }

    [TestCase(81.81, true)]
    [TestCase(81.82, false)]
    public void Berth_is_at_least_a_tenth_longer_than_the_ship(decimal length, bool fits)
    {
        var visit = Seed.Visit("2027-03-01 16:45", 3, length: length);

        Assert.That(Check(Seed.State(), visit, "B", "2027-03-01 16:45").Contains(ViolationCodes.BerthLength), Is.EqualTo(!fits));
    }

    [Test]
    public void Depth_rules_are_skipped_when_the_tide_is_unknown()
    {
        var visit = Seed.Visit("2027-03-04 02:00", 3, draught: 20m);

        Assert.That(Check(Seed.State(), visit, "A", "2027-03-04 02:00"), Is.EqualTo(new[] { ViolationCodes.TideUnknown }));
    }

    [TestCase("2027-03-02 09:29", true)]
    [TestCase("2027-03-02 09:30", false)]
    public void Turnaround_separates_two_stays_at_a_berth(string arrival, bool occupied)
    {
        var state = Seed.State(new PlannedStay(Guid.NewGuid(), "C", Seed.At("2027-03-02 06:00"), TimeSpan.FromHours(3)));
        var visit = Seed.Visit(arrival, 1, draught: 3m);

        Assert.That(Check(state, visit, "C", arrival).Contains(ViolationCodes.BerthOccupied), Is.EqualTo(occupied));
    }

    [TestCase("2027-03-02 06:59", true)]
    [TestCase("2027-03-02 07:00", false)]
    public void A_transit_may_start_the_moment_another_ends(string arrival, bool busy)
    {
        var state = Seed.State(new PlannedStay(Guid.NewGuid(), "C", Seed.At("2027-03-02 06:00"), TimeSpan.FromHours(3)));
        var visit = Seed.Visit(arrival, 5, draught: 3m);

        Assert.That(Check(state, visit, "A", arrival).Contains(ViolationCodes.ChannelBusy), Is.EqualTo(busy));
    }

    [TestCase("2027-03-01 08:00", "2027-03-01 09:00", false)]
    [TestCase("2027-03-01 08:00", "2027-03-01 09:01", true)]
    [TestCase("2027-03-01 10:00", "2027-03-01 13:00", false)]
    [TestCase("2027-03-01 13:59", "2027-03-01 15:00", true)]
    [TestCase("2027-03-01 14:00", "2027-03-01 15:00", false)]
    public void A_closure_stops_transits_but_not_stays(string from, string to, bool closedAtEntry)
    {
        var closure = new Closure(Seed.At(from), Seed.At(to), "Dredging");
        var state = Seed.State() with { Closures = [closure] };
        var visit = Seed.Visit("2027-03-01 10:00", 3, draught: 3m);

        Assert.That(
            Check(state, visit, "A", "2027-03-01 10:00").Contains(ViolationCodes.HarbourClosed), Is.EqualTo(closedAtEntry));
    }

    [Test]
    public void A_ship_is_not_in_conflict_with_its_own_plan()
    {
        var visit = Seed.Visit("2027-03-01 16:45", 3);
        var state = Seed.State(new PlannedStay(visit.CallId, "B", Seed.At("2027-03-01 16:45"), visit.Stay));

        Assert.That(Check(state, visit, "B", "2027-03-01 16:45"), Is.Empty);
    }

    [Test]
    public void The_rules_in_force_at_the_arrival_apply()
    {
        var deeper = Seed.Rules with { ValidFrom = Seed.At("2027-03-01 16:00"), UnderKeelClearance = 3m };
        var state = Seed.State() with { Rules = [deeper, Seed.Rules] };
        var visit = Seed.Visit("2027-03-01 16:45", 3);

        Assert.That(Check(state, visit, "B", "2027-03-01 16:45"), Does.Contain(ViolationCodes.ChannelDepth));
        Assert.That(Check(state, visit, "B", "2027-03-01 05:30"), Does.Not.Contain(ViolationCodes.ChannelDepth));
    }

    private IReadOnlyList<string> Check(HarbourState state, Visit visit, string berth, string arrival) =>
        planner.Check(state, visit, berth, Seed.At(arrival));
}
