using static SlackWater.Domain.Tests.Seed;

namespace SlackWater.Domain.Tests;

public sealed class DayPlannerTests
{
    private const int CrowdedCalls = 14;

    private readonly DayPlanner _planner = new();
    private readonly VisitPlanner _visits = new();

    [Test]
    public void Plans_nothing_without_calls() => Assert.That(_planner.Plan(Harbour, []), Is.Empty);

    [Test]
    public void Gives_a_single_call_its_suggestion()
    {
        var call = new DayCall(DeepShip("2027-03-01 10:00", 3), 1);

        Assert.That(_planner.Plan(Harbour, [call]), Is.EqualTo(new[] { call.Visit.At("B", "2027-03-01 16:45") }));
    }

    [Test]
    public void Lets_the_less_urgent_ship_wait()
    {
        var early = new DayCall(ShallowShip("2027-03-01 10:00", 12), 1);
        var urgent = new DayCall(ShallowShip("2027-03-01 11:00", 2), 5);
        var harbour = Harbour with { Berths = [Harbour.Berths[0]] };

        // The turnaround of 30 minutes is shorter than the two transits of an hour that follow each other.
        Assert.That(_planner.Plan(harbour, [early, urgent]), Is.EquivalentTo(new[]
        {
            urgent.Visit.At("A", "2027-03-01 11:00"),
            early.Visit.At("A", "2027-03-01 15:00"),
        }));
    }

    [Test]
    public void Leaves_out_a_call_without_a_place()
    {
        var tooLong = new DayCall(ShallowShip("2027-03-01 10:00") with { VesselLength = 500 }, 5);
        var fits = new DayCall(ShallowShip("2027-03-01 10:00"), 1);

        Assert.That(_planner.Plan(Harbour, [tooLong, fits]).Select(stay => stay.CallId), Is.EqualTo(new[] { fits.Visit.CallId }));
        Assert.That(DayPlanCost.Of([tooLong, fits], _planner.Plan(Harbour, [tooLong, fits])), Is.EqualTo(5 * 4320));
    }

    [Test]
    public void Keeps_every_rule_around_fixed_stays_a_closure_and_new_rules()
    {
        var (harbour, calls) = Crowded();

        var stays = _planner.Plan(harbour, calls);

        var planned = harbour with { PlannedStays = [.. harbour.PlannedStays, .. stays] };
        var visits = calls.ToDictionary(call => call.Visit.CallId, call => call.Visit);
        Assert.That(stays.Select(stay => stay.CallId), Is.Unique);
        Assert.Multiple(() =>
        {
            foreach (var stay in stays)
            {
                var visit = visits[stay.CallId];
                var waiting = stay.Arrival - visit.RequestedArrival;
                Assert.That(_visits.Check(planned, visit, stay.BerthCode, stay.Arrival), Is.Empty);
                Assert.That(stay.Stay, Is.EqualTo(visit.Stay));
                Assert.That(waiting, Is.InRange(TimeSpan.Zero, TimeSpan.FromHours(48)));
                Assert.That(waiting.Ticks % TimeSpan.FromMinutes(5).Ticks, Is.Zero);
            }
        });
    }

    [Test]
    public void Costs_clearly_less_than_one_ship_after_another()
    {
        var (harbour, calls) = Crowded();

        var together = DayPlanCost.Of(calls, _planner.Plan(harbour, calls));

        Assert.That(together, Is.LessThan(DayPlanCost.Of(calls, OneByOne(harbour, calls)) * 0.8));
    }

    [Test]
    public void Gives_the_same_plan_for_the_same_harbour()
    {
        var (harbour, calls) = Crowded();

        Assert.That(new DayPlanner().Plan(harbour, calls), Is.EqualTo(_planner.Plan(harbour, calls)));
    }

    private static (HarbourState Harbour, IReadOnlyList<DayCall> Calls) Crowded()
    {
        var random = new Random(7);
        var calls = Enumerable.Range(0, CrowdedCalls).Select(index => new DayCall(
            new Visit(
                new Guid(index, 0, 0, new byte[8]),
                50 + random.Next(80),
                3 + (random.Next(35) / 10m),
                random.Next(3) == 0,
                At("2027-03-01 02:00").AddMinutes(random.Next(24 * 60)),
                TimeSpan.FromMinutes(120 + random.Next(360))),
            1 + random.Next(5))).ToList();
        var harbour = Harbour with
        {
            Rules = [Rules, Rules with { ValidFrom = At("2027-03-02 03:00"), Transit = TimeSpan.FromMinutes(40), Turnaround = TimeSpan.FromMinutes(50) }],
            Closures = [new(At("2027-03-01 21:00"), At("2027-03-01 23:10"), "Fog")],
            PlannedStays = [ShallowShip("2027-03-01 09:00", 6).At("C", "2027-03-01 09:00")],
        };
        return (harbour, calls);
    }

    private List<PlannedStay> OneByOne(HarbourState harbour, IReadOnlyList<DayCall> calls)
    {
        var stays = new List<PlannedStay>();
        foreach (var visit in calls.Select(call => call.Visit).OrderBy(visit => visit.RequestedArrival))
        {
            var state = harbour with { PlannedStays = [.. harbour.PlannedStays, .. stays] };
            if (_visits.Suggest(state, visit) is { } slot)
            {
                stays.Add(new PlannedStay(visit.CallId, slot.BerthCode, slot.Arrival, visit.Stay));
            }
        }

        return stays;
    }
}
