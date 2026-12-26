using NUnit.Framework;

namespace SlackWater.Domain.Tests;

[TestFixture]
public sealed class DayPlannerTests
{
    private const int LeftOutMinutes = 4320;
    private static readonly VisitPlanner Rulebook = new();
    private static readonly DateTimeOffset Morning = new(2027, 3, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly HarbourRules SeedRules = new(
        new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    private static readonly HarbourState Harbour = new(
        [new("A", 120, 6.5m, true), new("B", 90, 5.0m, false), new("C", 180, 9.0m, true)],
        Tides(),
        [SeedRules],
        [],
        []);

    private static readonly HarbourState OneBerth = Harbour with { Berths = [Harbour.Berths[2]] };

    [Test]
    public void Plan_WithoutCalls_IsEmpty() => Assert.That(Plan(Harbour), Is.Empty);

    [Test]
    public void Plan_SingleCall_TakesTheSuggestedArrival()
    {
        var call = Call(1, 6.4m, new(2027, 3, 1, 10, 0, 0, TimeSpan.Zero), 3, 1);

        var stay = Plan(Harbour, call).Single();

        Assert.That(stay.Arrival, Is.EqualTo(new DateTimeOffset(2027, 3, 1, 16, 45, 0, TimeSpan.Zero)));
        Assert.That(stay.Stay, Is.EqualTo(call.Visit.Stay));
        Assert.That(stay.CallId, Is.EqualTo(call.Visit.CallId));
    }

    [Test]
    public void Plan_CallThatNeverFits_IsLeftOut()
    {
        var tooLongForTheTide = Call(1, 6.4m, new(2027, 3, 1, 10, 0, 0, TimeSpan.Zero), 5, 5);
        var easy = Call(2, 3.0m, Morning, 3, 1);

        var plan = Plan(Harbour, tooLongForTheTide, easy);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { easy.Visit.CallId }));
    }

    [Test]
    public void Plan_CallThatAlreadyHasAFixedStay_IsNotPlannedAgain()
    {
        var call = Call(1, 3.0m, Morning, 3, 1);
        var state = Harbour with { PlannedStays = [new(call.Visit.CallId, "A", Morning, call.Visit.Stay)] };

        Assert.That(Plan(state, call), Is.Empty);
    }

    [Test]
    public void Plan_LatestArrivalOfTheSearch_IsStillUsed()
    {
        var blocked = new Closure(Morning.AddHours(-1), Morning.AddHours(47), "Dredging");
        var call = Call(1, 3.0m, Morning, 3, 1);

        var atTheLimit = Plan(Harbour with { Closures = [blocked] }, call);
        var pastTheLimit = Plan(Harbour with { Closures = [blocked with { To = blocked.To.AddMinutes(1) }] }, call);

        Assert.That(atTheLimit.Single().Arrival, Is.EqualTo(Morning.AddHours(48)));
        Assert.That(pastTheLimit, Is.Empty);
    }

    [Test]
    public void Plan_UrgentCallThatAsksLater_GoesFirst()
    {
        var patient = Call(1, 3.0m, Morning, 12, 1);
        var urgent = Call(2, 3.0m, Morning.AddMinutes(30), 2, 5);

        var plan = Plan(OneBerth, patient, urgent);

        Assert.That(ArrivalOf(plan, urgent), Is.EqualTo(Morning.AddMinutes(30)));
        Assert.That(ArrivalOf(plan, patient), Is.EqualTo(Morning.AddMinutes(30 + 120 + 120)));
    }

    [Test]
    public void Plan_CallsUnderDifferentRules_KeepTheLongerTurnaround()
    {
        var change = Morning.AddHours(4);
        var state = OneBerth with { Rules = [SeedRules, SeedRules with { ValidFrom = change, Turnaround = TimeSpan.FromHours(3) }] };
        var first = Call(1, 3.0m, Morning, 3, 5);
        var second = Call(2, 3.0m, change, 3, 1);

        var plan = Plan(state, first, second);

        Assert.That(ArrivalOf(plan, first), Is.EqualTo(Morning));
        Assert.That(ArrivalOf(plan, second), Is.EqualTo(Morning.AddHours(6)));
    }

