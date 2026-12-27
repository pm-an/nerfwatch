using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class CheckTests
{
    private readonly VisitPlanner _planner = new();

    [Test]
    public void Accepts_a_plan_that_keeps_every_rule()
    {
        Assert.That(Check(Seed.State, Seed.Visit("03-01 08:00", 9), "A", "03-01 08:00"), Is.Empty);
    }

    [Test]
    public void Reports_every_broken_rule_of_the_ship_and_the_berth()
    {
        var visit = Seed.Visit("03-01 12:00", 2, length: 100, draught: 7.5m, power: true);

        Assert.That(
            Check(Seed.State, visit, "B", "03-01 12:45"),
            Is.EquivalentTo(new[]
            {
                ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
            }));
    }

    [Test]
    public void Skips_the_depth_rules_when_the_tide_is_unknown()
    {
        var visit = Seed.Visit("03-01 00:30", 2, draught: 20);

        Assert.That(Check(Seed.State, visit, "A", "03-01 00:30"), Is.EqualTo(new[] { ViolationCodes.TideUnknown }));
    }

    [TestCase(108.0, false)]
    [TestCase(109.2, true)]
    public void Asks_for_a_berth_at_least_a_tenth_longer_than_the_ship(double length, bool tooShort)
    {
        var visit = Seed.Visit("03-01 06:00", 1, length: (decimal)length, draught: 3);

        Assert.That(Check(Seed.State, visit, "A", "03-01 06:00"), tooShort ? Has.Member(ViolationCodes.BerthLength) : Is.Empty);
    }

    [TestCase("03-01 09:29", true)]
    [TestCase("03-01 09:30", false)]
    public void Keeps_the_turnaround_between_stays_at_one_berth(string arrival, bool occupied)
    {
        var state = With(new PlannedStay(Guid.NewGuid(), "A", Seed.At("03-01 07:00"), TimeSpan.FromHours(2)));
        var visit = Seed.Visit("03-01 09:00", 1, draught: 3);

        Assert.That(Check(state, visit, "A", arrival).Contains(ViolationCodes.BerthOccupied), Is.EqualTo(occupied));
    }

    [TestCase("03-01 07:59", true)]
    [TestCase("03-01 08:00", false)]
    public void Lets_a_transit_start_the_moment_another_ends(string arrival, bool busy)
    {
        var state = With(new PlannedStay(Guid.NewGuid(), "A", Seed.At("03-01 07:00"), TimeSpan.FromHours(5)));
        var visit = Seed.Visit("03-01 07:00", 1, draught: 3);

        Assert.That(Check(state, visit, "C", arrival).Contains(ViolationCodes.ChannelBusy), Is.EqualTo(busy));
    }

    [Test]
    public void Ignores_the_earlier_plan_of_the_same_ship()
    {
        var visit = Seed.Visit("03-01 07:00", 2, draught: 3);
        var state = With(new PlannedStay(visit.CallId, "A", Seed.At("03-01 07:00"), visit.Stay));

        Assert.That(Check(state, visit, "A", "03-01 07:30"), Is.Empty);
    }

    [TestCase("03-01 05:00", "03-01 06:00", false)]
    [TestCase("03-01 05:00", "03-01 06:01", true)]
    [TestCase("03-01 08:00", "03-01 09:00", true)]
    [TestCase("03-01 07:00", "03-01 08:00", false)]
    public void Closes_the_channel_for_transits_only(string from, string to, bool closed)
    {
        var state = Seed.State with { Closures = [new Closure(Seed.At(from), Seed.At(to), "Dredging")] };
        var visit = Seed.Visit("03-01 07:00", 1, draught: 3);

        Assert.That(Check(state, visit, "A", "03-01 07:00").Contains(ViolationCodes.HarbourClosed), Is.EqualTo(closed));
    }

    [TestCase("03-01 08:00", true)]
    [TestCase("03-01 08:01", false)]
    public void Uses_the_rules_in_force_at_the_arrival(string validFrom, bool newRulesApply)
    {
        var deeper = Seed.Rules with { ValidFrom = Seed.At(validFrom), UnderKeelClearance = 9 };
        var state = Seed.State with { Rules = [deeper, Seed.Rules] };
        var visit = Seed.Visit("03-01 08:00", 1, draught: 3);

        Assert.That(Check(state, visit, "A", "03-01 08:00").Contains(ViolationCodes.ChannelDepth), Is.EqualTo(newRulesApply));
        Assert.That(Check(state, visit, "A", "03-01 07:58").Contains(ViolationCodes.ChannelDepth), Is.False);
    }

    private static HarbourState With(PlannedStay stay) => Seed.State with { PlannedStays = [stay] };

    private IReadOnlyList<string> Check(HarbourState state, Visit visit, string berth, string arrival) =>
        _planner.Check(state, visit, berth, Seed.At(arrival));
}
