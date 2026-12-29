using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class CheckTests
{
    private readonly VisitPlanner _planner = new();

    [Test]
    public void AcceptsAShipAtHighWater() =>
        Assert.That(Check(Seed.State, Seed.Visit("2027-03-01 06:00"), "A"), Is.Empty);

    [TestCase("2027-03-01 00:30")]
    [TestCase("2027-03-03 23:00")]
    public void NeedsTheTideForBothTransits(string arrival) =>
        Assert.That(Check(Seed.State, Seed.Visit(arrival), "A", arrival), Is.EqualTo(new[] { ViolationCodes.TideUnknown }));

    [Test]
    public void ReportsEveryBrokenRuleOfTheBerth()
    {
        var visit = Seed.Visit("2027-03-01 06:00", length: 90, draught: 3.0m, power: true);

        Assert.That(
            Check(Seed.State, visit, "B"),
            Is.EqualTo(new[] { ViolationCodes.BerthLength, ViolationCodes.BerthPower }));
    }

    [TestCase(100, ExpectedResult = true)]
    [TestCase(99.98, ExpectedResult = false)]
    public bool WantsATenthMoreBerthThanShip(double berthLength)
    {
        var state = Seed.State with { Berths = [new Berth("X", (decimal)berthLength, 9, true)] };
        var visit = Seed.Visit("2027-03-01 06:00", length: 90.9m);

        return !Check(state, visit, "X").Contains(ViolationCodes.BerthLength);
    }

    [Test]
    public void SurvivesAbsurdSizes()
    {
        var visit = Seed.Visit("2027-03-01 06:00", length: decimal.MaxValue, draught: decimal.MaxValue);

        Assert.That(
            Check(Seed.State, visit, "C"),
            Is.EqualTo(new[] { ViolationCodes.BerthLength, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth }));
    }

    [Test]
    public void NeedsWaterInTheChannelThroughoutBothTransits()
    {
        // The way in from 05:30 is deep enough; the way out ends at low water.
        var visit = Seed.Visit("2027-03-01 06:30", hours: 5, draught: 6.4m);

        Assert.That(Check(Seed.State, visit, "C"), Is.EqualTo(new[] { ViolationCodes.ChannelDepth }));
    }

    [Test]
    public void NeedsWaterAtTheBerthThroughoutTheStay()
    {
        var visit = Seed.Visit("2027-03-01 06:30", hours: 6, draught: 6.0m);

        Assert.That(Check(Seed.State, visit, "B"), Does.Contain(ViolationCodes.BerthDepth));
    }

    [Test]
    public void SeesLowWaterInTheMiddleOfAStay()
    {
        var visit = Seed.Visit("2027-03-01 06:30", hours: 12.5, draught: 7.5m);

        Assert.That(Check(Seed.State, visit, "A"), Is.EqualTo(new[] { ViolationCodes.BerthDepth }));
    }

    [TestCase("2027-03-01 09:30", ExpectedResult = false)]
    [TestCase("2027-03-01 09:29", ExpectedResult = true)]
    public bool SeparatesStaysAtOneBerthByTheTurnaround(string arrival)
    {
        var state = Seed.State with { PlannedStays = [Seed.Stay("A", "2027-03-01 06:00")] };

        return Check(state, Seed.Visit(arrival), "A", arrival).Contains(ViolationCodes.BerthOccupied);
    }

    [Test]
    public void LetsATransitStartWhenAnotherEnds()
    {
        var state = Seed.State with { PlannedStays = [Seed.Stay("C", "2027-03-01 06:00")] };

        Assert.Multiple(() =>
        {
            Assert.That(Check(state, Seed.Visit("2027-03-01 07:00"), "A", "2027-03-01 07:00"), Is.Empty);
            Assert.That(
                Check(state, Seed.Visit("2027-03-01 06:59"), "A", "2027-03-01 06:59"),
                Is.EqualTo(new[] { ViolationCodes.ChannelBusy }));
        });
    }

    [Test]
    public void IgnoresTheOwnEarlierPlan()
    {
        var state = Seed.State with { PlannedStays = [Seed.Stay("A", "2027-03-01 06:00", id: 1)] };

        Assert.That(Check(state, Seed.Visit("2027-03-01 06:00", id: 1), "A"), Is.Empty);
    }

    [TestCase("2027-03-01 04:00", "2027-03-01 05:00", ExpectedResult = false)]
    [TestCase("2027-03-01 04:00", "2027-03-01 05:01", ExpectedResult = true)]
    [TestCase("2027-03-01 06:00", "2027-03-01 09:00", ExpectedResult = false)]
    [TestCase("2027-03-01 09:59", "2027-03-01 11:00", ExpectedResult = true)]
    [TestCase("2027-03-01 10:00", "2027-03-01 11:00", ExpectedResult = false)]
    public bool ClosesTheHarbourToTransitsOnly(string from, string to)
    {
        var state = Seed.State with { Closures = [new Closure(Seed.At(from), Seed.At(to), "Dredging")] };

        return Check(state, Seed.Visit("2027-03-01 06:00"), "A").Contains(ViolationCodes.HarbourClosed);
    }

    [Test]
    public void UsesTheRulesValidAtTheArrival()
    {
        var shallow = Seed.Rules with { ValidFrom = Seed.At("2027-03-01 06:00"), ChannelDepth = 0 };
        var state = Seed.State with { Rules = [shallow, Seed.Rules] };

        Assert.Multiple(() =>
        {
            Assert.That(Check(state, Seed.Visit("2027-03-01 06:00"), "A"), Does.Contain(ViolationCodes.ChannelDepth));
            Assert.That(Check(state, Seed.Visit("2027-03-01 05:55"), "A", "2027-03-01 05:55"), Is.Empty);
        });
    }

    private IReadOnlyList<string> Check(HarbourState state, Visit visit, string berth, string arrival = "2027-03-01 06:00") =>
        _planner.Check(state, visit, berth, Seed.At(arrival));
}
