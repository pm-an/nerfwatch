using System.Diagnostics;
using NUnit.Framework;

namespace SlackWater.Domain.Tests;

[Parallelizable(ParallelScope.Children)]
public sealed class DayPlannerTests
{
    private static readonly DateTimeOffset Midnight = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Berth OnlyBerth = new("A", 120, 6.5m, true);
    private static readonly HarbourRules Rules = CreateRules(Midnight.AddDays(-1), turnaroundMinutes: 30);

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void Plan_RandomHarbour_KeepsEveryRuleAndCostsLessThanOneByOne(int seed)
    {
        var (state, calls) = RandomHarbour.Create(seed);

        var stays = new DayPlanner().Plan(state, calls);

        AssertValid(state, calls, stays);
        Assert.That(CostOf(calls, stays), Is.LessThan(CostOf(calls, OneByOne.Plan(state, calls))));
    }

    [Test]
    public void Plan_SameInputTwice_GivesTheSamePlan()
    {
        var (state, calls) = RandomHarbour.Create(5);

        var plans = new[] { new DayPlanner().Plan(state, calls), new DayPlanner().Plan(state, calls) };

        Assert.That(plans[1], Is.EqualTo(plans[0]));
    }

    [Test]
    [NonParallelizable]
    public void Plan_LargestHarbour_StaysWithinTheProcessorTimeLimit()
    {
        var (state, calls) = RandomHarbour.CreateLargest();
        using var process = Process.GetCurrentProcess();
        var before = process.TotalProcessorTime;

        var stays = new DayPlanner().Plan(state, calls);

        process.Refresh();
        Assert.That(process.TotalProcessorTime - before, Is.LessThan(TimeSpan.FromSeconds(10)));
        AssertValid(state, calls, stays);
    }

    [TestCase(10, 3, "B", 16.75)]
    [TestCase(8, 9, "A", 8)]
    public void Plan_SingleCallOnTheSeed_TakesTheSuggestedSlot(double requested, double stay, string berth, double arrival)
    {
        var call = CreateCall(requested, stay, draught: 6.4m);

        var stays = new DayPlanner().Plan(SeedHarbour(), [call]);

        Assert.That(stays, Is.EqualTo(new[] { StayOf(call, arrival) with { BerthCode = berth } }));
    }

    [Test]
    public void Plan_CallThatFitsNowhere_IsLeftOut() =>
        Assert.That(new DayPlanner().Plan(SeedHarbour(), [CreateCall(10, 5, draught: 6.4m)]), Is.Empty);

    [Test]
    public void Plan_NoCalls_IsEmpty() =>
        Assert.That(new DayPlanner().Plan(SeedHarbour(), []), Is.Empty);

    [Test]
    public void Plan_UrgentCallAsksSlightlyLater_GoesFirst()
    {
        var patient = CreateCall(8, 10, priority: 1);
        var urgent = CreateCall(8.25, 2, priority: 5);

        var stays = new DayPlanner().Plan(DeepHarbour(48, Rules), [patient, urgent]);

        Assert.That(stays, Is.EquivalentTo(new[] { StayOf(urgent, 8.25), StayOf(patient, 12.25) }));
    }

    [Test]
    public void Plan_RoomForOneCallOnly_LeavesOutTheLessUrgentOne()
    {
        var patient = CreateCall(8, 10, priority: 1);
        var urgent = CreateCall(9, 10, priority: 5);

        var stays = new DayPlanner().Plan(DeepHarbour(24, Rules), [patient, urgent]);

        Assert.That(stays, Is.EqualTo(new[] { StayOf(urgent, 9) }));
    }

    [Test]
    public void Plan_NewRulesShortenTheTurnaround_EarlierAddedStayKeepsItsOwn()
    {
        var first = CreateCall(8, 2, priority: 5);
        var second = CreateCall(9, 2, priority: 1);

        var stays = new DayPlanner().Plan(HarbourWithShorterTurnaroundFromNine(), [first, second]);

        Assert.That(stays, Is.EquivalentTo(new[] { StayOf(first, 8), StayOf(second, 13) }));
    }

