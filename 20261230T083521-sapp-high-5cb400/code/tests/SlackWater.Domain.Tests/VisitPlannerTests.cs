using NUnit.Framework;
using static SlackWater.Domain.Tests.TestHarbour;

namespace SlackWater.Domain.Tests;

public sealed class VisitPlannerTests
{
    private readonly VisitPlanner _planner = new();

    [TestCase("2027-03-01 06:30", 4.400)]
    [TestCase("2027-03-01 08:00", 3.912)]
    [TestCase("2027-03-01 09:40", 2.562)]
    [TestCase("2027-03-04 02:35", 0.900)]
    public void Tide_height_follows_the_cosine_between_points(string at, double height) =>
        Assert.That(_planner.TideHeight(Tides, At(at)), Is.EqualTo((decimal)height));

    [TestCase("2027-03-01 00:19")]
    [TestCase("2027-03-04 02:36")]
    public void Tide_height_is_unknown_outside_the_points(string at) =>
        Assert.That(_planner.TideHeight(Tides, At(at)), Is.Null);

    [TestCase("2027-03-01 10:00", 3, "B", "2027-03-01 16:45")]
    [TestCase("2027-03-01 10:00", 5, null, null)]
    [TestCase("2027-03-01 08:00", 9, "A", "2027-03-01 08:00")]
    public void Suggestion_matches_the_worked_examples(string requested, int hours, string? berth, string? arrival)
    {
        var slot = _planner.Suggest(State(), Ship(requested, hours, draught: 6.4m));

        Assert.That(slot, Is.EqualTo(berth is null ? null : new Slot(berth, At(arrival!))));
    }

    [Test]
    public void A_valid_plan_breaks_no_rule() =>
        Assert.That(Check(Ship("2027-03-01 08:00", 9), "A", "2027-03-01 08:00"), Is.Empty);

    [Test]
    public void Berth_rules_are_all_reported()
    {
        var ship = Ship("2027-03-01 08:00", 9, length: 82, draught: 6.4m, power: true);

        Assert.That(
            Check(ship, "B", "2027-03-01 08:00"),
            Is.EquivalentTo(Words(ViolationCodes.BerthLength, ViolationCodes.BerthPower, ViolationCodes.BerthDepth)));
    }

    [Test]
    public void Berth_must_be_a_tenth_longer_than_the_ship()
    {
        Assert.That(Check(Ship("2027-03-01 08:00", 9, length: 81.81m), "B", "2027-03-01 08:00"), Is.Empty);
        Assert.That(
            Check(Ship("2027-03-01 08:00", 9, length: 81.82m), "B", "2027-03-01 08:00"),
            Is.EqualTo(Words(ViolationCodes.BerthLength)));
    }

    [Test]
    public void Channel_depth_counts_throughout_both_transits()
    {
        var ship = Ship("2027-03-01 12:00", 1, draught: 6m);

        Assert.That(Check(ship, "C", "2027-03-01 12:00"), Is.EqualTo(Words(ViolationCodes.ChannelDepth)));
    }

    [Test]
    public void Depth_rules_are_not_evaluated_when_the_tide_is_unknown()
    {
        var ship = Ship("2027-03-01 00:30", 1, draught: 20m);

        Assert.That(Check(ship, "C", "2027-03-01 00:30"), Is.EqualTo(Words(ViolationCodes.TideUnknown)));
    }

    [TestCase("2027-03-01 11:29", true)]
    [TestCase("2027-03-01 11:30", false)]
    public void Turnaround_separates_two_stays_at_a_berth(string arrival, bool occupied)
    {
        var earlier = new PlannedStay(Guid.NewGuid(), "C", At("2027-03-01 08:00"), TimeSpan.FromHours(3));

        var codes = _planner.Check(State([earlier]), Ship(arrival, 2), "C", At(arrival));

        Assert.That(codes.Contains(ViolationCodes.BerthOccupied), Is.EqualTo(occupied));
    }

    [TestCase("2027-03-01 08:59", true)]
    [TestCase("2027-03-01 09:00", false)]
    [TestCase("2027-03-01 07:01", true)]
    public void A_transit_may_start_the_moment_another_ends(string arrival, bool busy)
    {
        var other = new PlannedStay(Guid.NewGuid(), "A", At("2027-03-01 08:00"), TimeSpan.FromHours(6));

        var codes = _planner.Check(State([other]), Ship(arrival, 2), "C", At(arrival));

        Assert.That(codes.Contains(ViolationCodes.ChannelBusy), Is.EqualTo(busy));
    }

    [Test]
    public void A_ship_does_not_clash_with_its_own_earlier_plan()
    {
        var ship = Ship("2027-03-01 08:00", 2);
        var own = new PlannedStay(ship.CallId, "C", At("2027-03-01 08:00"), ship.Stay);

        Assert.That(_planner.Check(State([own]), ship, "C", At("2027-03-01 08:30")), Is.Empty);
    }

    [TestCase("2027-03-01 06:00", "2027-03-01 07:00", false)]
    [TestCase("2027-03-01 06:00", "2027-03-01 07:01", true)]
    [TestCase("2027-03-01 10:59", "2027-03-01 11:00", true)]
    [TestCase("2027-03-01 11:00", "2027-03-01 12:00", false)]
    public void A_closure_must_not_overlap_a_transit(string from, string to, bool closed)
    {
        var closure = new Closure(At(from), At(to), "Dredging");

        var codes = _planner.Check(State(closures: [closure]), Ship("2027-03-01 08:00", 2), "C", At("2027-03-01 08:00"));

        Assert.That(codes.Contains(ViolationCodes.HarbourClosed), Is.EqualTo(closed));
    }

    [Test]
    public void The_rules_valid_at_the_arrival_are_in_force()
    {
        var deeper = Rules with { ValidFrom = At("2027-03-01 08:00"), UnderKeelClearance = 4m };
        var state = State() with { Rules = [deeper, Rules] };
        var ship = Ship("2027-03-01 07:00", 2, draught: 5m);

        Assert.That(_planner.Check(state, ship, "C", At("2027-03-01 07:55")), Is.Empty);
        Assert.That(_planner.Check(state, ship, "C", At("2027-03-01 08:00")), Is.EqualTo(Words(ViolationCodes.ChannelDepth)));
    }

    [Test]
    public void The_extremes_of_the_calendar_are_answered_without_failing()
    {
        var last = new Visit(Guid.NewGuid(), decimal.MaxValue, decimal.MaxValue, false, DateTimeOffset.MaxValue, TimeSpan.FromDays(14));
        var first = last with { RequestedArrival = DateTimeOffset.MinValue };

        Assert.That(_planner.Suggest(State(), last), Is.Null);
        Assert.That(_planner.Suggest(State(), first), Is.Null);
    }

    private IReadOnlyList<string> Check(Visit visit, string berth, string arrival) =>
        _planner.Check(State(), visit, berth, At(arrival));
}
