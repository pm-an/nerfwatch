using NUnit.Framework;

namespace SlackWater.Domain.Tests;

[TestFixture]
[Parallelizable(ParallelScope.All)]
public sealed class DayPlannerTests
{
    private static readonly DateTimeOffset Morning = new(2027, 3, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly HarbourRules Rules =
        new(Morning.AddYears(-1), 5.0m, 1.0m, 0.3m, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));

    // The water always stands at 3 metres, so only berths, channel and closures matter.
    private static readonly HarbourState OneBerth = new(
        [new Berth("A", 120, 6.5m, true)],
        [new TidePoint(Morning.AddDays(-2), 3m), new TidePoint(Morning.AddDays(7), 3m)],
        [Rules],
        [],
        []);

    [Test]
    public void Plan_without_calls_is_empty()
    {
        Assert.That(new DayPlanner().Plan(OneBerth, []), Is.Empty);
    }

    [Test]
    public void Single_call_gets_its_requested_arrival()
    {
        var call = Call(Morning, hours: 3);

        var plan = new DayPlanner().Plan(OneBerth, [call]);

        Assert.That(plan, Is.EqualTo(new[] { Stay(call, Morning) }));
    }

    [Test]
    public void Tide_moves_a_deep_ship_to_the_next_high_water()
    {
        var state = OneBerth with
        {
            Tides =
            [
                new TidePoint(new DateTimeOffset(2027, 3, 1, 6, 30, 0, TimeSpan.Zero), 4.4m),
                new TidePoint(new DateTimeOffset(2027, 3, 1, 12, 45, 0, TimeSpan.Zero), 0.8m),
                new TidePoint(new DateTimeOffset(2027, 3, 1, 18, 55, 0, TimeSpan.Zero), 4.2m),
                new TidePoint(new DateTimeOffset(2027, 3, 2, 1, 5, 0, TimeSpan.Zero), 0.7m),
            ],
        };
        var visit = new Visit(Guid.NewGuid(), 80, 6.4m, false, Morning.AddHours(2), TimeSpan.FromHours(3));

        var plan = new DayPlanner().Plan(state, [new DayCall(visit, 1)]);

        Assert.That(plan.Single().Arrival, Is.EqualTo(new DateTimeOffset(2027, 3, 1, 16, 45, 0, TimeSpan.Zero)));
    }

    [Test]
    public void Urgent_short_stay_goes_before_an_earlier_long_one()
    {
        var early = Call(Morning, hours: 10, priority: 1);
        var urgent = Call(Morning.AddHours(1), hours: 2, priority: 5);

        var plan = new DayPlanner().Plan(OneBerth, [early, urgent]);

        Assert.That(plan, Is.EquivalentTo(new[] { Stay(urgent, Morning.AddHours(1)), Stay(early, Morning.AddHours(5)) }));
    }

    [Test]
    public void Call_that_fits_no_berth_is_left_out()
    {
        var fits = Call(Morning, hours: 3);
        var tooLong = fits with { Visit = fits.Visit with { CallId = Guid.NewGuid(), VesselLength = 110 } };

        var plan = new DayPlanner().Plan(OneBerth, [tooLong, fits]);

        Assert.That(plan, Is.EqualTo(new[] { Stay(fits, Morning) }));
    }

    [TestCase(47 * 60, ExpectedResult = 48 * 60)]
    [TestCase((47 * 60) + 5, ExpectedResult = null)]
    public int? Arrival_is_at_most_48_hours_late(int closedMinutes)
    {
        var state = OneBerth with { Closures = [new Closure(Morning.AddHours(-2), Morning.AddMinutes(closedMinutes), "Dredging")] };

        var plan = new DayPlanner().Plan(state, [Call(Morning, hours: 3)]);

        return (int?)(plan.SingleOrDefault()?.Arrival - Morning)?.TotalMinutes;
    }

    [Test]
    public void Fixed_stay_keeps_its_berth()
    {
        var planned = new PlannedStay(Guid.NewGuid(), "A", Morning, TimeSpan.FromHours(4));
        var call = Call(Morning.AddHours(1), hours: 2, priority: 5);

        var plan = new DayPlanner().Plan(OneBerth with { PlannedStays = [planned] }, [call]);

        Assert.That(plan, Is.EqualTo(new[] { Stay(call, Morning.AddHours(6)) }));
    }

