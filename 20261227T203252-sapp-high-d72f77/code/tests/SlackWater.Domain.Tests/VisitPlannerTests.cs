using NUnit.Framework;
using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public class VisitPlannerTests
{
    private readonly VisitPlanner planner = new();

    [TestCase(6, 30, 4.400)]
    [TestCase(8, 0, 3.912)]
    [TestCase(9, 40, 2.562)]
    public void TideFollowsACosineBetweenPoints(int hour, int minute, double expected) =>
        Assert.That(planner.TideHeight(Tides, At(1, hour, minute)), Is.EqualTo((decimal)expected));

    [Test]
    public void TideIsUnknownOutsideThePoints()
    {
        using var scope = Assert.EnterMultipleScope();
        Assert.That(planner.TideHeight(Tides, At(1, 0, 19)), Is.Null);
        Assert.That(planner.TideHeight(Tides, At(1, 0, 20)), Is.EqualTo(0.6m));
        Assert.That(planner.TideHeight(Tides, At(4, 2, 36)), Is.Null);
        Assert.That(planner.TideHeight([], At(1, 12)), Is.Null);
    }

    [Test]
    public void SuggestsTheNextHighWater() =>
        Assert.That(planner.Suggest(State(), Visit(At(1, 10))), Is.EqualTo(new Slot("B", At(1, 16, 45))));

    [Test]
    public void SuggestsNothingWhenTheStayFitsNoHighWater() =>
        Assert.That(planner.Suggest(State(), Visit(At(1, 10), stayHours: 5)), Is.Null);

    [Test]
    public void SuggestsALongStayInADeeperBerth() =>
        Assert.That(planner.Suggest(State(), Visit(At(1, 8), stayHours: 9)), Is.EqualTo(new Slot("A", At(1, 8))));

    [Test]
    public void SuggestsNothingForARequestAtTheEndOfTime() =>
        Assert.That(planner.Suggest(State(), Visit(DateTimeOffset.MaxValue)), Is.Null);

    [Test]
    public void ReportsEveryBrokenRule()
    {
        var other = new PlannedStay(Guid.NewGuid(), "B", At(1, 12), TimeSpan.FromHours(3));
        var closed = State(other) with { Closures = [new Closure(At(1, 11), At(1, 12), "dredging")] };
        var visit = Visit(At(1, 12), length: 85m, draught: 9m, power: true);

        var broken = planner.Check(closed, visit, "B", At(1, 12));

        Assert.That(broken, Is.EqualTo(new[]
        {
            ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth,
            ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy, ViolationCodes.HarbourClosed,
        }));
    }

    [Test]
    public void SkipsDepthRulesWhenTheTideIsUnknown()
    {
        var broken = planner.Check(State(), Visit(At(1, 0), draught: 20m), "B", At(1, 0, 30));

        Assert.That(broken, Is.EqualTo(new[] { ViolationCodes.TideUnknown }));
    }

    [Test]
    public void SurvivesAShipOfAnySize()
    {
        var visit = Visit(At(1, 6), length: decimal.MaxValue, draught: decimal.MaxValue);

        var broken = planner.Check(State(), visit, "A", At(1, 6));

        Assert.That(broken, Is.EqualTo(new[] { ViolationCodes.BerthLength, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth }));
    }

    [TestCase(81.8, true)]
    [TestCase(81.9, false)]
    public void BerthNeedsTenPercentMoreThanTheShip(double length, bool fits)
    {
        var broken = planner.Check(State(), Visit(At(1, 6), length: (decimal)length, draught: 3m), "B", At(1, 6));

        Assert.That(broken.Contains(ViolationCodes.BerthLength), Is.Not.EqualTo(fits));
    }

    [TestCase(29, true)]
    [TestCase(30, false)]
    public void StaysAtOneBerthNeedTheTurnaroundBetweenThem(int gap, bool occupied)
    {
        var first = new PlannedStay(Guid.NewGuid(), "C", At(1, 3), TimeSpan.FromHours(3));
        var arrival = At(1, 6).AddMinutes(gap);

        var broken = planner.Check(State(first), Visit(arrival, draught: 3m), "C", arrival);

        Assert.That(broken.Contains(ViolationCodes.BerthOccupied), Is.EqualTo(occupied));
    }

    [TestCase(59, true)]
    [TestCase(60, false)]
    public void ATransitMayStartTheMomentAnotherEnds(int later, bool busy)
    {
        var first = new PlannedStay(Guid.NewGuid(), "C", At(1, 6), TimeSpan.FromHours(3));
        var arrival = At(1, 6).AddMinutes(later);

        var broken = planner.Check(State(first), Visit(arrival, stayHours: 5, draught: 3m), "A", arrival);

        Assert.That(broken.Contains(ViolationCodes.ChannelBusy), Is.EqualTo(busy));
    }

    [Test]
    public void AClosureThatEndsAsTheTransitStartsDoesNotCount()
    {
        var state = State() with { Closures = [new Closure(At(1, 4), At(1, 5), "fog")] };

        Assert.That(planner.Check(state, Visit(At(1, 6), draught: 3m), "A", At(1, 6)), Is.Empty);
    }

    [Test]
    public void AShipIsNotInConflictWithItsOwnPlan()
    {
        var visit = Visit(At(1, 6), draught: 3m);
        var own = new PlannedStay(visit.CallId, "A", At(1, 6), visit.Stay);

        Assert.That(planner.Check(State(own), visit, "A", At(1, 6)), Is.Empty);
    }

    [Test]
    public void UsesTheRulesValidAtTheArrival()
    {
        var shallow = Rules with { ValidFrom = At(1, 6), ChannelDepth = 1.0m };
        var state = State() with { Rules = [shallow, Rules] };
        var visit = Visit(At(1, 5), draught: 5m);

        using var scope = Assert.EnterMultipleScope();
        Assert.That(planner.Check(state, visit, "A", At(1, 5, 55)), Is.Empty);
        Assert.That(planner.Check(state, visit, "A", At(1, 6)), Does.Contain(ViolationCodes.ChannelDepth));
    }
}