    [Test]
    public void Plan_BusyHarbour_IsValidCheapRepeatableAndInTime()
    {
        var (state, calls) = BusyHarbour();
        var before = Environment.CpuUsage.TotalTime;

        var plan = Plan(state, calls);

        var used = Environment.CpuUsage.TotalTime - before;
        Assert.That(used, Is.LessThan(TimeSpan.FromSeconds(10)));
        AssertValid(state, calls, plan);
        Assert.That(Cost(calls, plan), Is.LessThan(0.8 * Cost(calls, OneByOne(state, calls))));
        Assert.That(Plan(state, calls), Is.EqualTo(plan));
    }

    private static IReadOnlyList<PlannedStay> Plan(HarbourState state, params DayCall[] calls) => new DayPlanner().Plan(state, calls);

    private static DateTimeOffset ArrivalOf(IReadOnlyList<PlannedStay> plan, DayCall call) =>
        plan.Single(stay => stay.CallId == call.Visit.CallId).Arrival;

    private static void AssertValid(HarbourState state, DayCall[] calls, IReadOnlyList<PlannedStay> plan)
    {
        var visits = calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);
        var complete = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in plan)
        {
            var visit = visits[stay.CallId];
            var wait = stay.Arrival - visit.RequestedArrival;
            Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
            Assert.That(wait, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
            Assert.That(wait.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            Assert.That(Rulebook.Check(complete, visit, stay.BerthCode, stay.Arrival), Is.Empty);
        }
    }

    private static List<PlannedStay> OneByOne(HarbourState state, DayCall[] calls)
    {
        var plan = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            var current = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
            if (Rulebook.Suggest(current, visit) is { } slot)
            {
                plan.Add(new(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return plan;
    }

    private static double Cost(DayCall[] calls, IReadOnlyList<PlannedStay> plan)
    {
        var arrivals = plan.ToDictionary(stay => stay.CallId, stay => stay.Arrival);
        return calls.Sum(call => call.Priority * (arrivals.TryGetValue(call.Visit.CallId, out var arrival)
            ? (arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));
    }

    private static (HarbourState State, DayCall[] Calls) BusyHarbour()
    {
        var random = new Random(5);
        var calls = Enumerable.Range(1, 40)
            .Select(number => Call(
                number,
                3.0m + (random.Next(35) / 10m),
                Morning.AddMinutes(random.Next(2880)),
                random.Next(2, 13),
                random.Next(1, 6),
                50 + random.Next(100)))
            .ToArray();
        var state = Harbour with
        {
            Rules = [SeedRules, SeedRules with { ValidFrom = Morning.AddHours(30), Turnaround = TimeSpan.FromMinutes(45), Transit = TimeSpan.FromMinutes(40) }],
            Closures = [new(Morning.AddHours(20), Morning.AddHours(23), "Dredging")],
            PlannedStays = [new(new Guid(99, 0, 0, new byte[8]), "C", Morning.AddHours(10), TimeSpan.FromHours(6))],
        };
        return (state, calls);
    }

    private static DayCall Call(int number, decimal draught, DateTimeOffset requested, int hours, int priority, decimal length = 80) =>
        new(new(new Guid(number, 0, 0, new byte[8]), length, draught, false, requested, TimeSpan.FromHours(hours)), priority);

    private static TidePoint[] Tides()
    {
        var firstLow = new DateTimeOffset(2027, 3, 1, 0, 20, 0, TimeSpan.Zero);
        decimal[] heights = [0.6m, 4.4m, 0.8m, 4.2m, 0.7m, 4.3m, 0.9m, 4.1m, 0.8m, 4.2m, 1.0m, 4.0m, 0.9m, 4.1m, 0.8m, 4.2m, 0.9m, 4.3m, 0.8m, 4.2m];
        return [.. heights.Select((height, index) => new TidePoint(firstLow.AddMinutes((745 * (index / 2)) + (370 * (index % 2))), height))];
    }
}