    [Test]
    public void Call_is_planned_at_most_once()
    {
        var waiting = Call(Morning.AddDays(1), hours: 2);
        var planned = Call(Morning, hours: 2);

        var plan = new DayPlanner().Plan(OneBerth with { PlannedStays = [Stay(planned, Morning)] }, [planned, waiting, waiting]);

        Assert.That(plan, Is.EqualTo(new[] { Stay(waiting, Morning.AddDays(1)) }));
    }

    [TestCase(180, 30)]
    [TestCase(30, 180)]
    public void Longer_turnaround_of_two_rule_versions_separates_stays(int turnaroundBefore, int turnaroundAfter)
    {
        var state = OneBerth with
        {
            Rules =
            [
                Rules with { ValidFrom = Morning.AddHours(3), Turnaround = TimeSpan.FromMinutes(turnaroundAfter) },
                Rules with { Turnaround = TimeSpan.FromMinutes(turnaroundBefore) },
            ],
        };
        var first = Call(Morning, hours: 2, priority: 5);
        var second = Call(Morning.AddHours(2), hours: 2, priority: 1);

        var plan = new DayPlanner().Plan(state, [first, second]);

        Assert.That(plan, Is.EquivalentTo(new[] { Stay(first, Morning), Stay(second, Morning.AddHours(5)) }));
    }

    [TestCase(1, 3, 40)]
    [TestCase(2, 6, 30)]
    [TestCase(3, 4, 18)]
    public void Busy_harbour_gets_a_valid_plan_that_beats_placing_calls_one_by_one(int seed, int berthCount, int callCount)
    {
        var (state, calls) = new HarbourGenerator(seed).Create(berthCount, callCount);

        var plan = new DayPlanner().Plan(state, calls);

        Assert.Multiple(() =>
        {
            Assert.That(BrokenRules(state, calls, plan), Is.Empty);
            Assert.That(Delays(calls, plan), Is.All.Matches<TimeSpan>(IsAllowedDelay));
            Assert.That(Cost(calls, plan), Is.LessThan(0.9 * Cost(calls, OneByOne(state, calls))));
        });
    }

    [Test]
    public void Same_input_gives_the_same_plan()
    {
        var (state, calls) = new HarbourGenerator(4).Create(berthCount: 3, callCount: 18);

        Assert.That(new DayPlanner().Plan(state, calls), Is.EqualTo(new DayPlanner().Plan(state, calls)));
    }

    private static DayCall Call(DateTimeOffset requested, int hours, int priority = 1) =>
        new(new Visit(Guid.NewGuid(), 80, 4m, false, requested, TimeSpan.FromHours(hours)), priority);

    private static PlannedStay Stay(DayCall call, DateTimeOffset arrival) => new(call.Visit.CallId, "A", arrival, call.Visit.Stay);

    private static List<string> BrokenRules(HarbourState state, List<DayCall> calls, IReadOnlyList<PlannedStay> plan)
    {
        var planned = state with { PlannedStays = [.. state.PlannedStays, .. plan] };
        return [.. plan.SelectMany(stay => new VisitPlanner().Check(planned, VisitOf(calls, stay), stay.BerthCode, stay.Arrival))];
    }

    private static IEnumerable<TimeSpan> Delays(List<DayCall> calls, IReadOnlyList<PlannedStay> plan) =>
        plan.Select(stay => stay.Arrival - VisitOf(calls, stay).RequestedArrival);

    private static bool IsAllowedDelay(TimeSpan delay) =>
        delay >= TimeSpan.Zero && delay <= TimeSpan.FromHours(48) && delay.Ticks % TimeSpan.FromMinutes(5).Ticks == 0;

    private static Visit VisitOf(List<DayCall> calls, PlannedStay stay) =>
        calls.Single(call => call.Visit.CallId == stay.CallId && call.Visit.Stay == stay.Stay).Visit;

    private static double Cost(List<DayCall> calls, IReadOnlyList<PlannedStay> plan) =>
        calls.Sum(call => call.Priority
            * (plan.SingleOrDefault(stay => stay.CallId == call.Visit.CallId)?.Arrival - call.Visit.RequestedArrival ?? TimeSpan.FromMinutes(4320)).TotalMinutes);

    private static List<PlannedStay> OneByOne(HarbourState state, List<DayCall> calls)
    {
        var plan = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            if (new VisitPlanner().Suggest(state with { PlannedStays = [.. state.PlannedStays, .. plan] }, visit) is { } slot)
            {
                plan.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return plan;
    }
}
