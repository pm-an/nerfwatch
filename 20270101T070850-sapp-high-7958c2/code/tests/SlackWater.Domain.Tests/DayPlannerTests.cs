using static SlackWater.Domain.Tests.TestHarbour;

namespace SlackWater.Domain.Tests;

public class DayPlannerTests
{
    private static readonly TimeSpan _step = TimeSpan.FromMinutes(5);

    private readonly DayPlanner _dayPlanner = new();
    private readonly VisitPlanner _visitPlanner = new();

    [Test]
    public void Without_calls_the_plan_is_empty() => Assert.That(_dayPlanner.Plan(Seed, []), Is.Empty);

    [Test]
    public void Single_call_gets_its_suggested_slot()
    {
        var visit = Visit("2027-03-01 10:00", 3, 6.4m);

        var stays = _dayPlanner.Plan(Seed, [new DayCall(visit, 3)]);

        Assert.That(stays, Is.EqualTo(new[] { new PlannedStay(visit.CallId, "B", At("2027-03-01 16:45"), visit.Stay) }));
    }

    [Test]
    public void Call_that_fits_nowhere_is_left_out()
    {
        var impossible = new DayCall(Visit("2027-03-01 10:00", 3, draught: 40), 5);
        var possible = new DayCall(Visit("2027-03-01 06:00", 3), 1);

        var stays = _dayPlanner.Plan(Seed, [impossible, possible]);

        Assert.That(stays.Select(stay => stay.CallId), Is.EqualTo(new[] { possible.Visit.CallId }));
    }

    [Test]
    public void Urgent_call_goes_before_one_that_asked_earlier()
    {
        var oneBerth = Seed with { Berths = [new Berth("A", 120, 6.5m, true)] };
        var patient = new DayCall(Visit("2027-03-01 06:00", 6), 1);
        var urgent = new DayCall(Visit("2027-03-01 06:05", 6), 5);

        var stays = _dayPlanner.Plan(oneBerth, [patient, urgent]);

        Assert.Multiple(() =>
        {
            Assert.That(stays.Single(stay => stay.CallId == urgent.Visit.CallId).Arrival, Is.EqualTo(At("2027-03-01 06:05")));
            Assert.That(stays.Single(stay => stay.CallId == patient.Visit.CallId).Arrival, Is.EqualTo(At("2027-03-01 14:05")));
        });
    }

    [Test]
    public void Cost_counts_waiting_and_leaving_out_by_priority()
    {
        var waiting = new DayCall(Visit("2027-03-01 06:00", 3), 2);
        var leftOut = new DayCall(Visit("2027-03-01 06:00", 3), 3);
        PlannedStay[] stays = [new(waiting.Visit.CallId, "A", At("2027-03-01 06:50"), waiting.Visit.Stay)];

        Assert.That(DayPlanCost.Of([waiting, leftOut], stays), Is.EqualTo((2 * 50) + (3 * 4320)));
    }

    [TestCase(1)]
    [TestCase(2)]
    public void Crowded_harbour_gets_a_valid_plan_that_beats_planning_one_by_one(int seed)
    {
        var (state, calls) = CrowdedHarbour(seed);

        var stays = _dayPlanner.Plan(state, calls);

        AssertValid(state, calls, stays);
        Assert.That(DayPlanCost.Of(calls, stays), Is.LessThan(0.9 * DayPlanCost.Of(calls, OneByOne(state, calls))));
    }

    [Test]
    public void Same_input_gives_the_same_plan()
    {
        var (state, calls) = CrowdedHarbour(3, callCount: 10);

        Assert.That(_dayPlanner.Plan(state, calls), Is.EqualTo(new DayPlanner().Plan(state, calls)));
    }

    /// <summary>More ships than the channel can take, fixed stays, a closure and rules with a longer transit from the second day.</summary>
    private static (HarbourState State, List<DayCall> Calls) CrowdedHarbour(int seed, int callCount = 24)
    {
        var random = new Random(seed);
        var longerTransit = Rules with { ValidFrom = At("2027-03-02 00:00"), Transit = TimeSpan.FromMinutes(120), Turnaround = TimeSpan.FromMinutes(45) };
        var state = Seed with
        {
            Rules = [Rules, longerTransit],
            Closures = [new Closure(At("2027-03-01 15:00"), At("2027-03-01 16:30"), "Dredging")],
            PlannedStays = [Stay("A", "2027-03-01 05:30", 5), Stay("C", "2027-03-02 07:10", 4)],
        };
        var calls = Enumerable.Range(0, callCount).Select(_ =>
        {
            var visit = Visit("2027-03-01 02:00", 2 + (random.Next(32) / 4.0), 3 + (random.Next(30) / 10m), 50 + random.Next(50), random.Next(4) == 0);
            return new DayCall(visit with { RequestedArrival = visit.RequestedArrival.AddMinutes(random.Next(1500)) }, 1 + random.Next(5));
        });
        return (state, [.. calls]);
    }

    private List<PlannedStay> OneByOne(HarbourState state, IEnumerable<DayCall> calls)
    {
        var stays = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            if (_visitPlanner.Suggest(state with { PlannedStays = [.. state.PlannedStays, .. stays] }, visit) is { } slot)
            {
                stays.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return stays;
    }

    private void AssertValid(HarbourState state, List<DayCall> calls, IReadOnlyList<PlannedStay> stays)
    {
        var planned = state with { PlannedStays = [.. state.PlannedStays, .. stays] };
        Assert.That(stays.Select(stay => stay.CallId), Is.Unique);
        foreach (var stay in stays)
        {
            var visit = calls.Single(call => call.Visit.CallId == stay.CallId).Visit;
            var delay = stay.Arrival - visit.RequestedArrival;
            Assert.Multiple(() =>
            {
                Assert.That(_visitPlanner.Check(planned, visit, stay.BerthCode, stay.Arrival), Is.Empty);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(delay, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(delay.Ticks % _step.Ticks, Is.Zero);
            });
        }
    }
}