    [Test]
    public void Plan_NewRulesShortenTheTurnaround_FixedStayDoesNotAskForItsOwn()
    {
        var fixedStay = StayOf(CreateCall(8, 2), 8);
        var call = CreateCall(9, 2);

        var stays = new DayPlanner().Plan(HarbourWithShorterTurnaroundFromNine() with { PlannedStays = [fixedStay] }, [call]);

        Assert.That(stays, Is.EqualTo(new[] { StayOf(call, 12) }));
    }

    [TestCase(48, true)]
    [TestCase(48.05, false)]
    public void Plan_HarbourOpensLate_WaitsAtMostFortyEightHours(double hoursUntilFirstArrival, bool isPlanned)
    {
        var call = CreateCall(8, 2);
        var opening = At(8 + hoursUntilFirstArrival) - Rules.Transit;
        var state = DeepHarbour(96, Rules) with { Closures = [new Closure(Midnight, opening, "Ice")] };

        var stays = new DayPlanner().Plan(state, [call]);

        Assert.That(stays, Is.EqualTo(isPlanned ? new[] { StayOf(call, 56) } : []));
    }

    private static void AssertValid(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var planner = new VisitPlanner();
        var planned = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
        Assert.That(stays.Select(stay => stay.CallId), Is.Unique);
        Assert.Multiple(() =>
        {
            foreach (var stay in stays)
            {
                var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
                var delay = stay.Arrival - visit.RequestedArrival;
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(delay.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
                Assert.That(planner.Check(planned, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            }
        });
    }

    private static double CostOf(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> stays) =>
        calls.Sum(call => call.Priority * (stays.SingleOrDefault(stay => stay.CallId == call.Visit.CallId) is { } stay
            ? (stay.Arrival - call.Visit.RequestedArrival).TotalMinutes
            : 4320));

    private static DateTimeOffset At(double hours) => Midnight.AddHours(hours);

    private static DayCall CreateCall(double requested, double stay, int priority = 1, decimal draught = 4) =>
        new(new Visit(Guid.NewGuid(), 80, draught, false, At(requested), TimeSpan.FromHours(stay)), priority);

    private static PlannedStay StayOf(DayCall call, double arrival) =>
        new(call.Visit.CallId, OnlyBerth.Code, At(arrival), call.Visit.Stay);

    private static HarbourRules CreateRules(DateTimeOffset validFrom, int turnaroundMinutes) =>
        new(validFrom, 5, 1, 0.3m, TimeSpan.FromMinutes(turnaroundMinutes), TimeSpan.FromMinutes(60));

    /// <summary>One berth and always enough water, known for the given number of hours.</summary>
    private static HarbourState DeepHarbour(int hours, params HarbourRules[] rules) =>
        new([OnlyBerth], [new TidePoint(Midnight, 4), new TidePoint(At(hours), 4)], rules, [], []);

    private static HarbourState HarbourWithShorterTurnaroundFromNine() =>
        DeepHarbour(48, CreateRules(Midnight.AddDays(-1), turnaroundMinutes: 180), CreateRules(At(9), turnaroundMinutes: 30));

    private static HarbourState SeedHarbour() => new(
        [OnlyBerth, new Berth("B", 90, 5, false), new Berth("C", 180, 9, true)],
        [
            new TidePoint(Midnight.AddMinutes(20), 0.6m),
            new TidePoint(At(6.5), 4.4m),
            new TidePoint(At(12.75), 0.8m),
            new TidePoint(Midnight.AddMinutes(1135), 4.2m),
            new TidePoint(Midnight.AddMinutes(1505), 0.7m),
            new TidePoint(At(31.25), 4.3m),
            new TidePoint(At(37.5), 0.9m),
            new TidePoint(Midnight.AddMinutes(2620), 4.1m),
            new TidePoint(Midnight.AddMinutes(2990), 0.8m),
            new TidePoint(At(56), 4.2m),
            new TidePoint(At(62.25), 1.0m),
            new TidePoint(Midnight.AddMinutes(4105), 4.0m),
            new TidePoint(Midnight.AddMinutes(4475), 0.9m),
        ],
        [Rules], [], []);
}
