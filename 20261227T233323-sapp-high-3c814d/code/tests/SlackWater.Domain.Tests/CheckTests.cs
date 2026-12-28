using NUnit.Framework;
using static SlackWater.Domain.Tests.Seed;

namespace SlackWater.Domain.Tests;

public class CheckTests
{
    private readonly VisitPlanner _planner = new();

    private IReadOnlyList<string> Check(Visit visit, DateTimeOffset arrival, string berth = "A", HarbourState? state = null) =>
        _planner.Check(state ?? State(), visit, berth, arrival);

    [Test]
    public void A_plan_that_keeps_every_rule_has_no_violations()
    {
        Assert.That(Check(Visit(March(1, 8), stayHours: 9), March(1, 8)), Is.Empty);
    }

    [Test]
    public void The_berth_must_be_a_tenth_longer_than_the_vessel()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Check(Visit(March(1, 6), length: 100m, draught: 3m), March(1, 6), "A"), Is.Empty);
            Assert.That(Check(Visit(March(1, 6), length: 110m, draught: 3m), March(1, 6), "A"), Is.EqualTo(new[] { ViolationCodes.BerthLength }));
        });
    }

    [Test]
    public void Absurd_sizes_are_rejected_without_overflow()
    {
        var visit = Visit(March(1, 6), length: decimal.MaxValue, draught: decimal.MaxValue);

        Assert.That(Check(visit, March(1, 6)),
            Is.EquivalentTo(new[] { ViolationCodes.BerthLength, ViolationCodes.ChannelDepth, ViolationCodes.BerthDepth }));
    }

    [Test]
    public void Shore_power_must_be_there_when_needed()
    {
        Assert.That(Check(Visit(March(1, 6), draught: 3m, power: true), March(1, 6), "B"), Is.EqualTo(new[] { ViolationCodes.BerthPower }));
    }

    [Test]
    public void The_channel_must_be_deep_enough_during_both_transits()
    {
        // Leaving at 12:00 finds only low water.
        Assert.That(Check(Visit(March(1, 7), stayHours: 4), March(1, 7)), Does.Contain(ViolationCodes.ChannelDepth));
    }

    [Test]
    public void The_berth_must_be_deep_enough_throughout_the_stay()
    {
        // Both transits are near high water, the low water in between is not.
        Assert.That(Check(Visit(March(1, 6), stayHours: 12.5), March(1, 6, 30), "B"), Is.EqualTo(new[] { ViolationCodes.BerthDepth }));
    }

    [Test]
    public void Unknown_tide_replaces_the_depth_rules()
    {
        Assert.That(Check(Visit(March(1, 0), draught: 20m), March(1, 1)), Is.EqualTo(new[] { ViolationCodes.TideUnknown }));
    }

    [Test]
    public void Stays_at_one_berth_need_the_turnaround_between_them()
    {
        var other = new PlannedStay(Guid.NewGuid(), "A", March(1, 2), TimeSpan.FromHours(3));
        var visit = Visit(March(1, 5), draught: 3m);

        Assert.Multiple(() =>
        {
            Assert.That(Check(visit, March(1, 5, 29), state: State(other)), Does.Contain(ViolationCodes.BerthOccupied));
            Assert.That(Check(visit, March(1, 7), state: State(other)), Is.Empty);
        });
    }

    [Test]
    public void The_channel_takes_one_transit_at_a_time()
    {
        var other = new PlannedStay(Guid.NewGuid(), "C", March(1, 6), TimeSpan.FromHours(3));
        var visit = Visit(March(1, 6), draught: 3m);

        Assert.Multiple(() =>
        {
            Assert.That(Check(visit, March(1, 6, 59), state: State(other)), Is.EqualTo(new[] { ViolationCodes.ChannelBusy }));
            Assert.That(Check(visit, March(1, 7), state: State(other)), Is.Empty);
        });
    }

    [Test]
    public void A_ship_is_not_in_conflict_with_its_own_plan()
    {
        var visit = Visit(March(1, 6), draught: 3m);
        var own = new PlannedStay(visit.CallId, "A", March(1, 6), visit.Stay);

        Assert.That(Check(visit, March(1, 6, 5), state: State(own)), Is.Empty);
    }

    [Test]
    public void A_closure_blocks_transits_but_not_the_stay()
    {
        var visit = Visit(March(1, 6), stayHours: 5, draught: 3m);
        HarbourState Closed(DateTimeOffset from, DateTimeOffset to) => State() with { Closures = [new Closure(from, to, "Fog")] };

        Assert.Multiple(() =>
        {
            Assert.That(Check(visit, March(1, 6), state: Closed(March(1, 5, 30), March(1, 5, 40))), Is.EqualTo(new[] { ViolationCodes.HarbourClosed }));
            Assert.That(Check(visit, March(1, 6), state: Closed(March(1, 6), March(1, 11))), Is.Empty);
        });
    }

    [Test]
    public void The_rules_in_force_at_the_arrival_apply()
    {
        var shallower = Rules with { ValidFrom = March(1, 7), ChannelDepth = 1.0m };
        var state = State() with { Rules = [shallower, Rules] };
        var visit = Visit(March(1, 6), draught: 5m);

        Assert.Multiple(() =>
        {
            Assert.That(Check(visit, March(1, 6, 55), state: state), Does.Not.Contain(ViolationCodes.ChannelDepth));
            Assert.That(Check(visit, March(1, 7), state: state), Does.Contain(ViolationCodes.ChannelDepth));
        });
    }
}
