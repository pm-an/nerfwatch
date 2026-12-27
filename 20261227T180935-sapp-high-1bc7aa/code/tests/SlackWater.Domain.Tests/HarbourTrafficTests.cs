using SlackWater.Domain;
using static SlackWater.Domain.Tests.SeedHarbour;

namespace SlackWater.Domain.Tests;

public sealed class HarbourTrafficTests
{
    private static readonly PlannedStay Planned = Stay("A", "2027-03-01 10:00", 2);

    [TestCase("2027-03-01 00:00", "2027-03-01 09:00", false)]
    [TestCase("2027-03-01 00:00", "2027-03-01 09:01", true)]
    [TestCase("2027-03-01 11:00", "2027-03-01 11:01", true)]
    [TestCase("2027-03-01 13:00", "2027-03-02 00:00", false)]
    public void Visit_is_in_a_period_with_both_transits(string from, string to, bool expected) =>
        Assert.That(HarbourTraffic.IsInPeriod(State.Rules, Planned, At(from), At(to)), Is.EqualTo(expected));

    [TestCase("2027-03-01 10:00", "2027-03-01 12:00", false)]
    [TestCase("2027-03-01 09:59", "2027-03-01 10:30", true)]
    public void Closure_blocks_only_the_transits(string from, string to, bool expected) =>
        Assert.That(HarbourTraffic.IsBlockedBy(State.Rules, Planned, new Closure(At(from), At(to), "Storm")), Is.EqualTo(expected));

    [Test]
    public void Planned_calls_may_swap_places_together_but_not_alone()
    {
        var (first, second) = (Ship("2027-03-01 08:00", 2), Ship("2027-03-01 12:00", 2));
        PlannedStay Place(Visit visit, string arrival) => new(visit.CallId, "A", At(arrival), visit.Stay);
        var state = State with { PlannedStays = [Place(first, "2027-03-01 08:00"), Place(second, "2027-03-01 12:00")] };
        PlannedStay[] swapped = [Place(first, "2027-03-01 12:00"), Place(second, "2027-03-01 08:00")];

        Assert.That(HarbourTraffic.Check(new VisitPlanner(), state, [first, second], swapped), Is.Empty);
        Assert.That(
            HarbourTraffic.Check(new VisitPlanner(), state, [first], swapped[..1]),
            Is.EquivalentTo(new[] { ViolationCodes.BerthOccupied, ViolationCodes.ChannelBusy }));
    }
}
