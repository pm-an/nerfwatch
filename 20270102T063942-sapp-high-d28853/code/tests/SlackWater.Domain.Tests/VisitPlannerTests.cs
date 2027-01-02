using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class VisitPlannerTests
{
    private readonly VisitPlanner planner = new();

    [TestCase("2027-03-01 06:30", 4.400)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    public void The_tide_follows_a_cosine_between_two_points(string moment, double height) =>
        Assert.That(planner.TideHeight(Seed.Tides, Seed.At(moment)), Is.EqualTo((decimal)height));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void The_tide_is_unknown_outside_the_points(string moment) =>
        Assert.That(planner.TideHeight(Seed.Tides, Seed.At(moment)), Is.Null);

    [TestCase("2027-03-01 10:00", 3, "2027-03-01 16:45", "B")]
    [TestCase("2027-03-01 08:00", 9, "2027-03-01 08:00", "A")]
    public void The_suggestion_is_the_first_arrival_the_water_allows(string requested, int hours, string arrival, string berth) =>
        Assert.That(
            planner.Suggest(Seed.State, Seed.Visit(requested, hours)),
            Is.EqualTo(new Slot(berth, Seed.At(arrival))));

    [Test]
    public void There_is_no_suggestion_when_a_stay_fits_no_tide() =>
        Assert.That(planner.Suggest(Seed.State, Seed.Visit("2027-03-01 10:00", 5)), Is.Null);

    [Test]
    public void Every_broken_rule_of_the_ship_and_berth_is_reported()
    {
        var visit = Seed.Visit("2027-03-01 11:00", 3, length: 100, power: true);

        var broken = planner.Check(Seed.State, visit, "B", Seed.At("2027-03-01 11:00"));

        string[] expected =
        [
            ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
        ];
        Assert.That(broken, Is.EquivalentTo(expected));
    }

    [Test]
    public void Depth_is_not_judged_when_the_tide_is_unknown()
    {
        var broken = planner.Check(Seed.State, Seed.Visit("2027-03-01 00:30", 3, draught: 30), "C", Seed.At("2027-03-01 00:30"));

        Assert.That(broken, Is.EqualTo((string[])[ViolationCodes.TideUnknown]));
    }

    [TestCase(29, true)]
    [TestCase(30, false)]
    public void The_turnaround_separates_two_stays_at_one_berth(int gapMinutes, bool occupied)
    {
        var earlier = new PlannedStay(Guid.NewGuid(), "C", Seed.At("2027-03-01 06:00"), TimeSpan.FromHours(1));
        var arrival = Seed.At("2027-03-01 07:00").AddMinutes(gapMinutes);

        var broken = planner.Check(
            Seed.State with { PlannedStays = [earlier] }, Seed.Visit("2027-03-01 07:00", 1, draught: 3), "C", arrival);

        Assert.That(broken.Contains(ViolationCodes.BerthOccupied), Is.EqualTo(occupied));
    }

    [TestCase("2027-03-01 07:59", true)]
    [TestCase("2027-03-01 08:00", false)]
    public void A_transit_may_start_the_moment_another_ends(string arrival, bool busy)
    {
        // Its inbound transit ends at 07:00.
        var other = new PlannedStay(Guid.NewGuid(), "A", Seed.At("2027-03-01 07:00"), TimeSpan.FromHours(6));
        var visit = Seed.Visit(arrival, 2, draught: 3);

        var broken = planner.Check(Seed.State with { PlannedStays = [other] }, visit, "C", Seed.At(arrival));

        Assert.That(broken.Contains(ViolationCodes.ChannelBusy), Is.EqualTo(busy));
    }

    [TestCase("2027-03-01 07:30", "2027-03-01 07:45", true)]
    [TestCase("2027-03-01 10:59", "2027-03-01 12:00", true)]
    [TestCase("2027-03-01 11:00", "2027-03-01 12:00", false)]
    [TestCase("2027-03-01 08:00", "2027-03-01 10:00", false)]
    [TestCase("2027-03-01 05:00", "2027-03-01 07:00", false)]
    public void A_closure_matters_only_while_the_ship_passes(string from, string to, bool closed)
    {
        // In from 07:00 to 08:00, out from 10:00 to 11:00.
        var state = Seed.State with { Closures = [new Closure(Seed.At(from), Seed.At(to), "Dredging")] };
        var broken = planner.Check(state, Seed.Visit("2027-03-01 08:00", 2, draught: 3), "C", Seed.At("2027-03-01 08:00"));

        Assert.That(broken.Contains(ViolationCodes.HarbourClosed), Is.EqualTo(closed));
    }

    [Test]
    public void A_ship_does_not_conflict_with_its_own_earlier_plan()
    {
        var visit = Seed.Visit("2027-03-01 08:00", 2, draught: 3);
        var own = new PlannedStay(visit.CallId, "C", Seed.At("2027-03-01 08:00"), visit.Stay);

        var broken = planner.Check(Seed.State with { PlannedStays = [own] }, visit, "C", Seed.At("2027-03-01 08:05"));

        Assert.That(broken, Is.Empty);
    }

    [Test]
    public void The_rules_valid_at_the_arrival_apply()
    {
        var shallower = Seed.Rules with { ValidFrom = Seed.At("2027-03-01 08:00"), ChannelDepth = 1m };
        var state = Seed.State with { Rules = [Seed.Rules, shallower] };
        var visit = Seed.Visit("2027-03-01 07:55", 2, draught: 5);

        Assert.Multiple(() =>
        {
            Assert.That(planner.Check(state, visit, "A", Seed.At("2027-03-01 07:55")), Is.Empty);
            Assert.That(planner.Check(state, visit, "A", Seed.At("2027-03-01 08:00")), Does.Contain(ViolationCodes.ChannelDepth));
        });
    }
}
