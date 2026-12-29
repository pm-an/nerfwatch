using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private readonly DayPlanner _planner = new();

    [Test]
    public void LetsTheUrgentShipGoFirst()
    {
        var calls = new[] { Call(1, priority: 1), Call(2, priority: 5) };
        var state = Seed.State with { Berths = [Seed.Berths[0]] };

        var plan = _planner.Plan(state, calls);

        Assert.That(plan.Single(stay => stay.CallId == Seed.Id(2)).Arrival, Is.EqualTo(Seed.At("2027-03-01 06:00")));
    }

    [Test]
    public void BeatsPlacingShipsInOrderOfArrival()
    {
        // In order of arrival the long stay takes the only deep water and the two urgent ships wait.
        var state = Seed.State with { Berths = [Seed.Berths[0]] };
        var calls = new[]
        {
            new DayCall(Seed.Visit("2027-03-01 05:55", hours: 9, id: 1), 1),
            new DayCall(Seed.Visit("2027-03-01 06:00", hours: 2, id: 2), 5),
        };

        var plan = _planner.Plan(state, calls);

        Assert.That(plan.Single(stay => stay.CallId == Seed.Id(2)).Arrival, Is.EqualTo(Seed.At("2027-03-01 06:00")));
    }

    [Test]
    public void GivesTheSameValidPlanEveryTime()
    {
        var (state, calls) = CrowdedHarbour();

        var plan = _planner.Plan(state, calls);

        Assert.That(new DayPlanner().Plan(state, calls), Is.EqualTo(plan));
        AssertValid(state, calls, plan);
    }

    [Test]
    public void KeepsToRulesThatChangeDuringThePeriod()
    {
        var (state, calls) = CrowdedHarbour();
        var slower = Seed.Rules with
        {
            ValidFrom = Seed.At("2027-03-02 00:00"),
            Transit = TimeSpan.FromMinutes(95),
            Turnaround = TimeSpan.FromMinutes(75),
        };
        state = state with { Rules = [Seed.Rules, slower] };

        AssertValid(state, calls, _planner.Plan(state, calls));
    }

    [Test]
    public void KeepsShipsApartWhenArrivalsFallBetweenMinutes()
    {
        var (state, calls) = CrowdedHarbour();
        calls = [.. calls.Select((call, index) => call with
        {
            Visit = call.Visit with { RequestedArrival = call.Visit.RequestedArrival.AddSeconds(index * 7) },
        })];

        AssertValid(state, calls, _planner.Plan(state, calls));
    }

    [Test]
    public void LeavesOutWhatCannotBePlaced()
    {
        var calls = new[] { Call(1), new DayCall(Seed.Visit("9999-12-31 23:00", 336, id: 2), 3) };

        var plan = _planner.Plan(Seed.State, calls);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { Seed.Id(1) }));
    }

    [Test]
    public void ProposesNothingForNoCalls() => Assert.That(_planner.Plan(Seed.State, []), Is.Empty);

    [Test]
    public void CostsWaitingAndLeavingOutByPriority()
    {
        var calls = new[] { Call(1, priority: 2), Call(2, priority: 3) };
        var stays = new[] { Seed.Stay("A", "2027-03-01 06:45", id: 1) };

        Assert.That(DayCost.Of(calls, stays), Is.EqualTo((2 * 45) + (3 * 4320)));
    }

    private static DayCall Call(int id, int priority = 1) =>
        new(Seed.Visit("2027-03-01 06:00", id: id), priority);

    private static (HarbourState State, DayCall[] Calls) CrowdedHarbour()
    {
        var state = Seed.State with
        {
            PlannedStays = [Seed.Stay("C", "2027-03-01 18:00", 6)],
            Closures = [new Closure(Seed.At("2027-03-02 06:00"), Seed.At("2027-03-02 08:00"), "Survey")],
        };
        var calls = Enumerable.Range(1, 20)
            .Select(id => new DayCall(
                Seed.Visit(
                    "2027-03-01 02:00",
                    hours: 2 + (id % 7),
                    length: 60 + (id * 3),
                    draught: 3.0m + (id % 5 * 0.6m),
                    power: id % 6 == 0,
                    id: id) with
                { RequestedArrival = Seed.At("2027-03-01 02:00").AddHours(id * 2) },
                1 + (id % 5)))
            .ToArray();
        return (state, calls);
    }

    private static void AssertValid(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var checker = new VisitPlanner();
        Assert.That(plan, Is.Not.Empty);
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var others = state with { PlannedStays = [.. state.PlannedStays, .. plan.Where(other => other != stay)] };
            var wait = stay.Arrival - visit.RequestedArrival;
            Assert.Multiple(() =>
            {
                Assert.That(checker.Check(others, visit, stay.BerthCode, stay.Arrival), Is.Empty);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(wait, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(wait.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            });
        }
    }
}
