using System.Diagnostics;
using static SlackWater.Domain.Tests.TestHarbour;

namespace SlackWater.Domain.Tests;

internal sealed class DayPlannerTests
{
    private readonly DayPlanner _planner = new();
    private readonly VisitPlanner _rules = new();

    [Test]
    public void Plan_LetsTheMoreImportantShipGoFirst()
    {
        // Both want the only berth that is long enough, the less important one a little earlier.
        var minor = new DayCall(Ship("2027-03-01 08:00", hours: 10, length: 150), 1);
        var major = new DayCall(Ship("2027-03-01 08:30", hours: 2, length: 150), 5);

        var stays = _planner.Plan(Seed, [minor, major]).ToDictionary(stay => stay.CallId);

        Assert.That(stays[major.Visit.CallId].Arrival, Is.EqualTo(major.Visit.RequestedArrival));
        Assert.That(stays[minor.Visit.CallId].Arrival, Is.EqualTo(At("2027-03-01 12:30")));
    }

    [Test]
    public void Plan_WaitsWithAShipWhenThatLetsMoreOthersIn()
    {
        // Placed one by one, the long stay takes the berth first and the four short ones wait for it.
        var calls = new List<DayCall> { new(Ship("2027-03-01 07:00", hours: 12, length: 150), 1) };
        calls.AddRange(Enumerable.Range(0, 4).Select(_ => new DayCall(Ship("2027-03-01 07:05", hours: 2, length: 150), 1)));

        var stays = _planner.Plan(Seed, calls);

        Assert.That(stays.MaxBy(stay => stay.Arrival)?.CallId, Is.EqualTo(calls[0].Visit.CallId));
        Assert.That(DayPlanCost.Of(calls, stays), Is.LessThan(DayPlanCost.Of(calls, PlaceOneByOne(Seed, calls))));
    }

    [Test]
    public void Plan_LeavesOutWhatNeverFits()
    {
        var fits = new DayCall(Ship("2027-03-01 08:00"), 1);
        var tooLong = new DayCall(Ship("2027-03-01 08:00", length: 170), 5);

        Assert.That(_planner.Plan(Seed, [tooLong, fits]).Select(stay => stay.CallId), Is.EqualTo(new[] { fits.Visit.CallId }));
    }

    [Test]
    public void Plan_IsEmptyWithoutCallsOrTides()
    {
        Assert.That(_planner.Plan(Seed, []), Is.Empty);
        Assert.That(_planner.Plan(Seed with { Tides = [] }, [new DayCall(Ship("2027-03-01 08:00"), 1)]), Is.Empty);
    }

    [Test]
    public void Plan_IsTheSameForTheSameInput()
    {
        var (state, calls) = GeneratedHarbour.Create(seed: 5, callCount: 10, minuteStep: 5);

        Assert.That(new DayPlanner().Plan(state, calls), Is.EqualTo(_planner.Plan(state, calls)));
    }

    // Times on whole minutes and on seconds do not fall together with the 5-minute steps of other ships.
    [TestCase(1, 8, 5.0)]
    [TestCase(2, 10, 5.0)]
    [TestCase(3, 10, 1.0)]
    [TestCase(4, 10, 0.55)]
    public void Plan_KeepsEveryRuleAndBeatsPlacingOneByOne(int seed, int callCount, double minuteStep)
    {
        var (state, calls) = GeneratedHarbour.Create(seed, callCount, minuteStep);

        var stays = _planner.Plan(state, calls);

        AssertValid(state, calls, stays);
        Assert.That(DayPlanCost.Of(calls, stays), Is.LessThan(DayPlanCost.Of(calls, PlaceOneByOne(state, calls))));
    }

    [Test]
    public void Plan_OfTheLargestHarbourStaysWithinItsTime()
    {
        var (state, calls) = GeneratedHarbour.Create(seed: 6, callCount: 40, minuteStep: 5);
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;

        var stays = _planner.Plan(state, calls);

        process.Refresh();
        Assert.That(process.TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
        AssertValid(state, calls, stays);
    }

    private void AssertValid(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var visits = calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);
        var together = state.With([.. stays]);
        Assert.That(stays.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in stays)
        {
            var visit = visits[stay.CallId];
            var waited = stay.Arrival - visit.RequestedArrival;
            Assert.That(_rules.Check(together, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            Assert.That(waited, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(waited.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
        }
    }

    private List<PlannedStay> PlaceOneByOne(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        List<PlannedStay> stays = [];
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            if (_rules.Suggest(state.With([.. stays]), visit) is { } slot)
            {
                stays.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return stays;
    }
}
