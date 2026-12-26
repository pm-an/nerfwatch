using System.Diagnostics;
using NUnit.Framework;
using static SlackWater.Domain.Tests.TestHarbour;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private readonly DayPlanner _planner = new();

    [Test]
    public void NoCallsGiveNoStays() => Assert.That(_planner.Plan(Deep("A"), []), Is.Empty);

    [Test]
    public void ASingleShipWaitsForTheWaterAndTakesTheShortestBerth()
    {
        var call = Call(1, At(10), 3, draught: 6.4m);

        var stays = _planner.Plan(Seed(), [call]);

        Assert.That(stays, Is.EqualTo(new[] { new PlannedStay(Id(1), "B", At(16, 45), TimeSpan.FromHours(3)) }));
    }

    [Test]
    public void AShipThatNoTideCanTakeIsLeftOut()
    {
        var stays = _planner.Plan(Seed(), [Call(1, At(10), 5, draught: 6.4m), Call(2, At(10), 3)]);

        Assert.That(stays.Select(stay => stay.CallId), Is.EqualTo(new[] { Id(2) }));
    }

    [Test]
    public void TheDearerShipGetsTheContestedTime()
    {
        var stays = _planner.Plan(Deep("A"), [Call(1, At(10), 4, priority: 1), Call(2, At(10), 4, priority: 5)]);

        Assert.Multiple(() =>
        {
            Assert.That(ArrivalOf(stays, 2), Is.EqualTo(At(10)));
            Assert.That(ArrivalOf(stays, 1), Is.EqualTo(At(16)));
        });
    }

    [Test]
    public void AnEarlierShipWaitsWhenThatCostsTheHarbourLess()
    {
        var stays = _planner.Plan(Deep("A"), [Call(1, At(10), 12, priority: 1), Call(2, At(11), 2, priority: 5)]);

        Assert.Multiple(() =>
        {
            Assert.That(ArrivalOf(stays, 2), Is.EqualTo(At(11)));
            Assert.That(ArrivalOf(stays, 1), Is.EqualTo(At(15)));
        });
    }

    [Test]
    public void ShipsAtDifferentBerthsTakeTheChannelInTurn()
    {
        var stays = _planner.Plan(Deep("A", "B"), [Call(1, At(10), 4, priority: 2), Call(2, At(10), 6)]);

        Assert.Multiple(() =>
        {
            Assert.That(ArrivalOf(stays, 1), Is.EqualTo(At(10)));
            Assert.That(ArrivalOf(stays, 2), Is.EqualTo(At(11)));
        });
    }

    [Test]
    public void FixedStaysStayAndAreWorkedAround()
    {
        var state = Deep("A") with { PlannedStays = [new PlannedStay(Id(9), "A", At(10), TimeSpan.FromHours(4))] };

        var stays = _planner.Plan(state, [Call(1, At(10), 4)]);

        Assert.That(stays, Is.EqualTo(new[] { new PlannedStay(Id(1), "A", At(16), TimeSpan.FromHours(4)) }));
    }

    [Test]
    public void NoTransitOverlapsAClosure()
    {
        var state = Deep("A") with { Closures = [new Closure(At(8), At(12), "dredging")] };

        var stays = _planner.Plan(state, [Call(1, At(10), 4)]);

        Assert.That(ArrivalOf(stays, 1), Is.EqualTo(At(13)));
    }

    [Test]
    public void TheLongerTurnaroundHoldsBetweenShipsUnderDifferentRules()
    {
        var slow = Rules with { Turnaround = TimeSpan.FromHours(3) };
        var quick = Rules with { ValidFrom = At(12), Turnaround = TimeSpan.Zero };
        var state = Deep("A") with { Rules = [slow, quick] };

        var stays = _planner.Plan(state, [Call(1, At(10), 4, priority: 5), Call(2, At(14), 4)]);

        Assert.Multiple(() =>
        {
            Assert.That(ArrivalOf(stays, 1), Is.EqualTo(At(10)));
            Assert.That(ArrivalOf(stays, 2), Is.EqualTo(At(17)));
        });
    }

    [Test]
    public void EveryAddedStayOfACrowdedHarbourIsValid([Values(1, 2, 3)] int seed)
    {
        var (state, calls) = Crowded(seed, 40);

        var stays = _planner.Plan(state, calls);

        var rules = new VisitPlanner();
        var whole = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
        Assert.That(stays.Select(stay => stay.CallId), Is.Unique);
        Assert.Multiple(() =>
        {
            foreach (var stay in stays)
            {
                var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
                var wait = stay.Arrival - visit.RequestedArrival;
                Assert.That(rules.Check(whole, visit, stay.BerthCode, stay.Arrival), Is.Empty);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(wait, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(wait.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            }
        });
    }

    [Test]
    public void ACrowdedHarbourWaitsMuchLessThanFirstComeFirstServed()
    {
        var (state, calls) = Crowded(4, 30);

        var cost = Cost(calls, _planner.Plan(state, calls));

        Assert.That(cost, Is.LessThan(Cost(calls, OneByOne(state, calls)) * 0.8));
    }

    [Test]
    public void TheSameInputGivesTheSamePlan()
    {
        var (state, calls) = Crowded(5, 30);

        Assert.That(new DayPlanner().Plan(state, calls), Is.EqualTo(_planner.Plan(state, calls)));
    }

    [Test]
    public void TheLargestHarbourIsPlannedInTimeEvenWithALongTideTable()
    {
        var (state, calls) = Crowded(6, 40, tideDays: 365);
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;

        _planner.Plan(state, calls);

        process.Refresh();
        Assert.That(process.TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    /// <summary>The seed harbour of the specification.</summary>
    private static HarbourState Seed() => new(
        [new("A", 120m, 6.5m, true), new("B", 90m, 5.0m, false), new("C", 180m, 9.0m, true)],
        [
            new(At(0, 20), 0.6m), new(At(6, 30), 4.4m), new(At(12, 45), 0.8m), new(At(18, 55), 4.2m),
            new(At(25, 5), 0.7m), new(At(31, 15), 4.3m), new(At(37, 30), 0.9m), new(At(43, 40), 4.1m),
            new(At(49, 50), 0.8m), new(At(56), 4.2m), new(At(62, 15), 1.0m), new(At(68, 25), 4.0m),
            new(At(74, 35), 0.9m),
        ],
        [Rules],
        [],
        []);

    private static DateTimeOffset ArrivalOf(IReadOnlyList<PlannedStay> stays, int id) =>
        stays.Single(stay => stay.CallId == Id(id)).Arrival;

    private static double Cost(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays) =>
        calls.Sum(call => call.Priority
            * (stays.SingleOrDefault(stay => stay.CallId == call.Visit.CallId) is { } stay
                ? (stay.Arrival - call.Visit.RequestedArrival).TotalMinutes
                : 4320));

    private static List<PlannedStay> OneByOne(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var rules = new VisitPlanner();
        var added = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            var taken = state with { PlannedStays = [.. state.PlannedStays, .. added] };
            if (rules.Suggest(taken, visit) is { } slot)
            {
                added.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return added;
    }
}
