using NUnit.Framework;
using SlackWater.Domain;

namespace SlackWater.Domain.Tests;

public class VisitPlannerTests
{
    private readonly VisitPlanner _planner = new();

    private IReadOnlyList<string> CheckBesideOneStay(string berth, string arrival)
    {
        var state = Seed.State() with
        {
            PlannedStays = [new(Guid.NewGuid(), "B", Seed.At("2027-03-01 08:00"), TimeSpan.FromHours(2))],
        };
        return _planner.Check(state, Seed.Visit(arrival, 1, draught: 3), berth, Seed.At(arrival));
    }

    [TestCase("2027-03-01 06:30", 4.400)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    public void TideHeightFollowsTheCosineBetweenTwoPoints(string at, double expected) =>
        Assert.That(_planner.TideHeight(Seed.State().Tides, Seed.At(at)), Is.EqualTo((decimal)expected));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void TideHeightIsUnknownOutsideThePoints(string at) =>
        Assert.That(_planner.TideHeight(Seed.State().Tides, Seed.At(at)), Is.Null);

    [TestCase("2027-03-01 10:00", 3, "B", "2027-03-01 16:45")]
    [TestCase("2027-03-01 08:00", 9, "A", "2027-03-01 08:00")]
    public void SuggestionMatchesTheWorkedExamples(string requested, int hours, string berth, string arrival) =>
        Assert.That(_planner.Suggest(Seed.State(), Seed.Visit(requested, hours)), Is.EqualTo(new Slot(berth, Seed.At(arrival))));

    [Test]
    public void NoSuggestionWhenTheStayFitsNoHighWater() =>
        Assert.That(_planner.Suggest(Seed.State(), Seed.Visit("2027-03-01 10:00", 5)), Is.Null);

    [Test]
    public void SuggestionLooksExactlyFortyEightHoursAhead()
    {
        var closedUntil = Seed.At("2027-03-03 09:00");
        var state = Seed.State() with { Closures = [new(Seed.At("2027-03-01 00:00"), closedUntil, "Works")] };

        Assert.Multiple(() =>
        {
            Assert.That(
                _planner.Suggest(state, Seed.Visit("2027-03-01 10:00", 2, draught: 3))?.Arrival,
                Is.EqualTo(closedUntil.AddHours(1)));
            Assert.That(_planner.Suggest(state, Seed.Visit("2027-03-01 09:55", 2, draught: 3)), Is.Null);
        });
    }

    [Test]
    public void EveryBrokenRuleIsReported()
    {
        var other = new PlannedStay(Guid.NewGuid(), "B", Seed.At("2027-03-01 12:00"), TimeSpan.FromHours(2));
        var state = Seed.State() with
        {
            PlannedStays = [other],
            Closures = [new(Seed.At("2027-03-01 11:30"), Seed.At("2027-03-01 11:45"), "Fog")],
        };

        var broken = _planner.Check(state, Seed.Visit("2027-03-01 12:00", 2, length: 100, power: true), "B", Seed.At("2027-03-01 12:00"));

        Assert.That(broken, Is.EqualTo(new[]
        {
            ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
            ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
        }));
    }

    [Test]
    public void DepthIsNotJudgedWhenTheTideIsUnknown() =>
        Assert.That(
            _planner.Check(Seed.State(), Seed.Visit("2027-03-05 10:00", 2, draught: 20), "A", Seed.At("2027-03-05 10:00")),
            Is.EqualTo(new[] { ViolationCodes.TideUnknown }));

    [TestCase(99, 90, false)]
    [TestCase(98.99, 90, true)]
    public void ABerthMustBeATenthLongerThanTheShip(double berthLength, int vesselLength, bool tooShort)
    {
        var state = Seed.State() with { Berths = [new("D", (decimal)berthLength, 9, true)] };

        var broken = _planner.Check(state, Seed.Visit("2027-03-01 06:00", 1, vesselLength, 3), "D", Seed.At("2027-03-01 06:00"));

        Assert.That(broken.Contains(ViolationCodes.BerthLength), Is.EqualTo(tooShort));
    }

    // The other ship lies at berth B from 08:00 to 10:00 and is in the channel from 07:00 and until 11:00.
    [TestCase("2027-03-01 10:30", false)]
    [TestCase("2027-03-01 10:25", true)]
    [TestCase("2027-03-01 06:30", false)]
    [TestCase("2027-03-01 06:35", true)]
    public void TwoStaysAtABerthAreATurnaroundApart(string arrival, bool occupied) =>
        Assert.That(
            CheckBesideOneStay("B", arrival).Contains(ViolationCodes.BerthOccupied),
            Is.EqualTo(occupied));

    [TestCase("2027-03-01 07:00", false)]
    [TestCase("2027-03-01 07:05", true)]
    [TestCase("2027-03-01 12:00", false)]
    [TestCase("2027-03-01 11:55", true)]
    public void ATransitMayStartTheMomentAnotherEnds(string arrival, bool busy) =>
        Assert.That(CheckBesideOneStay("A", arrival).Contains(ViolationCodes.ChannelBusy), Is.EqualTo(busy));

    [Test]
    public void AShipDoesNotCollideWithItsOwnPlan()
    {
        var visit = Seed.Visit("2027-03-01 05:00", 2, draught: 3);
        var state = Seed.State() with { PlannedStays = [new(visit.CallId, "B", Seed.At("2027-03-01 05:00"), visit.Stay)] };

        Assert.That(_planner.Check(state, visit, "B", Seed.At("2027-03-01 05:00")), Is.Empty);
    }

    [Test]
    public void TheRulesInForceAtTheArrivalApply()
    {
        var state = Seed.State() with { Rules = [Seed.Rules(), Seed.Rules("2027-03-01 06:00", transit: 120)] };
        var closed = state with { Closures = [new(Seed.At("2027-03-01 04:00"), Seed.At("2027-03-01 04:30"), "Fog")] };
        var visit = Seed.Visit("2027-03-01 05:55", 2, draught: 3);

        Assert.Multiple(() =>
        {
            Assert.That(_planner.Check(closed, visit, "B", Seed.At("2027-03-01 05:55")), Is.Empty);
            Assert.That(
                _planner.Check(closed, visit, "B", Seed.At("2027-03-01 06:00")),
                Is.EqualTo(new[] { ViolationCodes.HarbourClosed }));
        });
    }

    [Test]
    public void TheEndsOfTheCalendarDoNotOverflow()
    {
        var visit = Seed.Visit("2027-03-01 00:00", 300) with { RequestedArrival = DateTimeOffset.MaxValue, VesselLength = decimal.MaxValue, Draught = decimal.MaxValue };

        Assert.Multiple(() =>
        {
            Assert.That(_planner.Suggest(Seed.State(), visit), Is.Null);
            Assert.That(
                _planner.Check(Seed.State(), visit, "A", DateTimeOffset.MinValue),
                Does.Contain(ViolationCodes.TideUnknown));
        });
    }
}
