using NUnit.Framework;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private const int LeftOutMinutes = 4320;

    private static readonly DayPlanner Planner = new();

    [TestCase("2027-03-01T10:00Z", 3, "B", "2027-03-01T16:45Z")]
    [TestCase("2027-03-01T08:00Z", 9, "A", "2027-03-01T08:00Z")]
    public void LoneCallGetsTheEarliestValidSlot(string requested, int hours, string berth, string arrival)
    {
        var call = Call(1, requested, hours, draught: 6.4m);

        var plan = Planner.Plan(Seed(), [call]);

        Assert.That(plan, Is.EqualTo(new[] { new PlannedStay(call.Visit.CallId, berth, Utc(arrival), call.Visit.Stay) }));
    }

    [Test]
    public void CallThatFitsNowhereIsLeftOutAndTheOthersArePlanned()
    {
        var tooLongForOneHighWater = Call(1, "2027-03-01T10:00Z", 5, draught: 6.4m);
        var tooLongForAnyBerth = Call(2, "2027-03-01T10:00Z", 3, length: 500);
        var fits = Call(3, "2027-03-01T10:00Z", 3);

        var plan = Planner.Plan(Seed(), [tooLongForOneHighWater, tooLongForAnyBerth, fits]);

        Assert.That(plan.Select(stay => stay.CallId), Is.EqualTo(new[] { fits.Visit.CallId }));
    }

    [Test]
    public void CallBeyondTheTideTableIsLeftOut()
    {
        Assert.That(Planner.Plan(Seed(), [Call(1, "2027-03-05T10:00Z", 3)]), Is.Empty);
    }

    [Test]
    public void NoCallsGiveAnEmptyPlan()
    {
        Assert.That(Planner.Plan(Seed(), []), Is.Empty);
    }

    [Test]
    public void UrgentCallGoesAheadOfAnEarlierRequest()
    {
        var oneBerth = Seed() with { Berths = [new Berth("C", 180, 9.0m, true)] };
        var routine = Call(1, "2027-03-01T08:00Z", 8, priority: 1);
        var urgent = Call(2, "2027-03-01T08:05Z", 8, priority: 5);

        var plan = Planner.Plan(oneBerth, [routine, urgent]);

        AssertValid(oneBerth, [routine, urgent], plan);
        Assert.That(plan.Single(stay => stay.CallId == urgent.Visit.CallId).Arrival, Is.EqualTo(urgent.Visit.RequestedArrival));
    }

    [Test]
    public void FixedStaysAndClosuresAreRespected()
    {
        var existing = new PlannedStay(Id(100), "C", Utc("2027-03-01T09:00Z"), TimeSpan.FromHours(6));
        var state = Seed() with
        {
            Berths = [new Berth("C", 180, 9.0m, true)],
            PlannedStays = [existing],
            Closures = [new Closure(Utc("2027-03-01T15:00Z"), Utc("2027-03-01T20:00Z"), "dredging")],
        };
        var call = Call(1, "2027-03-01T08:00Z", 2);

        var plan = Planner.Plan(state, [call]);

        AssertValid(state, [call], plan);
        // Before the fixed stay there is no room; after it the closure holds the channel until 20:00.
        Assert.That(plan.Single().Arrival, Is.EqualTo(Utc("2027-03-01T21:00Z")));
    }

    [Test]
    public void StaysOnEitherSideOfARuleChangeKeepTheLongerTurnaround()
    {
        var change = Utc("2027-03-01T12:00Z");
        var seed = Seed();
        var state = seed with
        {
            Berths = [new Berth("C", 180, 9.0m, true)],
            Rules = [seed.Rules[0] with { Turnaround = TimeSpan.FromHours(3) }, seed.Rules[0] with { ValidFrom = change }],
        };
        var first = Call(1, "2027-03-01T08:00Z", 3, priority: 5);
        var second = Call(2, "2027-03-01T12:00Z", 3);

        var plan = Planner.Plan(state, [first, second]);

        AssertValid(state, [first, second], plan);
        Assert.That(plan.Select(stay => stay.Arrival), Is.EqualTo(new[] { Utc("2027-03-01T08:00Z"), Utc("2027-03-01T14:00Z") }));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void BusyHarbourPlanIsValidAndCheaperThanFirstComeFirstServed(int seed)
    {
        var (state, calls) = BusyHarbour(seed);

        var plan = Planner.Plan(state, calls);

        AssertValid(state, calls, plan);
        Assert.That(Cost(calls, plan), Is.LessThan(Cost(calls, OneByOne(state, calls))));
    }

    [Test]
    public void SameInputGivesTheSamePlan()
    {
        var (state, calls) = BusyHarbour(4);

        Assert.That(Planner.Plan(state, calls), Is.EqualTo(Planner.Plan(state, calls)));
    }

    private static void AssertValid(HarbourState state, IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var checker = new VisitPlanner();
        var all = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        Assert.That(plan.Select(stay => stay.CallId), Is.Unique);
        Assert.Multiple(() =>
        {
            foreach (var stay in plan)
            {
                var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
                var wait = stay.Arrival - visit.RequestedArrival;
                Assert.That(wait, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(wait.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(checker.Check(all, visit, stay.BerthCode, stay.Arrival), Is.Empty);
            }
        });
    }

    private static double Cost(IReadOnlyList<DayCall> calls, IReadOnlyList<PlannedStay> plan) =>
        calls.Sum(call => call.Priority * (plan.SingleOrDefault(stay => stay.CallId == call.Visit.CallId) is { } stay
            ? (stay.Arrival - call.Visit.RequestedArrival).TotalMinutes
            : LeftOutMinutes));

    private static List<PlannedStay> OneByOne(HarbourState state, IReadOnlyList<DayCall> calls)
    {
        var suggester = new VisitPlanner();
        var added = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            var all = state with { PlannedStays = [.. state.PlannedStays, .. added] };
            if (suggester.Suggest(all, visit) is { } slot)
            {
                added.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return added;
    }

    /// <summary>Many calls over two days, with a fixed stay, a closure and new rules on the second day.</summary>
    private static (HarbourState State, List<DayCall> Calls) BusyHarbour(int seed)
    {
        var random = new Random(seed);
        var start = Utc("2027-03-01T00:00Z");
        var seeded = Seed();
        var tides = Enumerable.Range(0, 32)
            .Select(index => new TidePoint(start.AddHours(-6).AddMinutes(372 * index), index % 2 == 0 ? 0.8m : 4.2m))
            .ToList();
        var newRules = seeded.Rules[0] with
        {
            ValidFrom = start.AddHours(30),
            Turnaround = TimeSpan.FromMinutes(45),
            Transit = TimeSpan.FromMinutes(45),
        };
        var state = seeded with
        {
            Tides = tides,
            Rules = [seeded.Rules[0], newRules],
            Closures = [new Closure(start.AddHours(14), start.AddHours(17), "exercise")],
            PlannedStays = [new PlannedStay(Id(100), "C", start.AddHours(20), TimeSpan.FromHours(5))],
        };
        var calls = Enumerable.Range(1, 24)
            .Select(number => Call(
                number,
                start.AddMinutes(5 * random.Next(576)).ToString("O"),
                random.Next(2, 9),
                draught: random.Next(30, 61) / 10m,
                length: random.Next(40, 101),
                priority: random.Next(1, 6)))
            .ToList();
        return (state, calls);
    }

    private static DayCall Call(
        int number, string requested, int hours, decimal draught = 4, decimal length = 80, int priority = 1) =>
        new(new Visit(Id(number), length, draught, false, Utc(requested), TimeSpan.FromHours(hours)), priority);

    private static Guid Id(int number) => new(number, 0, 0, new byte[8]);

    private static DateTimeOffset Utc(string text) =>
        DateTimeOffset.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

    private static HarbourState Seed() => new(
        [new Berth("A", 120, 6.5m, true), new Berth("B", 90, 5.0m, false), new Berth("C", 180, 9.0m, true)],
        [
            new(Utc("2027-03-01T00:20Z"), 0.6m), new(Utc("2027-03-01T06:30Z"), 4.4m),
            new(Utc("2027-03-01T12:45Z"), 0.8m), new(Utc("2027-03-01T18:55Z"), 4.2m),
            new(Utc("2027-03-02T01:05Z"), 0.7m), new(Utc("2027-03-02T07:15Z"), 4.3m),
            new(Utc("2027-03-02T13:30Z"), 0.9m), new(Utc("2027-03-02T19:40Z"), 4.1m),
            new(Utc("2027-03-03T01:50Z"), 0.8m), new(Utc("2027-03-03T08:00Z"), 4.2m),
            new(Utc("2027-03-03T14:15Z"), 1.0m), new(Utc("2027-03-03T20:25Z"), 4.0m),
            new(Utc("2027-03-04T02:35Z"), 0.9m),
        ],
        [new HarbourRules(Utc("2027-01-01T00:00Z"), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60))],
        [],
        []);
}
